using System.Collections.Generic;
using BoLike.Core;
using BoLike.Data;
using BoLike.Sim;
using BoLike.Systems;
using UnityEngine;

namespace BoLike.Game
{
    /// <summary>設計文件 09 §9: breakable barrels with their drops, and the three chapter gems of a run.</summary>
    public partial class GameController
    {
        const int GemFromBarrel = 1, GemFromChest = 2, GemFromEnemy = 4;

        class Pickup
        {
            public LootKind kind;
            public float x;
            public Transform tr;
            public float age, flyT = -1;
            public bool auto, taken;
            public Vector3 rest, flyFrom;
            public SpriteRenderer icon; public Sprite baseSprite, shineSprite;
        }

        Transform lootRoot;
        readonly Dictionary<Breakable, GameObject> barrelViews = new();
        readonly List<Pickup> pickups = new();
        /// <summary>The gem hidden in this room's barrels could not be placed (no barrel stands there): it drops on room clear instead.</summary>
        bool gemOwedOnClear;
        /// <summary>Shown on the result screen.</summary>
        string gemResultLine;

        string GemKey => PropsFor()?.gem;
        bool GemsOn => !string.IsNullOrEmpty(GemKey);
        string GemName => GameDb.Str("gem." + GemKey);
        public static int GemCount(int mask) => (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);

        void BuildBarrels(RoomDef room)
        {
            if (lootRoot != null) Destroy(lootRoot.gameObject);
            lootRoot = new GameObject("Loot").transform;
            lootRoot.SetParent(worldRoot, false);
            world.Breakables.Clear();
            barrelViews.Clear();
            pickups.Clear();
            gemOwedOnClear = false;
            if (run.InBossRoom) return;
            var (gemRoom, _) = RoomLoot.GemBarrel(run.seed);
            var sprite = FinalArt.Item(PropsFor()?.barrel ?? "");
            if (sprite != null)
            {
                var poison = new List<float>();
                foreach (var z in world.Zones) if (z.o.hurtsPlayer) poison.Add(z.o.x);
                var xs = RoomLoot.Place(run.seed, run.roomIndex, room.width, room.features, poison);
                for (int i = 0; i < xs.Count; i++)
                {
                    var b = new Breakable { x = xs[i], y = World.LanePx, index = i };
                    world.Breakables.Add(b);
                    const float heightPx = 94; // about two thirds of a hero's height
                    var go = new GameObject("Barrel");
                    go.transform.SetParent(lootRoot, false);
                    go.transform.position = Space.ToWorld(b.x, World.LanePx - 6) + new Vector3(0, heightPx / 2 * Space.Scale, 0);
                    float k = heightPx * Space.Scale / sprite.bounds.size.y;
                    go.transform.localScale = new Vector3(k, k, 1);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingOrder = Space.Order(World.LanePx) - 200; // behind everyone on the lane, in front of the chest and the lamp
                    barrelViews[b] = go;
                }
            }
            if (GemsOn && run.roomIndex == gemRoom && world.Breakables.Count == 0 && (run.gemMask & GemFromBarrel) == 0) gemOwedOnClear = true;
        }

        void OnBarrelBroken(Breakable b)
        {
            if (barrelViews.TryGetValue(b, out var go)) { Shatter(go); Destroy(go); barrelViews.Remove(b); }
            fx.Dust(b.x, b.y, 8, 1.3f);
            fx.Spark(b.x, b.y - 46, 0xffe2b0, 1.2f);
            world.Sfx.Play("hitHeavy");
            var (gemRoom, gemBarrel) = RoomLoot.GemBarrel(run.seed);
            bool gem = GemsOn && run.roomIndex == gemRoom && (run.gemMask & GemFromBarrel) == 0 &&
                       b.index == System.Math.Min(gemBarrel, world.Breakables.Count - 1);
            if (gem)
            {
                // The hidden gem replaces this barrel's ordinary drop; a blue flash tells the player something special fell out.
                fx.Ring(b.x, b.y, 120, 0x6fd0ff, b.y - 1);
                fx.Spark(b.x, b.y - 60, 0x6fd0ff, 2.2f);
                hud.ScreenFlash(0.18f, 0.25f);
                SpawnPickup(LootKind.Gem, b.x, false, GemFromBarrel);
                return;
            }
            var kind = RoomLoot.Drop(run.seed, run.roomIndex, b.index);
            if (kind == LootKind.Potion)
            {
                if (run.barrelPotions >= RoomLoot.MaxBarrelPotions) kind = LootKind.Heal;
                else run.barrelPotions++;
            }
            SpawnPickup(kind, b.x, false);
        }

        /// <summary>Cuts the barrel's picture into six pieces that fly apart, spin, fall and fade (no extra art needed).</summary>
        void Shatter(GameObject barrel)
        {
            var sr = barrel.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;
            var sp = sr.sprite;
            Rect r;
            try { r = sp.textureRect; } catch (System.Exception) { return; } // tightly packed atlas: skip the pieces
            const int cols = 2, rows = 3;
            float cw = r.width / cols, ch = r.height / rows, ppu = sp.pixelsPerUnit;
            Vector3 scale = barrel.transform.localScale;
            Vector3 corner = barrel.transform.position - new Vector3(sp.pivot.x / ppu * scale.x, sp.pivot.y / ppu * scale.y, 0)
                             + new Vector3(sp.textureRectOffset.x / ppu * scale.x, sp.textureRectOffset.y / ppu * scale.y, 0);
            for (int cx = 0; cx < cols; cx++)
                for (int cy = 0; cy < rows; cy++)
                {
                    var piece = Sprite.Create(sp.texture, new Rect(r.x + cx * cw, r.y + cy * ch, cw, ch), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
                    var pg = new GameObject("Shard");
                    pg.transform.SetParent(lootRoot, false);
                    pg.transform.position = corner + new Vector3((cx + 0.5f) * cw / ppu * scale.x, (cy + 0.5f) * ch / ppu * scale.y, 0);
                    pg.transform.localScale = scale * 1.5f;
                    var psr = pg.AddComponent<SpriteRenderer>();
                    psr.sprite = piece; psr.sortingOrder = Space.Order(World.LanePx) + 40; // in front of monsters standing at the barrel
                    // Dark rim: the same piece a little larger and tinted near-black, drawn just behind.
                    var rim = new GameObject("Rim");
                    rim.transform.SetParent(pg.transform, false);
                    rim.transform.localScale = Vector3.one * 1.16f;
                    var rsr = rim.AddComponent<SpriteRenderer>();
                    rsr.sprite = piece; rsr.color = new Color(0.08f, 0.05f, 0.1f, 1f); rsr.sortingOrder = psr.sortingOrder - 1;
                    var sh = pg.AddComponent<Shard>();
                    sh.sr = psr; sh.rim = rsr;
                    sh.vel = new Vector2((cx == 0 ? -1 : 1) * Random.Range(0.8f, 2.2f), Random.Range(1.6f, 3.6f) + cy * 0.6f);
                    sh.spin = Random.Range(-420f, 420f);
                    sh.floorY = corner.y + 0.04f;
                }
        }

        /// <summary>One flying piece of a broken barrel.</summary>
        class Shard : MonoBehaviour
        {
            public SpriteRenderer sr, rim;
            public Vector2 vel;
            public float spin, floorY;
            float age;
            const float Life = 0.9f;
            void Update()
            {
                float dt = Time.deltaTime;
                age += dt;
                vel.y -= 11f * dt;
                var p = transform.position + (Vector3)(vel * dt);
                if (p.y < floorY && vel.y < 0) { p.y = floorY; vel.y *= -0.3f; vel.x *= 0.6f; spin *= 0.5f; }
                transform.position = p;
                transform.Rotate(0, 0, spin * dt);
                var c = sr.color; c.a = Mathf.Clamp01(1.4f - age / Life * 1.4f); sr.color = c;
                if (rim != null) { var rc = rim.color; rc.a = c.a; rim.color = rc; }
                if (age >= Life) { if (sr.sprite != null) Destroy(sr.sprite); Destroy(gameObject); }
            }
        }

        /// <summary>Drops a gem that flies to the player by itself (chest, room clear, mid-boss, elite, boss); no-op when that source already paid.</summary>
        void DropGem(int source, float x)
        {
            if (!GemsOn || (run.gemMask & source) != 0) return;
            SpawnPickup(LootKind.Gem, x, true, source);
        }

        int pendingGemSources;
        void SpawnPickup(LootKind kind, float x, bool auto, int gemSource = 0)
        {
            if (kind == LootKind.Gem)
            {
                if ((pendingGemSources & gemSource) != 0) return;
                pendingGemSources |= gemSource;
            }
            if (lootRoot == null) { lootRoot = new GameObject("Loot").transform; lootRoot.SetParent(worldRoot, false); }
            var go = new GameObject("Pickup " + kind);
            go.transform.SetParent(lootRoot, false);
            int order = Space.Order(World.LanePx) + 60;
            SpriteRenderer Part(Sprite s, float sizePx, Color c, int o)
            {
                var pg = new GameObject("Part");
                pg.transform.SetParent(go.transform, false);
                float k = sizePx * Space.Scale / s.bounds.size.y;
                pg.transform.localScale = new Vector3(k, k, 1);
                var sr = pg.AddComponent<SpriteRenderer>();
                sr.sprite = s; sr.color = c; sr.sortingOrder = o;
                return sr;
            }
            void Orb(int color)
            {
                Part(SpriteBank.SoftCircle, 88, Colors.Rgb(color, 0.55f), order);
                Part(SpriteBank.Circle, 42, Colors.Rgb(color, 1f), order + 1);
                Part(SpriteBank.Circle, 16, Colors.Rgb(0xffffff, 0.9f), order + 2).transform.localPosition = new Vector3(-0.04f, 0.05f, 0);
            }
            // Painted icon (batch 12) over a soft glow; its "_shine" frame flashes every second or so. Orb when the art is missing.
            SpriteRenderer shineSr = null; Sprite baseSprite = null, shineSprite = null;
            void Icon(string name, int color)
            {
                baseSprite = FinalArt.Item(name);
                if (baseSprite == null) { Orb(color); return; }
                Part(SpriteBank.SoftCircle, 92, Colors.Rgb(color, 0.5f), order);
                shineSr = Part(baseSprite, 54, Color.white, order + 1);
                shineSprite = FinalArt.Item(name + "_shine");
            }
            switch (kind)
            {
                case LootKind.Heal: Icon("pickup_hp", 0xff7a8a); break;
                case LootKind.Sp: Icon("pickup_sp", 0x4aa8ff); break;
                case LootKind.Stardust: Icon("pickup_stardust", 0xffe08a); break;
                case LootKind.Potion:
                    var pot = FinalArt.Item("item_potion_hp");
                    if (pot != null) { Part(SpriteBank.SoftCircle, 70, Colors.Rgb(0xff6b6b, 0.4f), order); Part(pot, 64, Color.white, order + 1); }
                    else Orb(0xff5d5d);
                    break;
                case LootKind.Gem:
                    var gem = FinalArt.Item(GemKey);
                    Part(SpriteBank.SoftCircle, 96, Colors.Rgb(0x6fd0ff, 0.55f), order);
                    if (gem != null) Part(gem, 64, Color.white, order + 1); else Part(SpriteBank.Circle, 30, Colors.Rgb(0x6fd0ff, 1f), order + 1);
                    break;
            }
            var pk = new Pickup { kind = kind, x = x, tr = go.transform, auto = auto || roomCleared };
            pk.icon = shineSr; pk.baseSprite = baseSprite; pk.shineSprite = shineSprite;
            pk.rest = Space.ToWorld(x, World.LanePx) + new Vector3(0, 34 * Space.Scale, 0);
            go.transform.position = pk.rest;
            if (kind == LootKind.Gem) gemSourceOf[pk] = gemSource;
            pickups.Add(pk);
        }

        readonly Dictionary<Pickup, int> gemSourceOf = new();

        void Take(Pickup pk)
        {
            if (pk.taken) return;
            pk.taken = true;
            pk.flyT = 0;
            pk.flyFrom = pk.tr != null ? pk.tr.position : pk.rest;
            var p = world.Player;
            switch (pk.kind)
            {
                case LootKind.Heal:
                {
                    int v = Mathf.Max(1, (int)StatFormulas.JsRound(p.maxHp * RoomLoot.HealFraction));
                    p.hp = Mathf.Min(p.maxHp, p.hp + v);
                    fx.Number(p.x, p.y - 130, $"+{v}", Colors.Heal, true);
                    world.Sfx.Play("potion");
                    break;
                }
                case LootKind.Sp:
                {
                    int v = Mathf.Max(1, (int)StatFormulas.JsRound(p.maxSp * RoomLoot.SpFraction));
                    p.sp = Mathf.Min(p.maxSp, p.sp + v);
                    fx.Label(p.x, p.y - 140, $"SP +{v}", 0xbfe6ff);
                    world.Sfx.Play("potion");
                    break;
                }
                case LootKind.Stardust:
                    run.stardustEarned += RoomLoot.StardustDrop;
                    save.stardust += RoomLoot.StardustDrop;
                    SaveSystem.Save();
                    fx.Label(p.x, p.y - 140, $"✦ +{RoomLoot.StardustDrop}", 0xffe08a);
                    world.Sfx.Play("card_ruinTreasure");
                    break;
                case LootKind.Potion:
                    run.inv.red++;
                    fx.Label(p.x, p.y - 140, GameDb.Str("loot.potion"), 0xffffff);
                    world.Sfx.Play("potion");
                    break;
                case LootKind.Gem:
                    run.gemMask |= gemSourceOf.TryGetValue(pk, out int src) ? src : 0;
                    int n = GemCount(run.gemMask);
                    fx.Label(p.x, p.y - 160, $"{GemName} {n}/{RoomLoot.MaxGems}", 0xffe08a);
                    fx.Aura(p.x, p.y, 0x6fd0ff);
                    world.Sfx.Play("cardAppear");
                    hud.SetGems(FinalArt.Item(GemKey), n);
                    break;
            }
        }

        void UpdateLoot(float dt)
        {
            if (pickups.Count == 0) return;
            var p = world.Player;
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var pk = pickups[i];
                pk.age += dt;
                if (pk.icon != null && pk.shineSprite != null) pk.icon.sprite = pk.age % 1.1f > 0.92f ? pk.shineSprite : pk.baseSprite;
                if (!pk.taken)
                {
                    // A short hop out of the barrel, then it bobs on the lane until somebody walks over it.
                    float hop = pk.age < 0.35f ? Mathf.Sin(pk.age / 0.35f * Mathf.PI) * 0.45f : Mathf.Sin(pk.age * 4f) * 0.04f;
                    pk.tr.position = pk.rest + new Vector3(0, hop, 0);
                    bool gone = p.dead || finished && pk.kind != LootKind.Gem;
                    bool reach = pk.age > 0.25f && Mathf.Abs(p.x - pk.x) < 52f;
                    bool pull = (pk.auto || roomCleared) && pk.age > 0.4f;
                    // A gem already on its way (boss or elite kill) still counts when the run ends in the same moment.
                    if (!gone && (reach || pull) || pk.kind == LootKind.Gem && pk.auto && pk.age > 0.4f && !p.dead) Take(pk);
                    continue;
                }
                pk.flyT += dt / 0.3f;
                var to = Space.ToWorld(p.x, p.y) + new Vector3(0, 70 * Space.Scale, 0);
                float e = Mathf.Clamp01(pk.flyT); e *= e;
                pk.tr.position = Vector3.Lerp(pk.flyFrom, to, e);
                pk.tr.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, e);
                if (pk.flyT >= 1f)
                {
                    Destroy(pk.tr.gameObject);
                    gemSourceOf.Remove(pk);
                    pickups.RemoveAt(i);
                }
            }
        }

        /// <summary>Gems that are still on their way when the run is settled count as picked up (they were dropped for the player, not left behind).</summary>
        void TakePendingGems()
        {
            if (world.Player.dead) return;
            foreach (var pk in pickups) if (!pk.taken && pk.kind == LootKind.Gem && pk.auto) Take(pk);
        }

        bool RunHasChest()
        {
            for (int i = 0; i < run.CombatRooms; i++)
            {
                string id = run.AffixAt(i);
                if (id != null && GameDb.Affix(id).effect.kind == "treasure") return true;
            }
            return false;
        }

        /// <summary>Gem sources tied to clearing a room: the chest, or the 4th combat room in a run without one; and the barrel gem of a room that had no barrel.</summary>
        void RoomClearGems()
        {
            if (!GemsOn || run.InBossRoom) return;
            var p = world.Player;
            if (AffixIs("treasure")) DropGem(GemFromChest, world.StageWidth - 360);
            else if (run.roomIndex == 3 && !RunHasChest()) DropGem(GemFromChest, p.x + 140);
            if (gemOwedOnClear) DropGem(GemFromBarrel, p.x - 140);
        }

        /// <summary>第 4 章: 巨鉗寄居蟹 always drops one. Other chapters: the run's first elite. Either way the chapter boss pays it if nothing did.</summary>
        void EnemyKillGems(Enemy e)
        {
            if (!GemsOn) return;
            bool hit = run.Chapter.id == "harborDock" ? e.def.id == "hermitKing" : e.elite;
            if (hit || e.def.boss && run.InBossRoom) DropGem(GemFromEnemy, e.x);
        }

        /// <summary>Run end (win, death or abandon): +5 stardust per gem; all three add one shard of a random owned card from the chapter boss's pool, or +15 stardust when there is none to raise.</summary>
        void SettleGems()
        {
            if (!GemsOn) return;
            TakePendingGems();
            int n = GemCount(run.gemMask);
            runLog.gems = n;
            save.chapterGemsBest ??= new Dictionary<string, int>();
            save.chapterGemsBest.TryGetValue(run.Chapter.id, out int best);
            if (n > best) save.chapterGemsBest[run.Chapter.id] = n;
            if (n == 0) return;
            int dust = n * RoomLoot.GemStardust;
            gemResultLine = $"{GemName} {n}/{RoomLoot.MaxGems}  ✦ +{dust}";
            if (n >= RoomLoot.MaxGems)
            {
                var pool = Cards.PoolOf(run.BossEnemyId ?? "").FindAll(c => { var o = save.Card(c.id); return o != null && o.stars < Cards.Rules.maxStars; });
                if (pool.Count > 0)
                {
                    var card = pool[run.rng.Range(0, pool.Count)];
                    bool star = Cards.AddShards(save, card, 1);
                    gemResultLine += "\n" + GameDb.Str(star ? "gem.fullStar" : "gem.fullShard").Replace("{card}", card.name);
                }
                else
                {
                    dust += RoomLoot.GemFullStardust;
                    gemResultLine = $"{GemName} {n}/{RoomLoot.MaxGems}  ✦ +{dust}\n" + GameDb.Str("gem.fullDust").Replace("{n}", RoomLoot.GemFullStardust.ToString());
                }
            }
            run.stardustEarned += dust;
            save.stardust += dust;
        }
    }
}
