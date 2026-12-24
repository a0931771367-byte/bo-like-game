using System;
using System.Collections.Generic;
using BoLike.Core;
using BoLike.Data;

namespace BoLike.Sim
{
    /// <summary>
    /// The simulation container: owns the clock, the fighters, projectiles and walls, and the world queries
    /// the entities use (port of the entity-facing half of GameScene.ts). The game layer drives it with
    /// <see cref="Step"/> once per frame and listens to its events to create and remove views.
    /// </summary>
    public class World
    {
        /// <summary>Simulation clock in ms. Keeps running during hit stop (cooldowns and delays use it).</summary>
        public double Now { get; private set; }
        /// <summary>The scaled dt of the last step, in seconds.</summary>
        public float LastDt { get; private set; } = 0.016f;

        public Player Player;
        public readonly List<Enemy> Enemies = new();
        public readonly List<Projectile> Projectiles = new();
        public readonly List<Wall> Walls = new();
        public readonly List<Zone> Zones = new();
        /// <summary>影分身 (decoy talent): while active, enemies chase this point instead of the player.</summary>
        public float DecoyX, DecoyY; public double DecoyUntil;
        public bool DecoyActive => Now < DecoyUntil;
        readonly List<Fighter> playerList = new();

        public IFx Fx = new NullFx();
        public ISfx Sfx = new NullSfx();
        public Rng Rng = new(1);
        public Inventory Inv = new();
        public RunMods Mods = new();

        /// <summary>Camera scroll in px and the view width in px (depends on the device aspect).</summary>
        public float CamX, ViewW = Units.ViewWidthPx;
        public float StageWidth = 4200;
        /// <summary>Right edge the player cannot pass while a wave is active.</summary>
        public float LockRight = Units.ViewWidthPx;
        public bool Paused;
        /// <summary>
        /// 單線模式 (罐子 12/2): the final art is a pure side view, so everybody stands on one line and only moves left
        /// and right. Each monster keeps a few pixels of its own depth so overlapping bodies draw in a stable order;
        /// that is far inside every hit test's depth tolerance.
        /// </summary>
        public bool SingleLane;
        public const float LanePx = (Units.GroundTopPx + Units.GroundBottomPx) / 2f;
        int laneCounter;

        /// <summary>設計文件 10-A: every attack that a jump avoids (shockwaves, ground poison, enemy shots) misses a player higher than this.</summary>
        public const float JumpDodgeZ = 35f;
        /// <summary>設計文件 10-D1: how many ordinary monsters may be winding up or striking the player at once.</summary>
        public const int MeleeSlots = 2;

        /// <summary>True when <paramref name="e"/> may start an attack: bosses and rooted turrets never wait, the rest share <see cref="MeleeSlots"/>.</summary>
        public bool AttackSlotFree(Enemy e)
        {
            if (e.def.boss || e.Ranged) return true;
            int busy = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var o = Enemies[i];
                if (o == e || o.dead || o.def.boss || o.Ranged) continue;
                if (o.state == FighterState.Windup || o.state == FighterState.Attack || o.state == FighterState.Lunge) busy++;
            }
            return busy < MeleeSlots;
        }

        // ---------- room terrain (chapters 4 and 5) ----------
        public RoomFeatures Features;
        /// <summary>Darkness asked for by a boss phase (0 = none) and by 章魚 ink until <see cref="InkUntil"/>.</summary>
        public float PhaseDark, InkVision; public double InkUntil;
        /// <summary>Radius of the lit circle around the player as a fraction of the view height; 0 = the room is lit.</summary>
        public float DarkVision
        {
            get
            {
                float v = 0;
                void Take(float c) { if (c > 0 && (v == 0 || c < v)) v = c; }
                Take(Features?.dark?.vision ?? 0); Take(PhaseDark); if (Now < InkUntil) Take(InkVision);
                return v;
            }
        }
        static bool In(System.Collections.Generic.List<RoomFeatures.Span> spans, float x)
        {
            if (spans == null) return false;
            foreach (var s in spans) if (x >= s.x0 && x <= s.x1) return true;
            return false;
        }
        public bool InWater(float x) => In(Features?.water, x);
        public bool OnIce(float x) => In(Features?.ice, x);

        // ---------- breakable barrels (設計文件 09 §9.1) ----------
        /// <summary>Walking speed multiplier while the room is cleared and its door is open (no fight left: just less walking).</summary>
        public float TravelBoost = 1f;
        public readonly List<Breakable> Breakables = new();
        public event Action<Breakable> BreakableBroken;

        void Break(Breakable b)
        {
            if (b.broken) return;
            b.broken = true;
            BreakableBroken?.Invoke(b);
        }

        /// <summary>Breaks every barrel within <paramref name="reach"/> px of x (lane depth within 80 px).</summary>
        public void BreakNear(float x, float y, float reach)
        {
            for (int i = 0; i < Breakables.Count; i++)
            {
                var b = Breakables[i];
                if (!b.broken && Math.Abs(b.x - x) <= reach + Breakable.HalfW && Math.Abs(b.y - y) <= 80f) Break(b);
            }
        }

        void BreakFront(Fighter src, float range)
        {
            for (int i = 0; i < Breakables.Count; i++)
            {
                var b = Breakables[i];
                if (b.broken || Math.Abs(b.y - src.y) > 80f) continue;
                float dx = b.x - src.x;
                if (Math.Sign(dx) != src.facing && Math.Abs(dx) > Breakable.HalfW) continue;
                if (Math.Abs(dx) <= range + Breakable.HalfW) Break(b);
            }
        }

        /// <summary>The player's shots, fire walls and damaging zones break barrels they touch.</summary>
        void BreakByHazards()
        {
            bool any = false;
            for (int i = 0; i < Breakables.Count; i++) if (!Breakables[i].broken) { any = true; break; }
            if (!any) return;
            for (int i = 0; i < Projectiles.Count; i++) { var o = Projectiles[i].o; if (o.targets == Team.Enemy) BreakNear(o.x, o.y, 14f); }
            for (int i = 0; i < Walls.Count; i++) { var o = Walls[i].o; if (o.owner is Player) BreakNear(o.x, o.y, 45f); }
            for (int i = 0; i < Zones.Count; i++) { var o = Zones[i].o; if (!o.hurtsPlayer && o.damage > 0) BreakNear(o.x, o.y, o.radius); }
        }

        public event Action<Enemy> EnemySpawned;
        public event Action<Enemy> EnemyKilled;
        /// <summary>Every hit that took HP off a monster (pacing reports only).</summary>
        public event Action<Enemy, HitInfo> EnemyDamaged;
        public void OnEnemyDamaged(Enemy e, HitInfo h) => EnemyDamaged?.Invoke(e, h);
        /// <summary>沙蟲: when the last one tunnelled to the player, so two never arrive together.</summary>
        public double LastTunnelAt = -1e9;
        /// <summary>True when everything still alive is a monster that keeps its distance (冰靈, 海盜鸚鵡).</summary>
        public bool OnlyKeepersLeft
        {
            get
            {
                bool any = false;
                foreach (var e in Enemies)
                {
                    if (e.dead) continue;
                    var kd = e.def.ai?.keepDist;
                    if (kd == null || kd.Length == 0) return false;
                    any = true;
                }
                return any;
            }
        }
        public event Action<Enemy> EnemyRemoved;
        public event Action<Projectile> ProjectileSpawned;
        public event Action<Wall> WallSpawned;
        public event Action<Zone> ZoneSpawned;
        public event Action PlayerDied;
        /// <summary>The player lost HP to a hit (not a guard, miss or shield).</summary>
        public event Action PlayerHurt;
        public void RaisePlayerHurt() => PlayerHurt?.Invoke();
        public event Action<string> Toasted;
        /// <summary>A sim event worth a one-time tutorial hint (strings key); the game layer decides whether to show it.</summary>
        public event Action<string> HintRequested;
        public void RequestHint(string key) => HintRequested?.Invoke(key);
        public event Action<int> ComboChanged;

        double hitStopUntil;
        readonly List<(double at, Action act)> delayed = new();
        int comboHits;
        double comboUntil;

        // ---------- world queries used by entities ----------

        public (float min, float max) PlayerBounds() => (CamX + 30, Math.Min(StageWidth - 30, LockRight - 30));

        public (float min, float max) EnemyBounds() =>
            (CamX - 80, Math.Min(StageWidth + 80, Math.Max(LockRight, CamX + ViewW) + 80));

        public IReadOnlyList<Fighter> TargetsOf(Team t)
        {
            if (t == Team.Player) { playerList.Clear(); if (Player != null) playerList.Add(Player); return playerList; }
            return Enemies;
        }

        /// <summary>Front arc hit test; returns the number of new targets struck.</summary>
        public int StrikeFront(Fighter src, IReadOnlyList<Enemy> targets, float range, float depthY, Func<Fighter, HitInfo> make)
        {
            int n = 0;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                var t = targets[i];
                if (!t.CanBeHit || src.struck.Contains(t)) continue;
                float dx = t.x - src.x;
                if (Math.Sign(dx) != src.facing && Math.Abs(dx) > t.w * 0.5f) continue;
                if (Math.Abs(dx) > range + t.w / 2 || Math.Abs(t.y - src.y) > depthY || Math.Abs(t.z - src.z) > 120) continue;
                src.struck.Add(t);
                if (t.TakeHit(make(t))) n++;
            }
            if (src is Player) BreakFront(src, range);
            return n;
        }

        /// <summary>Lane-aware circle test (y counts double, like the Phaser build).</summary>
        public static bool InCircle(float tx, float ty, float x, float y, float r)
        {
            float dx = tx - x, dy = (ty - y) * 2;
            return dx * dx + dy * dy <= r * r;
        }

        public int StrikeCircle(Fighter src, IReadOnlyList<Enemy> targets, float x, float y, float r, Func<Fighter, HitInfo> make, bool ignoreStruck = false)
        {
            int n = 0;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                var t = targets[i];
                if (!t.CanBeHit || (!ignoreStruck && src.struck.Contains(t))) continue;
                if (!InCircle(t.x, t.y, x, y, r + t.w / 2)) continue;
                if (!ignoreStruck) src.struck.Add(t);
                if (t.TakeHit(make(t))) n++;
            }
            if (src is Player) BreakNear(x, y, r);
            return n;
        }

        public void SpawnProjectile(ProjectileOpts o)
        {
            var p = new Projectile(this, o);
            Projectiles.Add(p);
            ProjectileSpawned?.Invoke(p);
        }

        public void SpawnZone(ZoneOpts o)
        {
            var z = new Zone(this, o);
            Zones.Add(z);
            ZoneSpawned?.Invoke(z);
        }

        public void SpawnWall(WallOpts o)
        {
            var w = new Wall(this, o);
            Walls.Add(w);
            WallSpawned?.Invoke(w);
        }

        public Enemy SpawnEnemy(EnemyDef def, float x, float y, float hpMult = 1f, float atkMult = 1f, Action<Enemy> setup = null)
        {
            var e = new Enemy(this, x, y, def, hpMult, atkMult);
            if (SingleLane) { e.laneOffset = ((laneCounter++ * 7) % 5 - 2) * 5f; e.y = LanePx + e.laneOffset; }
            setup?.Invoke(e); // elite etc. before the view is created
            Enemies.Add(e);
            EnemySpawned?.Invoke(e);
            return e;
        }

        public void HitStop(float ms) => hitStopUntil = Math.Max(hitStopUntil, Now + ms);
        public void Toast(string msg) => Toasted?.Invoke(msg);
        /// <summary>
        /// Depth (lane y) of whoever is acting right now, NaN when nobody is. Effect calls give one y that already has
        /// the height taken off ("y - h / 2"); the view needs the depth on its own to place them when the strip is drawn
        /// shallower than it is simulated.
        /// </summary>
        public float FxLane = float.NaN;

        public void Delay(float ms, Action act) => delayed.Add((Now + ms, act));

        /// <summary>Counts consecutive player hits for the combo display.</summary>
        public void RegisterHit()
        {
            comboHits = Now < comboUntil ? comboHits + 1 : 1;
            comboUntil = Now + 1600;
            ComboChanged?.Invoke(comboHits);
        }

        public int AliveEnemies
        {
            get { int n = 0; foreach (var e in Enemies) if (!e.dead) n++; return n; }
        }

        // ---------- entity callbacks ----------

        public void OnEnemyKilled(Enemy e) => EnemyKilled?.Invoke(e);
        public void OnPlayerDead() => PlayerDied?.Invoke();

        public void RemoveEnemy(Enemy e)
        {
            Enemies.Remove(e);
            EnemyRemoved?.Invoke(e);
        }

        public void ClearHazards()
        {
            foreach (var p in Projectiles) p.done = true;
            foreach (var w in Walls) w.done = true;
            foreach (var z in Zones) z.done = true;
            Projectiles.Clear();
            Walls.Clear();
            Zones.Clear();
            delayed.Clear();
        }

        // ---------- stepping ----------

        public void Step(float realDt)
        {
            if (Paused) return;
            Now += realDt * 1000;
            float dt = Math.Min(realDt, 0.05f);
            if (Now < hitStopUntil) dt *= 0.08f;
            LastDt = dt;

            if (delayed.Count > 0)
            {
                for (int i = 0; i < delayed.Count; i++)
                {
                    if (delayed[i].at > Now) continue;
                    var act = delayed[i].act;
                    delayed.RemoveAt(i--);
                    act();
                }
            }

            if (Player != null) { FxLane = Player.y; Player.Update(dt); }
            for (int i = 0; i < Enemies.Count; i++) { FxLane = Enemies[i].y; Enemies[i].Update(dt); }
            FxLane = float.NaN;
            for (int i = 0; i < Projectiles.Count; i++) Projectiles[i].Update(dt, TargetsOf(Projectiles[i].o.targets));
            BreakByHazards();
            Projectiles.RemoveAll(p => p.done);
            for (int i = 0; i < Walls.Count; i++) Walls[i].Update(Enemies);
            Walls.RemoveAll(w => w.done);
            for (int i = 0; i < Zones.Count; i++) Zones[i].Update(Enemies);
            Zones.RemoveAll(z => z.done);
        }
    }
}
