using System;
using System.Collections.Generic;
using BoLike.Core;
using BoLike.Data;
using BoLike.Systems;
using UnityEngine;

namespace BoLike.Sim
{
    public struct Defender
    {
        public float def, mdef, defMult;
        public Element element;
    }

    /// <summary>Port of src/entities/Enemy.ts: the seven behaviours, attacks and damage intake.</summary>
    public class Enemy : Fighter
    {
        public override Team Team => Team.Enemy;
        public readonly EnemyDef def;
        public float atkMult;
        public double attackReadyAt;
        public float defDownMult = 1;
        public double defDownUntil;
        /// <summary>Sticky blob (果凍王冠): cannot move until this time.</summary>
        public double rootedUntil;
        double slowUntil; float slowMult = 1f;
        public bool Rooted => Now < rootedUntil;
        public float SpeedMult => (Now < slowUntil ? slowMult : 1f) * hasteMult;
        // ---- elite (design doc 08 §2.6) ----
        public bool elite;
        /// <summary>shield | haste | volatile, null when not elite.</summary>
        public string eliteMod;
        public int shieldHits;
        public float sizeMult = 1f, hasteMult = 1f;

        /// <summary>Turns a freshly spawned enemy into an elite: more HP/ATK, bigger, one modifier. Call before the view exists.</summary>
        public void MakeElite(EliteRules rules, string mod)
        {
            elite = true;
            eliteMod = mod;
            maxHp = hp = Mathf.Round(maxHp * rules.hpMult);
            atkMult *= rules.atkMult;
            sizeMult = rules.sizeMult;
            if (mod == "shield") shieldHits = rules.shieldHits;
            if (mod == "haste") hasteMult = rules.hasteMult;
        }

        // ---- desert ruins behaviours (design doc 08 §2.5) ----
        /// <summary>沙蟲 underground: untargetable, drawn as a sand pile; <see cref="EmergeAt"/> > 0 while the pile shakes before it bursts out.</summary>
        public bool Burrowed;
        public double EmergeAt;
        double lastNearAt;
        /// <summary>木乃伊 bandage pile: dead but about to revive; the pile itself can be broken.</summary>
        public bool Pile;
        public float pileHp;
        double reviveAt;
        bool revived;
        /// <summary>木乃伊 already got back up once (or its pile was broken): the second death pays no EXP/gold (design 11/1).</summary>
        public bool Revived => revived;
        /// <summary>石像 phases: petrified (invulnerable, still) and enraged (ATK up, red).</summary>
        public double PetrifiedUntil;
        public bool Enraged;
        public bool PetrifiedBoss => Now < PetrifiedUntil;
        /// <summary>銀牙狼王: walking in to howl (Entering), and standing still howling (entrance 900 ms, calling wolves 700 ms).
        /// It can be hit the whole time; the howl is never interrupted.</summary>
        public bool Entering { get; private set; }
        public double HowlUntil { get; private set; }
        public bool Howling => !dead && Now < HowlUntil;
        float enterFromX;
        readonly HashSet<int> phasesDone = new();
        int beamDir = 1;
        bool beamFired;
        public override bool CanBeHit => Pile || (!dead && !Burrowed && !Submerged);

        // ---- chapter 4/5 behaviours (design doc 09 §6); each is switched on by def.ai.kind ----
        string Ai => def.ai?.kind;
        /// <summary>Throws or shoots from a distance: does not take one of the two melee attack slots.</summary>
        public bool Ranged => def.behavior == EnemyBehavior.Turret || Ai == "bomber";
        /// <summary>寄居蟹: inside the shell (front hits ×hideFrontMult) / shell broken (stunned, takes more).</summary>
        public double HideUntil, BrokenUntil;
        public bool Hiding => !dead && Now < HideUntil;
        public bool Broken => !dead && Now < BrokenUntil;
        double hideReadyAt, frontHitsAt, blockReadyAt; int frontHits;
        /// <summary>骷髏兵: shield up, front hits ×blockFrontMult.</summary>
        public double BlockUntil;
        public bool Blocking => !dead && Now < BlockUntil;
        Element lastHitElement = Element.Neutral;
        /// <summary>觸手: under water (untargetable, invisible); <see cref="BubbleUntil"/> > 0 while bubbles warn where it comes up.</summary>
        public bool Submerged; public double BubbleUntil; double submergeUntil, rippleAt;
        /// <summary>骷髏騎士: stunned after charging into the room's edge.</summary>
        public double StaggerUntil;
        public bool Staggered => !dead && Now < StaggerUntil;
        float slamX, lungeFromX;
        /// <summary>Wind-up of the ground slam in ms (the view blinks the warning frame over it).</summary>
        public float StompWindup => Ai == "bossOctopus" || Ai == "bossKnight" ? def.ai.slam?.windup ?? 700 : 520;

        /// <summary>爆裂 elite: the death explosion's hit on the player.</summary>
        public HitInfo ExplosionHit(float powerMult, int dir) => MakeHit(powerMult, 240, 0, 0, dir);
        public int hitCount;
        public double lastHitAt;
        public float poisonDps;
        public double poisonUntil;
        double poisonNext;
        int lungeDir = 1;
        double retreatUntil;
        /// <summary>Per-instance wobble offset so a crowd does not bounce in sync.</summary>
        public readonly float phase;
        /// <summary>Set once death animation starts; the view removes the enemy when it finishes.</summary>
        public double dyingSince = -1;

        public Enemy(World world, float x, float y, EnemyDef def, float hpMult = 1f, float atkMult = 1f) : base(world, x, y, def.w, def.h)
        {
            this.def = def;
            this.atkMult = atkMult;
            maxHp = hp = Mathf.Round(def.hp * hpMult);
            facing = world.Player != null && x > world.Player.x ? -1 : 1;
            phase = Rng.Value * 1000f;
            if (def.behavior == EnemyBehavior.Burrower && def.burrow != null) Burrowed = true;
            if (Ai == "tentacle") { Submerged = true; BubbleUntil = Now + def.ai.bubbleMs; }
            if (Ai == "alphaWolf") { Entering = true; enterFromX = x; attackReadyAt = Now + 60000; }
        }

        public Defender Defender() => new()
        {
            def = def.def, mdef = def.mdef, element = def.element, defMult = Now < defDownUntil ? defDownMult : 1,
        };

        public bool Weakened => Now < defDownUntil;
        public bool Poisoned => Now < poisonUntil;

        public void ApplyRoot(float ms)
        {
            if (dead || def.boss) return;
            rootedUntil = Math.Max(rootedUntil, Now + ms);
            Fx.Number(x, y - h - 40, "黏住", 0xffc6e0);
        }

        /// <summary>Movement × mult while inside a zone; refreshed every tick, so it fades as soon as the enemy leaves.</summary>
        public void ApplySlow(float mult, float ms)
        {
            slowMult = Math.Min(slowMult < 1f && Now < slowUntil ? slowMult : 1f, mult);
            slowUntil = Now + ms;
        }

        public void ApplyDefDown(float amount, float duration)
        {
            defDownMult = Math.Max(0, 1 - amount);
            defDownUntil = Now + duration;
            Fx.Number(x, y - h - 40, "防禦↓", Colors.Debuff);
        }

        Player P => world.Player;

        public override void Update(float dt)
        {
            float ms = dt * 1000;
            stateTime += ms;
            var (xMin, xMax) = world.EnemyBounds();
            if (Pile)
            {
                // 繃帶堆: lies still until it revives or is broken.
                vx = vy = 0;
                if (Now >= reviveAt) Revive();
                return;
            }
            if (!dead && Now < poisonUntil && Now >= poisonNext)
            {
                poisonNext = Now + 500;
                ApplyDot(Math.Max(1, (int)StatFormulas.JsRound(poisonDps * 0.5)), Colors.Poison);
            }
            if (Frozen && !dead)
            {
                vx = vy = 0;
                if (state != FighterState.Knock) SetState(FighterState.Frozen);
            }
            else if (state == FighterState.Frozen) SetState(FighterState.Idle);

            switch (state)
            {
                case FighterState.Idle:
                case FighterState.Walk:
                    Think();
                    break;
                case FighterState.Windup:
                    vx = vy = 0;
                    // 騎士衝鋒: a red line along the lane shows where the charge will go.
                    if (Ai == "bossKnight" && (int)(stateTime / 80) != (int)((stateTime - ms) / 80))
                        for (int k = 1; k <= 6; k++) Fx.Spark(x + lungeDir * (60 + k * 95), y - 40, 0xff4d4d, 0.6f);
                    if (stateTime >= def.windup) DoAttack();
                    break;
                case FighterState.Lunge:
                    if (Ai == "bossKnight") { UpdateCharge(); break; }
                    vx = lungeDir * def.speed * 2.6f;
                    vy = 0;
                    if (stateTime > 90 && stateTime < 420) TryHitPlayer(def.attackRange * 0.35f, 1.1f, 260, 0, 500);
                    if (stateTime >= 480) { SetState(FighterState.Recover); vx = 0; }
                    break;
                case FighterState.Attack:
                    vx = vy = 0;
                    if (Ai == "tentacle") { if (stateTime >= 70 && stateTime <= 220) TryHitPlayer(def.ai.reach, def.ai.power, 300, 0, 450, false, def.ai.jumpable); }
                    else if (!Ranged && stateTime >= 70 && stateTime <= 190) TryHitPlayer(def.attackRange, 1, 220, 0, 420);
                    if (stateTime >= 360) SetState(FighterState.Recover);
                    break;
                case FighterState.Slam:
                    vx = 0;
                    break;
                case FighterState.Stomp:
                    vx = vy = 0;
                    if (stateTime >= StompWindup)
                    {
                        if (Ai == "bossOctopus") OctopusSlamLand();
                        else if (Ai == "bossKnight") KnightSlamLand();
                        else if (def.behavior == EnemyBehavior.BossGuardian)
                        {
                            // 砸地震波: a wide ground wave that launches; players in the air (z > World.JumpDodgeZ) are missed.
                            Fx.Shake(260, 0.016f);
                            Fx.Ring(x, y, 320, 0xc9b28a, y - 1);
                            Fx.Dust(x, y, 18, 2.2f);
                            world.Sfx.Play("guardianQuake");
                            TryHitPlayer(300, 1.3f, 460, 520, 500, true);
                        }
                        else
                        {
                            Fx.Shake(220, 0.014f);
                            Fx.Ring(x, y, 240, 0x9be15d, y - 1);
                            Fx.Dust(x, y, 14, 2);
                            world.Sfx.Play("thunder", 0.8f);
                            TryHitPlayer(230, 1.4f, 420, 480, 500, true);
                        }
                        SetState(FighterState.Recover);
                    }
                    break;
                case FighterState.Beam:
                    vx = vy = 0;
                    if (stateTime < BeamWarnMs)
                    {
                        // Telegraph: a red line of sparks along the lane, refreshed every 80 ms.
                        if ((int)(stateTime / 80) != (int)((stateTime - ms) / 80))
                            for (int k = 1; k <= 7; k++) Fx.Spark(x + beamDir * (60 + k * 95), y - 60, 0xff4d4d, 0.6f);
                    }
                    else if (!beamFired)
                    {
                        beamFired = true;
                        if (Ai == "bossOctopus")
                        {
                            // 噴墨: a straight jet; being hit darkens the view for a while.
                            var ink = def.ai.ink;
                            world.SpawnProjectile(new ProjectileOpts
                            {
                                owner = this, targets = Team.Player, x = x + beamDir * 60, y = y, z = 60, dir = beamDir, speed = 1800, color = 0x3a2a5a,
                                range = ink.range, pierce = 9, make = _ =>
                                {
                                    var hit = MakeHit(ink.power, 200, 0, 300, beamDir);
                                    hit.inkMs = ink.darkMs; hit.inkVision = ink.visionRadius;
                                    return hit;
                                },
                            });
                        }
                        else
                        world.SpawnProjectile(new ProjectileOpts
                        {
                            owner = this, targets = Team.Player, x = x + beamDir * 60, y = y, z = 60, dir = beamDir, speed = 2600, color = 0xff4d4d,
                            range = 760, pierce = 9, make = _ => MakeHit(1.6f, 300, 0, 600, beamDir),
                        });
                        world.Sfx.Play("guardianBeam");
                        Fx.Shake(200, 0.01f);
                    }
                    if (stateTime >= BeamWarnMs + 300) SetState(FighterState.Recover);
                    break;
                case FighterState.Recover:
                    vx *= 0.85f;
                    if (stateTime >= (def.boss ? 500 : 400))
                    {
                        retreatUntil = def.behavior == EnemyBehavior.Lunger && !def.boss && Ai != "alphaWolf" ? Now + 900 : 0; // 狼王 stays in the fight after a bite
                        SetState(FighterState.Idle);
                        if (Ai == "tentacle") { Submerged = true; BubbleUntil = 0; submergeUntil = Now + def.ai.retreatMs; Fx.Dust(x, y, 6, 1f); }
                    }
                    break;
                case FighterState.Hurt:
                    vx *= 0.86f;
                    vy = 0;
                    if (Now >= stunUntil) SetState(FighterState.Idle);
                    break;
                case FighterState.Knock:
                    break;
                case FighterState.Down:
                    vx *= 0.8f;
                    if (stateTime >= 700) SetState(FighterState.Idle);
                    break;
                case FighterState.Frozen:
                case FighterState.Dying:
                    break;
            }
            bool landed = Physics(dt, xMin, xMax);
            if (!landed && state == FighterState.Knock && z <= 0 && vz <= 0 && stateTime > 150) landed = true; // knocked while grounded: resolve instead of sliding
            if (landed) OnLand();
            if (def.behavior == EnemyBehavior.Flyer && !dead && state != FighterState.Knock && state != FighterState.Down)
            {
                // (A knocked bee falls and lands like everyone else; hovering through Knock left it sliding forever.)
                // Bees hover instead of falling; a dive drops them to the player's height.
                float hover = state == FighterState.Attack && Ai != "bomber" ? 10 : 58 + Mathf.Sin((float)((Now + phase) / 180)) * 9;
                z += (hover - z) * Math.Min(1, dt * 10);
                vz = 0;
            }
        }

        /// <summary>True when moving in direction <paramref name="dir"/> would leave the strip the player can reach.</summary>
        bool Cornered(float dir)
        {
            var (pmin, pmax) = world.PlayerBounds();
            return (dir < 0 && x <= pmin + 70) || (dir > 0 && x >= pmax - 70);
        }

        void OnLand()
        {
            Fx.Dust(x, y, def.boss ? 8 : 3, def.boss ? 1.6f : 0.8f);
            if (state == FighterState.Knock)
            {
                Fx.Ring(x, y, 40, 0xffffff, y - 1);
                if (dead) Die();
                else
                {
                    vx = 0;
                    SetState(def.boss ? FighterState.Recover : FighterState.Down);
                }
            }
            else if (state == FighterState.Slam)
            {
                Fx.Shake(180, 0.012f);
                Fx.Ring(x, y, 190, 0xff9fc0, y - 1);
                TryHitPlayer(170, 1.3f, 400, 460, 500, true);
                SetState(FighterState.Recover);
            }
            else if (state == FighterState.Idle || state == FighterState.Walk)
            {
                vx = 0;
            }
        }

        /// <summary>Damage that never interrupts (poison ticks).</summary>
        void ApplyDot(int dmg, int color)
        {
            hp -= dmg;
            Fx.Number(x + Rng.Between(-10, 10), y - h - 20 - z, $"{dmg}", color);
            if (hp <= 0)
            {
                hp = 0;
                dead = true;
                frozenUntil = 0;
                vz = 420;
                z = Math.Max(z, 1);
                vx = -facing * 220;
                SetState(FighterState.Knock);
                world.OnEnemyKilled(this);
            }
        }

        static float Clamp1(float v) => Mathf.Clamp(v, -1, 1);

        void Think()
        {
            var p = P;
            bool decoy = world.DecoyActive;
            if (p == null || p.dead || (p.Hidden && !decoy))
            {
                // Nothing to chase: stand around (hidden players are invisible to enemies).
                vx = vy = 0;
                if (state != FighterState.Idle) SetState(FighterState.Idle);
                return;
            }
            // A decoy (影分身) draws the chase; attacks still check the real player's position, so they swing at air.
            float dx = (decoy ? world.DecoyX : p.x) - x;
            float dy = (decoy ? world.DecoyY : p.y) - y;
            float dist = Math.Abs(dx);
            if (PetrifiedBoss)
            {
                // 石化 phase: a statue again — still and invulnerable while its mummies come out.
                vx = vy = 0;
                if (state != FighterState.Idle) SetState(FighterState.Idle);
                return;
            }
            if (Entering)
            {
                // 狼王 walks about 220 px into the view, then howls; its first bite comes 600 ms after the howl ends.
                facing = dx >= 0 ? 1 : -1;
                if (Math.Abs(x - enterFromX) < 280 && dist > def.w / 2 + 120)
                {
                    vx = Math.Sign(dx) * def.speed * SpeedMult; vy = 0;
                    if (state != FighterState.Walk) SetState(FighterState.Walk);
                    return;
                }
                Entering = false;
                HowlUntil = Now + def.ai.howlMs;
                attackReadyAt = HowlUntil + 600;
                world.Sfx.Play("wolfHowl");
                Fx.Shake(260, 0.006f);
                Fx.Ring(x, y, 220, 0xdcdcf0, y - 1);
            }
            if (Howling)
            {
                vx = vy = 0;
                if (state != FighterState.Idle) SetState(FighterState.Idle);
                return;
            }
            if (Hiding || Blocking || Staggered || Broken)
            {
                vx = vy = 0;
                if (state != FighterState.Idle) SetState(FighterState.Idle);
                return;
            }
            if (Ai == "tentacle" && Submerged) { ThinkSubmerged(p); return; }
            facing = dx >= 0 ? 1 : -1;
            float sp = def.speed * SpeedMult;
            if (Rooted && !def.boss) sp = 0;
            // 10-D1: at most two ordinary monsters attack at once; the others wait just outside their reach.
            bool slot = world.AttackSlotFree(this);
            bool canAttack = Now >= attackReadyAt && slot;
            float holdDist = def.attackRange + 50;
            bool aligned = Math.Abs(dy) < 36;
            int sdx = Math.Sign(dx);

            switch (def.behavior)
            {
                case EnemyBehavior.Hopper:
                    if (!Airborne)
                    {
                        if (dist < def.attackRange && aligned && canAttack) { SetState(FighterState.Windup); return; }
                        vz = 330;
                        z = 1;
                        vx = sdx * sp * (dist > (slot ? 60 : holdDist) ? 1 : 0);
                        vy = Clamp1(dy) * sp * 0.5f;
                    }
                    return;
                case EnemyBehavior.Melee:
                case EnemyBehavior.Reviver:
                    if (dist < def.attackRange && aligned && canAttack) { SetState(FighterState.Windup); return; }
                    vx = dist > def.attackRange * 0.7f ? sdx * sp : 0;
                    vy = Clamp1(dy / 20) * sp * 0.7f;
                    break;
                case EnemyBehavior.Burrower:
                {
                    var bd = def.burrow;
                    if (Burrowed)
                    {
                        vx = vy = 0;
                        if (state != FighterState.Idle) SetState(FighterState.Idle);
                        if (bd == null) { Burrowed = false; break; }
                        // Left behind under the sand, the room could not be cleared without hunting for the pile (design doc 10
                        // §10.6): buried and more than 320 px away for 3 s, it tunnels to 200 px from the player, on the side it
                        // was on. One worm at a time, 3 s apart; sand flies at the old spot, the pile shows up 400 ms later, and
                        // the usual warning before it bursts out is not shortened.
                        if (tunnelAt > 0)
                        {
                            if (Now < tunnelAt) return;
                            tunnelAt = 0; farSince = 0;
                            var (bmin, bmax) = world.PlayerBounds();
                            int side = Math.Sign(x - p.x); if (side == 0) side = 1;
                            float tx = p.x + side * 200;
                            if (tx < bmin + 40 || tx > bmax - 40) tx = p.x - side * 200;
                            x = Mathf.Clamp(tx, bmin + 40, bmax - 40);
                            Fx.Dust(x, y, 8, 1.2f);
                            return;
                        }
                        if (EmergeAt <= 0 && dist > 320)
                        {
                            if (farSince <= 0) farSince = Now;
                            else if (Now - farSince >= 3000 && Now - world.LastTunnelAt >= 3000)
                            {
                                world.LastTunnelAt = Now; tunnelAt = Now + 400;
                                Fx.Dust(x, y, 10, 1.4f);
                                return;
                            }
                        }
                        else farSince = 0;
                        if (EmergeAt <= 0 && dist < bd.triggerRange && Math.Abs(dy) < 90)
                        {
                            // The pile starts shaking; the worm bursts out emergeDelay later.
                            EmergeAt = Now + bd.emergeDelay;
                            Fx.Number(x, y - 40, "!", 0xe0c070, true);
                            world.RequestHint("hint.burrow");
                        }
                        if (EmergeAt > 0 && Now >= EmergeAt)
                        {
                            Burrowed = false; EmergeAt = 0; lastNearAt = Now;
                            vz = 380; z = 1;
                            Fx.Dust(x, y, 12, 1.5f);
                            Fx.Ring(x, y, 110, 0xe0c070, y - 1);
                            world.Sfx.Play("wormEmerge");
                            attackReadyAt = Now + 500;
                        }
                        return;
                    }
                    if (bd == null || dist < bd.triggerRange * 1.6f) lastNearAt = Now;
                    else if (Now - lastNearAt > bd.rest && !Airborne)
                    {
                        // Nobody near for a while: back under the sand.
                        Burrowed = true; vx = vy = 0; struck.Clear();
                        Fx.Dust(x, y, 8, 1.2f);
                        if (state != FighterState.Idle) SetState(FighterState.Idle);
                        return;
                    }
                    goto case EnemyBehavior.Melee;
                }
                case EnemyBehavior.Crab:
                    // Sidles: mostly horizontal, drifting onto the player's lane only once close.
                    if (dist < def.attackRange && aligned && canAttack) { SetState(FighterState.Windup); return; }
                    vx = dist > def.attackRange * 0.7f ? sdx * sp : 0;
                    vy = dist < def.attackRange * 2.5f ? Clamp1(dy / 20) * sp * 0.35f : 0;
                    break;
                case EnemyBehavior.BossGuardian:
                    if (Ai == "bossOctopus")
                    {
                        // Only the two moves the art has: the slam (also up close) and the ink jet from range.
                        if (canAttack)
                        {
                            if (dist > 300 && dist < def.ai.ink.range && Rng.Chance(0.5)) StartBeam(sdx);
                            else StartOctopusSlam(p);
                            return;
                        }
                        vx = sdx * sp * (dist > 220 ? 1 : 0);
                        break;
                    }
                    if (canAttack)
                    {
                        if (dist < def.attackRange && aligned) { SetState(FighterState.Windup); return; }
                        if (dist > 150 && dist < 460 && Rng.Chance(0.012)) { StartQuake(); return; }
                        if (dist > 220 && dist < 720 && Math.Abs(dy) < 60 && Rng.Chance(0.014)) { StartBeam(sdx); return; }
                    }
                    vx = sdx * sp * (dist > 130 ? 1 : 0);
                    vy = Clamp1(dy / 20) * sp * 0.5f;
                    break;
                case EnemyBehavior.Lunger:
                {
                    if (Ai == "bossKnight")
                    {
                        if (canAttack)
                        {
                            if (dist < def.ai.slam.reach * 0.8f) { StartKnightSlam(); return; }
                            lungeDir = sdx == 0 ? 1 : sdx;
                            world.RequestHint("hint.knightCharge");
                            Fx.Number(x, y - h - 40, "!!", 0xff4d4d, true);
                            SetState(FighterState.Windup);
                            return;
                        }
                        vx = sdx * sp * (dist > 170 ? 1 : 0);
                        break;
                    }
                    // Never back off past where the player can follow: a wolf pinned against the room edge
                    // used to retreat forever and become unreachable.
                    bool cornered = Cornered(-sdx);
                    if (Now < retreatUntil && !cornered)
                    {
                        vx = -sdx * sp * 0.8f;
                        vy = Clamp1(-dy / 20) * sp * 0.4f;
                        break;
                    }
                    if (cornered) retreatUntil = 0;
                    if (dist < def.attackRange && (dist > 90 || cornered) && aligned && canAttack) { lungeDir = sdx == 0 ? 1 : sdx; if (Ai == "alphaWolf") world.RequestHint("hint.wolfKing"); SetState(FighterState.Windup); return; }
                    vx = sdx * sp * (dist > 150 ? 1 : cornered ? 0 : -0.6f);
                    vy = Clamp1(dy / 20) * sp * 0.7f;
                    break;
                }
                case EnemyBehavior.BossSlime:
                    if (canAttack && aligned)
                    {
                        if (dist < def.attackRange) { SetState(FighterState.Windup); return; }
                        if (dist < 420 && Rng.Chance(0.012)) { StartSlam(dx); return; }
                    }
                    vx = sdx * sp * (dist > 90 ? 1 : 0);
                    vy = Clamp1(dy / 20) * sp * 0.6f;
                    break;
                case EnemyBehavior.Flyer:
                    // Circle in from the side, then sting when lined up.
                    if (Ai == "bomber")
                    {
                        // 海盜鸚鵡: hovers at throwing distance and lobs bombs at where the player stands.
                        if (dist < def.ai.throwRange && canAttack) { SetState(FighterState.Windup); return; }
                        vx = KeepDistance(dist, sdx, sp);
                        break;
                    }
                    if (dist < def.attackRange && aligned && canAttack) { SetState(FighterState.Windup); return; }
                    vx = sdx * sp * (dist > 70 ? 1 : Cornered(-sdx) ? 0 : -0.4f);
                    vy = Clamp1(dy / 16) * sp * 0.8f;
                    break;
                case EnemyBehavior.Turret:
                    // Rooted: turn to face, spit when the player is roughly on the same lane.
                    vx = vy = 0;
                    if (Ai == "tentacle")
                    {
                        if (dist < def.ai.reach && canAttack) { SetState(FighterState.Windup); return; }
                        break;
                    }
                    if (Ai == "frostCaster")
                    {
                        // 冰靈: drifts to keep its distance and breathes a slow frost cloud.
                        if (dist < def.attackRange && canAttack) { world.RequestHint("hint.iceSpirit"); SetState(FighterState.Windup); return; }
                        vx = KeepDistance(dist, sdx, sp);
                        break;
                    }
                    if (dist < def.attackRange && dist > 60 && Math.Abs(dy) < 70 && canAttack) { SetState(FighterState.Windup); return; }
                    break;
                case EnemyBehavior.BossTreant:
                    if (canAttack && aligned)
                    {
                        if (dist < def.attackRange) { SetState(FighterState.Windup); return; }
                        if (dist < 300 && Rng.Chance(0.015))
                        {
                            Fx.Number(x, y - h - 40, "!", 0x9be15d, true);
                            attackReadyAt = Now + def.attackCd + 1200;
                            SetState(FighterState.Stomp);
                            return;
                        }
                    }
                    vx = sdx * sp * (dist > 120 ? 1 : 0);
                    vy = Clamp1(dy / 20) * sp * 0.5f;
                    break;
            }
            if (!slot && Now >= attackReadyAt && dist < holdDist && !Ranged)
                vx = dist > holdDist - 30 || Cornered(-sdx) ? 0 : -sdx * sp * 0.5f; // waiting for a turn: hover out of reach
            // A boss stops one body away instead of walking into the player (審查部 12/2: it covered the hero).
            if ((def.boss || Ai == "alphaWolf") && dist < def.w / 2 + 80 && Math.Sign(vx) == sdx) vx = 0;
            // 10-D2: monsters standing inside each other drift apart, so a crowd on the single lane stays readable.
            if (!def.boss && def.behavior != EnemyBehavior.Turret && !Airborne)
                foreach (var o in world.Enemies)
                {
                    if (o == this || o.dead || o.def.boss || o.Airborne) continue;
                    float gap = x - o.x;
                    if (Math.Abs(gap) >= 36) continue;
                    vx += (gap > 0 || (gap == 0 && GetHashCode() > o.GetHashCode()) ? 1 : -1) * 60f * (1 - Math.Abs(gap) / 36f);
                }
            bool moving = Math.Abs(vx) + Math.Abs(vy) > 1;
            if (moving && state != FighterState.Walk) SetState(FighterState.Walk);
            if (!moving && state != FighterState.Idle) SetState(FighterState.Idle);
        }

        void StartQuake()
        {
            Fx.Number(x, y - h - 40, "!", 0xc9b28a, true);
            attackReadyAt = Now + def.attackCd + 1400;
            world.RequestHint("hint.guardianQuake");
            SetState(FighterState.Stomp);
        }

        void StartBeam(int sdx)
        {
            beamDir = sdx == 0 ? facing : sdx;
            facing = beamDir;
            beamFired = false;
            attackReadyAt = Now + def.attackCd + 1600;
            Fx.Number(x, y - h - 40, "!!", 0xff4d4d, true);
            world.Sfx.Play("guardianBeamWarn");
            world.RequestHint(Ai == "bossOctopus" ? "hint.octopusInk" : "hint.guardianBeam");
            SetState(FighterState.Beam);
        }

        /// <summary>Boss HP-fraction phases (ruinGuardian): petrify spawns helpers and makes the boss invulnerable for a while; enrage raises ATK.</summary>
        void CheckPhases()
        {
            if (def.phases == null || hp <= 0) return;
            for (int i = 0; i < def.phases.Count; i++)
            {
                var ph = def.phases[i];
                if (phasesDone.Contains(i) || hp > maxHp * ph.at) continue;
                phasesDone.Add(i);
                // petrify (石像) and submerge (章魚) take the boss out of the fight while helpers come; summon (骷髏騎士) only calls helpers.
                if (ph.action == "petrify" || ph.action == "submerge" || ph.action == "summon")
                {
                    if (ph.action != "summon")
                    {
                        PetrifiedUntil = Now + (ph.duration > 0 ? ph.duration : 4000);
                        vx = vy = 0;
                        SetState(FighterState.Idle);
                    }
                    if (ph.dark) world.PhaseDark = 0.55f; // 骷髏騎士: the room goes dark for the rest of the fight
                    bool stone = ph.action == "petrify";
                    bool howl = Ai == "alphaWolf";
                    if (howl)
                    {
                        // 狼王 stops to howl while the pack arrives: an opening for the player.
                        HowlUntil = Now + def.ai.summonHowlMs;
                        attackReadyAt = Math.Max(attackReadyAt, HowlUntil + 300);
                        vx = vy = 0;
                    }
                    int col = stone ? 0xc9b28a : ph.action == "submerge" ? 0x6fc3df : 0xb9a6ff;
                    Fx.Ring(x, y, 200, col, y - 1);
                    Fx.Number(x, y - (howl ? Mathf.Max(h, def.spriteH) + 100 : h + 60), stone ? "石化！" : ph.action == "submerge" ? "潛入水中！" : howl ? "嗷嗚——！" : "召喚！", col, true);
                    world.Sfx.Play(stone ? "guardianPetrify" : howl ? "wolfHowl" : "bossGrowl");
                    if (ph.spawn != null)
                        for (int k = 0; k < ph.spawn.Count; k++)
                        {
                            float sx = x + (k % 2 == 0 ? -1 : 1) * (160 + 40 * (k / 2));
                            var helper = world.SpawnEnemy(GameDb.Enemy(ph.spawn[k]), Mathf.Clamp(sx, 60, world.StageWidth - 60), y, 1f, atkMult);
                            helper.attackReadyAt = Now + 800;
                            Fx.Dust(helper.x, helper.y, 8, 1.2f);
                        }
                }
                else if (ph.action == "enrage")
                {
                    Enraged = true;
                    atkMult *= ph.mult > 0 ? ph.mult : 1.3f;
                    Fx.Number(x, y - h - 60, "狂怒！", 0xff4d4d, true);
                    Fx.Aura(x, y, 0xff4d4d);
                    world.Sfx.Play("bossGrowl");
                }
            }
        }

        void StartSlam(float dx)
        {
            Fx.Number(x, y - h - 40, "!", Colors.Crit, true);
            vz = 820;
            z = 1;
            vx = Mathf.Clamp(dx / 0.9f, -520, 520);
            attackReadyAt = Now + def.attackCd + 800;
            SetState(FighterState.Slam);
        }

        void DoAttack()
        {
            attackReadyAt = Now + def.attackCd;
            if (def.behavior == EnemyBehavior.Lunger) { SetState(FighterState.Lunge); return; }
            if (Ai == "bomber") { ThrowBomb(); SetState(FighterState.Attack); return; }
            if (Ai == "frostCaster")
            {
                int fdir = facing; var ai = def.ai;
                world.SpawnProjectile(new ProjectileOpts
                {
                    owner = this, targets = Team.Player, x = x + fdir * 30, y = y, z = 30, dir = fdir, speed = ai.puffSpeed, color = 0xbfe9ff,
                    range = ai.range, make = _ =>
                    {
                        var hit = MakeHit(ai.power, 60, 0, 150, fdir);
                        hit.slowMult = ai.slow; hit.slowMs = ai.slowMs;
                        return hit;
                    },
                });
                world.Sfx.Play("arrow", 0.5f);
                SetState(FighterState.Attack);
                return;
            }
            if (def.behavior == EnemyBehavior.Turret && Ai != "tentacle")
            {
                int dir = facing;
                int shots = Math.Max(1, def.volley); // 仙人掌哨: a volley of needles 120 ms apart
                for (int i = 0; i < shots; i++)
                {
                    world.Delay(i * 120, () =>
                    {
                        if (dead) return;
                        world.SpawnProjectile(new ProjectileOpts
                        {
                            owner = this, targets = Team.Player, x = x + dir * 30, y = y, z = 30, dir = dir, speed = 430, color = 0x9bd45a,
                            range = def.attackRange + 80, make = _ => MakeHit(1, 240, 0, 400, dir),
                        });
                        world.Sfx.Play("arrow", 0.6f);
                    });
                }
                SetState(FighterState.Attack);
                return;
            }
            SetState(FighterState.Attack);
            Fx.Slash(x + facing * 30, y - h * 0.5f, facing, 0xffffff, 40 + def.w * 0.3f, y);
        }

        double farSince, tunnelAt;

        float KeepDistance(float dist, int sdx, float sp)
        {
            var kd = def.ai.keepDist;
            float near = kd != null && kd.Length > 0 ? kd[0] : 200, far = kd != null && kd.Length > 1 ? kd[1] : near + 120;
            // Stragglers (design doc 10 §10.6): with only distance-keepers left they stop backing off and close to 120 px,
            // so the room does not end in a chase. A new wave restores the usual spacing.
            if (world.OnlyKeepersLeft) return dist > 120 ? sdx * sp : 0;
            if (dist < near) return Cornered(-sdx) ? 0 : -sdx * sp;
            return dist > far ? sdx * sp : 0;
        }

        /// <summary>海盜鸚鵡: the bomb flies to where the player stood, a red circle shows for fuseMs, then it blows up.</summary>
        void ThrowBomb()
        {
            var p = P; var ai = def.ai;
            if (p == null) return;
            float tx = p.x, ty = p.y;
            Fx.Lob(x, y, z + 20, tx, ty, ai.flightMs, "parrot_bomb");
            world.Sfx.Play("arrow", 0.5f);
            world.Delay(ai.flightMs, () =>
            {
                world.SpawnZone(new ZoneOpts { x = tx, y = ty, radius = ai.radius, duration = ai.fuseMs, color = 0xff3b3b, what = "warn" });
                world.RequestHint("hint.parrotBomb");
                world.Delay(ai.fuseMs, () =>
                {
                    Fx.Ring(tx, ty, ai.radius * 1.3f, 0xff8a3b, ty - 1);
                    Fx.Dust(tx, ty, 10, 1.6f);
                    Fx.Shake(140, 0.008f);
                    world.Sfx.Play("thunder", 0.7f);
                    var pl = world.Player;
                    if (pl == null || pl.dead || Math.Abs(pl.x - tx) > ai.radius + pl.w / 2) return;
                    int dir = pl.x >= tx ? 1 : -1;
                    if (pl.ReflectsProjectiles)
                    {
                        // 潮汐之鏡: the blast is thrown back at the parrot.
                        if (!dead) TakeHit(pl.MakeHit(this, 1.2f, Element.Neutral, false, 160, 0, 300));
                        Fx.Spark(pl.x, pl.y - 60, 0xffe08a, 1.3f);
                        return;
                    }
                    pl.TakeHit(MakeHit(ai.power, 300, 380, 400, dir));
                });
            });
        }

        /// <summary>觸手 under water: waits out the retreat, moves to the water nearest the player, bubbles, then comes up.</summary>
        void ThinkSubmerged(Player p)
        {
            vx = vy = 0;
            if (state != FighterState.Idle) SetState(FighterState.Idle);
            if (BubbleUntil <= 0)
            {
                if (Now < submergeUntil) return;
                Relocate(p);
                BubbleUntil = Now + def.ai.bubbleMs;
            }
            if (Now >= rippleAt) { rippleAt = Now + 160; Fx.Ring(x + Rng.Between(-16, 16), y, 34, 0xbfe9ff, y - 1); world.RequestHint("hint.tentacle"); }
            if (Now >= BubbleUntil)
            {
                Submerged = false; BubbleUntil = 0;
                facing = p.x >= x ? 1 : -1;
                attackReadyAt = Now + def.ai.emergeMs;
                Fx.Dust(x, y, 8, 1.2f);
                Fx.Ring(x, y, 70, 0xbfe9ff, y - 1);
            }
        }

        /// <summary>Moves to the point of water closest to the player, but not right under their feet.</summary>
        void Relocate(Player p)
        {
            var water = world.Features?.water;
            if (water == null || water.Count == 0 || p == null) return;
            float best = x, bestD = float.MaxValue;
            foreach (var w in water)
            {
                float a = Math.Min(w.x0, w.x1) + 40, b = Math.Max(w.x0, w.x1) - 40;
                if (b < a) a = b = (w.x0 + w.x1) / 2;
                float c = Mathf.Clamp(p.x, a, b);
                // Keep 130 px from the player when the pool is wide enough.
                if (Math.Abs(c - p.x) < 130)
                {
                    float left = p.x - 130, right = p.x + 130;
                    bool lOk = left >= a, rOk = right <= b;
                    if (lOk && rOk) c = Rng.Chance(0.5) ? left : right; else if (lOk) c = left; else if (rOk) c = right;
                }
                c = Mathf.Clamp(c, 60, world.StageWidth - 60);
                float d = Math.Abs(c - p.x);
                if (d < bestD) { bestD = d; best = c; }
            }
            x = best;
        }

        // ---- 船塢大章魚 ----
        void StartOctopusSlam(Player p)
        {
            var sl = def.ai.slam;
            slamX = p.x;
            attackReadyAt = Now + def.attackCd + sl.windup;
            Fx.Number(x, y - h - 40, "!", 0xff4d4d, true);
            world.RequestHint("hint.octopusSlam");
            world.SpawnZone(new ZoneOpts { x = slamX, y = y, radius = sl.zoneWidth / 2, duration = sl.windup, color = 0xff3b3b, what = "warn" });
            SetState(FighterState.Stomp);
        }

        void OctopusSlamLand()
        {
            var sl = def.ai.slam; var p = P;
            Fx.Shake(260, 0.016f);
            Fx.Ring(slamX, y, sl.shockRadius, 0x6fc3df, y - 1);
            Fx.Dust(slamX, y, 18, 2.2f);
            world.Sfx.Play("guardianQuake");
            if (p == null || p.dead) return;
            float d = Math.Abs(p.x - slamX);
            // Inside the red zone the tentacle lands on the player; the shockwave around it can be jumped.
            bool hit = d < sl.zoneWidth / 2 + p.w / 2 ? p.z <= 90 : d < sl.shockRadius && p.z <= World.JumpDodgeZ;
            if (hit) p.TakeHit(MakeHit(sl.power, 460, 520, 500, p.x >= slamX ? 1 : -1));
        }

        // ---- 骷髏騎士 ----
        void StartKnightSlam()
        {
            attackReadyAt = Now + def.attackCd + def.ai.slam.windup;
            Fx.Number(x, y - h - 40, "!", 0xbfe9ff, true);
            world.SpawnZone(new ZoneOpts { x = x + facing * def.ai.slam.reach / 2, y = y, radius = def.ai.slam.reach / 2, duration = def.ai.slam.windup, color = 0xff3b3b, what = "warn" });
            SetState(FighterState.Stomp);
        }

        void KnightSlamLand()
        {
            var sl = def.ai.slam; var p = P;
            Fx.Shake(220, 0.014f);
            for (int k = 1; k <= 4; k++) Fx.Pillar(x + facing * sl.reach * k / 4f, y, 0xbfe9ff, "ice_spikes");
            Fx.Dust(x + facing * 80, y, 12, 1.8f);
            world.Sfx.Play("guardianQuake");
            if (p == null || p.dead) return;
            float dx = p.x - x;
            if (Math.Sign(dx) == facing && Math.Abs(dx) < sl.reach + p.w / 2 && p.z <= World.JumpDodgeZ)
                p.TakeHit(MakeHit(sl.power, 420, 480, 500, facing));
        }

        /// <summary>衝鋒: runs `distance` px in a straight line; hitting the room's edge leaves the knight stunned.</summary>
        void UpdateCharge()
        {
            var ch = def.ai.charge;
            if (stateTime <= world.LastDt * 1000 + 0.5f) lungeFromX = x;
            vx = lungeDir * Math.Max(700f, def.speed * ch.speedMult);
            vy = 0;
            TryHitPlayer(def.w * 0.5f + 10, ch.power, 420, 300, 500);
            var (pmin, pmax) = world.PlayerBounds();
            if ((lungeDir < 0 && x <= pmin + 12) || (lungeDir > 0 && x >= pmax - 12))
            {
                vx = 0;
                StaggerUntil = Now + ch.wallStaggerMs;
                Fx.Shake(260, 0.016f);
                Fx.Dust(x, y, 14, 2f);
                Fx.Number(x, y - h - 40, "撞牆！", 0xffd36b, true);
                world.Sfx.Play("guardianQuake");
                SetState(FighterState.Idle);
            }
            else if (Math.Abs(x - lungeFromX) >= ch.distance) { vx = 0; SetState(FighterState.Recover); }
        }

        /// <summary>How long the beam is telegraphed before it fires (設計文件 10-C2: 700 → 900 ms).</summary>
        public const float BeamWarnMs = 900f;

        void TryHitPlayer(float range, float powerMult, float knock, float launch, float stun, bool circle = false, bool jumpable = false)
        {
            var p = P;
            if (p == null || struck.Contains(p) || p.dead) return;
            float dx = p.x - x;
            bool inRange = circle
                ? World.InCircle(p.x, p.y, x, y, range)
                : Math.Sign(dx) == facing && Math.Abs(dx) < range + p.w / 2 && Math.Abs(p.y - y) < 50;
            // Ground waves are jumped over at the shared threshold; a direct strike still reaches a jumping player.
            if (!inRange || p.z > (circle || jumpable ? World.JumpDodgeZ : 90f)) return;
            struck.Add(p);
            int dir = Math.Sign(dx);
            var hit = MakeHit(powerMult, knock, launch, stun, dir == 0 ? 1 : dir);
            hit.melee = !def.boss && !circle;
            if (Ai == "hopperStatus")
            {
                // 毒布丁 / 冰布丁: the bite leaves poison or a slow.
                if (def.ai.status == "poison") { hit.playerPoisonDps = def.atk * atkMult * def.ai.dpsAtk; hit.playerPoisonMs = def.ai.ms; }
                else { hit.slowMult = def.ai.mult; hit.slowMs = def.ai.ms; }
            }
            p.TakeHit(hit);
        }

        HitInfo MakeHit(float powerMult, float knock, float launch, float stun, int dir)
        {
            var p = P;
            float pdef = p != null ? (float)p.d.def : 0;
            int dmg = Math.Max(1, (int)StatFormulas.JsRound(BaseDamage(def.atk * atkMult, powerMult, pdef, GameDb.Rules.enemyDamage) * (0.9 + Rng.NextDouble() * 0.2)));
            return new HitInfo { damage = dmg, crit = false, mult = 1, element = def.element, dir = dir, knock = knock, launch = launch, stun = stun, source = this };
        }

        /// <summary>
        /// Pre-roll enemy damage: a plain atk − def×coef subtraction with a floor of atk × minFraction, so high-DEF
        /// classes still take pressure late in a run (growth curve v2 E1).
        /// </summary>
        public static double BaseDamage(double atk, double powerMult, double def, EnemyDamage rule)
        {
            double floor = atk * (rule?.minFraction ?? 0);
            double raw = atk * powerMult - def * (rule?.defCoef ?? 0.6);
            return Math.Max(floor, raw);
        }

        public override bool TakeHit(HitInfo h)
        {
            // Effects raised while taking the hit belong to this fighter's depth, not the attacker's.
            float lane = world.FxLane;
            world.FxLane = y;
            try { return TakeHitCore(h); }
            finally { world.FxLane = lane; }
        }

        bool TakeHitCore(HitInfo h)
        {
            if (Pile)
            {
                // 繃帶堆: break it before the mummy gets back up.
                pileHp -= h.damage;
                Fx.Number(x, y - 40, $"{h.damage}", 0xe0d6b0);
                Fx.Spark(x, y - 20, 0xe0d6b0, 0.8f);
                Flash(Colors.White, 60);
                world.Sfx.Play("hit");
                if (h.source == world.Player) world.RegisterHit();
                if (pileHp <= 0)
                {
                    Pile = false; revived = true; dyingSince = Now;
                    Fx.Dust(x, y, 10, 1.4f);
                    Fx.Number(x, y - 60, "打碎！", 0xe0d6b0, true);
                    world.Sfx.Play("pileBreak");
                    world.Delay(DyingMs, () => world.RemoveEnemy(this));
                }
                return true;
            }
            if (dead || Burrowed) return false;
            if (PetrifiedBoss)
            {
                Fx.Number(x, y - this.h - 30 - z, "石化", 0xc9b28a);
                Fx.Spark(x, y - this.h / 2 - z, 0xc9b28a, 0.8f);
                world.Sfx.Play("guard");
                return false;
            }
            lastHitElement = h.element;
            if (Ai == "hermit" && h.source != null)
            {
                var ai = def.ai;
                bool front = Math.Sign(h.source.x - x) == facing || h.source.x == x;
                if (Hiding)
                {
                    if (h.launch > 0 && ai.breakOnLaunch)
                    {
                        // A launcher cracks the shell open: stunned and soft for a moment.
                        HideUntil = 0; BrokenUntil = Now + ai.brokenStunMs; hideReadyAt = Now + ai.cooldown;
                        h.launch = 0;
                        Fx.Number(x, y - this.h - 60 - z, "破殼！", 0xff9f43, true);
                        Fx.Dust(x, y, 10, 1.4f);
                        Fx.Spark(x, y - this.h / 2, 0xffe0b0, 1.6f);
                        world.Sfx.Play("pileBreak");
                    }
                    else if (front)
                    {
                        h.damage = Math.Max(1, (int)StatFormulas.JsRound(h.damage * ai.hideFrontMult));
                        h.knock = 0; h.stun = 0;
                        Fx.Number(x, y - this.h - 60 - z, "硬殼", 0xa0a0ff, true);
                        Fx.Spark(x + facing * 20, y - this.h / 2 - z, 0xdfe6ff, 1.4f);
                        world.Sfx.Play("crabShellHit");
                        world.RequestHint("hint.hermit");
                    }
                }
                else if (front && !Broken && Now >= hideReadyAt)
                {
                    frontHits = Now - frontHitsAt < 2000 ? frontHits + 1 : 1;
                    if (frontHits == 1) frontHitsAt = Now;
                    if (frontHits >= ai.hideAfterHits)
                    {
                        frontHits = 0;
                        HideUntil = Now + ai.hideMs; hideReadyAt = Now + ai.hideMs + ai.cooldown;
                        Fx.Number(x, y - this.h - 60 - z, "縮殼", 0xa0a0ff, true);
                        world.Sfx.Play("crabShellHit");
                        world.RequestHint("hint.hermit");
                    }
                }
                if (Broken)
                {
                    h.damage = Math.Max(1, (int)StatFormulas.JsRound(h.damage * ai.brokenMult));
                    Fx.Number(x, y - this.h - 60 - z, "弱點！", 0xff9f43);
                }
            }
            if (Ai == "skeleton" && h.source != null)
            {
                var ai = def.ai;
                bool front = Math.Sign(h.source.x - x) == facing || h.source.x == x;
                if (!Blocking && front && Now >= blockReadyAt && state != FighterState.Windup && state != FighterState.Attack
                    && state != FighterState.Knock && !Airborne && Rng.Chance(ai.blockChance))
                {
                    BlockUntil = Now + ai.blockMs; blockReadyAt = Now + ai.blockMs + 1200;
                }
                if (Blocking && front)
                {
                    h.damage = Math.Max(1, (int)StatFormulas.JsRound(h.damage * ai.blockFrontMult));
                    h.knock = 0; h.stun = 0; h.launch = 0;
                    Fx.Number(x, y - this.h - 60 - z, "格擋", 0xdfe6ff, true);
                    Fx.Spark(x + facing * 22, y - this.h / 2 - z, 0xdfe6ff, 1.4f);
                    world.Sfx.Play("guard");
                }
            }
            if (def.behavior == EnemyBehavior.Crab && def.facingDef != null && h.source != null && Ai != "hermit")
            {
                // 沙蟹: the shell in front halves damage, the soft back takes extra (design doc 08 §2.5).
                bool front = Math.Sign(h.source.x - x) == facing || h.source.x == x;
                float k = front ? def.facingDef.front : def.facingDef.back;
                h.damage = Math.Max(1, (int)StatFormulas.JsRound(h.damage * k));
                if (front) { Fx.Number(x, y - this.h - 60 - z, "硬殼", 0xa0a0ff); world.Sfx.Play("crabShellHit"); world.RequestHint("hint.crab"); }
                else Fx.Number(x, y - this.h - 60 - z, "弱點！", 0xff9f43);
            }
            if (shieldHits > 0 && h.damage > 0)
            {
                // 護盾 elite: the first hits bounce off.
                shieldHits--;
                Fx.Number(x, y - this.h - 30 - z, GameDb.Str("elite.shield") + (shieldHits > 0 ? $" {shieldHits}" : ""), 0xffd36b);
                Fx.Spark(x, y - this.h / 2 - z, 0xffd36b, 1.2f);
                Flash(0xffd36b, 70);
                world.Sfx.Play("guard");
                return false;
            }
            hp -= h.damage;
            world.OnEnemyDamaged(this, h);
            hitCount = Now - lastHitAt < 1500 ? hitCount + 1 : 1;
            lastHitAt = Now;
            var fx = Fx;
            if (h.source == world.Player) world.RegisterHit();
            world.Sfx.Play(h.crit ? "crit" : h.launch > 0 ? "hitHeavy" : "hit");
            int color = h.crit ? Colors.Crit : h.mult > 1 ? 0xff9f43 : h.mult < 1 ? 0xa0a0ff : Colors.White;
            // Hits in quick succession fan out left and right instead of stacking on one spot (審查 12/24).
            float nx = hitCount <= 1 ? 0 : (hitCount % 2 == 0 ? 1 : -1) * 30f * Math.Min(2, hitCount / 2);
            fx.Number(x + nx, y - this.h - 30 - z - (hitCount > 1 ? 10 * ((hitCount - 1) % 3) : 0), h.crit ? $"{h.damage}!" : $"{h.damage}", color, h.crit || h.mult > 1);
            fx.Spark(x, y - this.h / 2 - z, Colors.White, h.launch > 0 ? 1.5f : 1f);
            Flash(Colors.White, 70);
            if (h.poison.HasValue)
            {
                poisonDps = Math.Max(poisonDps, h.poison.Value.dps);
                poisonUntil = Now + h.poison.Value.duration;
                poisonNext = Now + 500;
                fx.Number(x, y - this.h - 60, "中毒", Colors.Poison);
            }
            if (h.freeze > 0)
            {
                frozenUntil = Now + h.freeze;
                fx.Number(x, y - this.h - 60, "凍結", Colors.Ice);
            }
            struck.Clear();
            CheckPhases();
            if (hp <= 0)
            {
                hp = 0;
                dead = true;
                frozenUntil = 0;
                vz = 480;
                z = Math.Max(z, 1);
                vx = h.dir * 320;
                SetState(FighterState.Knock);
                world.OnEnemyKilled(this);
                return true;
            }
            if (def.BigBar)
            {
                // Bosses have super armor except against launchers; they flinch briefly.
                if (h.launch > 0 && hitCount % 4 == 0)
                {
                    vz = 300; z = Math.Max(z, 1); vx = h.dir * 120; SetState(FighterState.Knock);
                }
                else if (state != FighterState.Windup && state != FighterState.Slam)
                {
                    vx = h.dir * h.knock * 0.25f;
                    stunUntil = Math.Max(stunUntil, Now + Math.Min(h.stun, 220));
                    SetState(FighterState.Hurt);
                }
                return true;
            }
            if (h.launch > 0 || Airborne || state == FighterState.Knock)
            {
                vz = Math.Max(h.launch, 420);
                z = Math.Max(z, 1);
                vx = h.dir * Math.Max(200, h.knock * 0.7f);
                SetState(FighterState.Knock);
            }
            else if (Hiding || Blocking)
            {
                vx = 0; // holds its ground behind the shell or the shield
            }
            else
            {
                vx = h.dir * h.knock;
                stunUntil = Math.Max(Now + h.stun, Broken ? BrokenUntil : 0);
                SetState(FighterState.Hurt);
            }
            return true;
        }

        /// <summary>Pushed aside by a dash (shield dash, jet dash): no damage, a short stagger. Bosses hold their ground.</summary>
        public void Shove(int dir, float knock)
        {
            if (dead || def.boss || state == FighterState.Dying || state == FighterState.Knock) return;
            vx = dir * knock;
            stunUntil = Now + 240;
            SetState(FighterState.Hurt);
            Flash(Colors.White, 60);
            Fx.Dust(x, y, 3, 0.8f);
        }

        /// <summary>Corpse time: down 120 ms, flat 120 ms, fade 200 ms (the view draws the art poses over this).</summary>
        public const int DyingMs = 440;

        void Die()
        {
            SetState(FighterState.Dying);
            dyingSince = Now;
            Fx.Spark(x, y - h / 2, def.color, def.boss ? 3 : 1.6f);
            Fx.Dust(x, y, def.boss ? 14 : 6, def.boss ? 2 : 1);
            if (def.boss) { Fx.Flash(0.7f, 400); Fx.Shake(400, 0.012f); }
            bool holy = def.ai != null && def.ai.holyNoRevive && lastHitElement == Element.Holy; // 聖屬性擊殺不留骨堆
            if (def.behavior == EnemyBehavior.Reviver && def.revive != null && !revived && !holy)
            {
                // 木乃伊: leaves a bandage pile that revives once unless the player breaks it.
                Pile = true;
                pileHp = def.revive.pileHp;
                reviveAt = Now + def.revive.delay;
                vx = vy = 0; z = 0; vz = 0;
                Fx.Number(x, y - 50, Ai == "skeleton" ? "骨堆" : "繃帶堆", 0xe0d6b0);
                if (Ai == "skeleton") world.RequestHint("hint.skeleton");
                return;
            }
            world.Delay(DyingMs, () => world.RemoveEnemy(this));
        }

        void Revive()
        {
            Pile = false; revived = true; dead = false; dyingSince = -1;
            hp = Mathf.Max(1, Mathf.Round(maxHp * def.revive.fraction));
            frozenUntil = 0; poisonUntil = 0; struck.Clear();
            z = 0; vz = 0;
            attackReadyAt = Now + 600;
            SetState(FighterState.Idle);
            Fx.Ring(x, y, 90, 0xe0d6b0, y - 1);
            Fx.Dust(x, y, 8, 1.2f);
            Fx.Number(x, y - h - 40, "復活！", 0xe0d6b0, true);
            world.Sfx.Play("mummyRevive");
        }
    }
}
