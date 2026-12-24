using System;
using BoLike.Core;
using BoLike.Sim;
using UnityEngine;

namespace BoLike.Game
{
    /// <summary>A short-lived effect driven by one curve from 0 to 1 over its lifetime, then destroyed.</summary>
    public class FxItem : MonoBehaviour
    {
        public float duration = 0.3f, delay;
        public Action<FxItem, float> tick;
        float t;
        public SpriteRenderer sr;
        public TextMesh text;
        public Vector3 start;

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01((t - delay) / duration);
            if (t >= delay) tick?.Invoke(this, k);
            if (k >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Port of ui/Fx.ts: world-space sparks, slashes, rings, dust, numbers and screen banners.</summary>
    public class FxSystem : IFx
    {
        readonly Transform root;
        readonly GameCamera cam;
        readonly UI.Hud hud;
        readonly World world;
        readonly System.Random rand = new();

        public FxSystem(Transform root, GameCamera cam, UI.Hud hud, World world)
        {
            this.root = root; this.cam = cam; this.hud = hud; this.world = world;
        }

        static float EaseOutCubic(float k) => 1 - Mathf.Pow(1 - k, 3);
        static float EaseOutBack(float k) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(k - 1, 3) + c1 * Mathf.Pow(k - 1, 2); }
        float R(float a, float b) => a + (float)rand.NextDouble() * (b - a);

        /// <summary>
        /// World position of an effect. The sim gives one y with the height already taken off ("y - h / 2"), which is
        /// right while the strip is drawn 1:1. On the final backgrounds the strip is drawn shallower, so the depth is
        /// needed on its own: the acting fighter's (World.FxLane), else the nearest fighter the point could belong to.
        /// </summary>
        Vector3 At(float px, float py, float lane = float.NaN)
        {
            if (Space.LaneK >= 0.999f) return Space.ToWorld(px, py);
            if (float.IsNaN(lane)) lane = world.FxLane;
            if (float.IsNaN(lane))
            {
                float best = 220f;
                lane = Mathf.Clamp(py, Units.GroundTopPx, Units.GroundBottomPx);
                void Try(Fighter f)
                {
                    if (f == null || py > f.y + 12 || py < f.y - f.z - 260) return;
                    float d = Mathf.Abs(f.x - px);
                    if (d < best) { best = d; lane = f.y; }
                }
                Try(world.Player);
                foreach (var e in world.Enemies) Try(e);
            }
            return Space.ToWorld(px, lane, lane - py);
        }

        FxItem Make(string name, Sprite sprite, float px, float py, int color, float alpha, int order, float duration, float delay = 0, float lane = float.NaN)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = At(px, py, lane);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Colors.Rgb(color, alpha);
            sr.sortingOrder = order;
            var item = go.AddComponent<FxItem>();
            item.sr = sr;
            item.duration = duration;
            item.delay = delay;
            item.start = go.transform.position;
            return item;
        }

        /// <summary>Damage numbers from the art department's digit sheets (batch 3): pop, hold, rise and fade in 0.55 s.</summary>
        bool SheetNumber(float x, float y, string text, bool big, int color)
        {
            string name = big ? "crit" : text.StartsWith("+") ? "heal" : "normal";
            var sheet = FinalArt.Numbers(name);
            if (sheet == null || string.IsNullOrEmpty(sheet.chars) || FinalArt.Ui("dmg_" + name) == null) return false;
            foreach (char ch in text) if (sheet.chars.IndexOf(ch) < 0) return false;
            var go = new GameObject("Number");
            go.transform.SetParent(root, false);
            go.transform.position = At(x + R(-14, 14), y + R(-8, 4));
            float cw = sheet.cell_w * sheet.scale, chh = sheet.cell_h * sheet.scale;
            float hPx = big ? 58f : 42f;               // height of a digit on screen, game px
            float adv = hPx * sheet.cell_w / sheet.cell_h * 0.74f; // digits overlap a little, like the art's mock-ups
            // Damage the hero takes is red, poison purple; the sheets' own colours cover hits, crits and heals.
            Color tint = color == Colors.Hp ? new Color(1f, 0.42f, 0.42f) : color == Colors.Poison ? new Color(0.82f, 0.6f, 1f)
                : color == Colors.Guard ? new Color(0.7f, 0.88f, 1f) : Color.white;
            var edges = new System.Collections.Generic.List<SpriteRenderer>();
            var srs = new SpriteRenderer[text.Length];
            for (int i = 0; i < text.Length; i++)
            {
                var cell = FinalArt.Cell("ui/dmg_" + name, new Rect(sheet.chars.IndexOf(text[i]) * cw, 0, cw, chh));
                if (cell == null) { UnityEngine.Object.Destroy(go); return false; }
                var d = new GameObject("D").AddComponent<SpriteRenderer>();
                d.transform.SetParent(go.transform, false);
                d.sprite = cell;
                d.sortingOrder = Space.OrderFxText + i;
                float k = hPx * Space.Scale / cell.bounds.size.y;
                d.transform.localScale = new Vector3(k, k, 1);
                d.transform.localPosition = new Vector3((i - (text.Length - 1) / 2f) * adv * Space.Scale, 0, 0);
                srs[i] = d;
                // Dark silhouettes behind each digit: a thick outline that stays readable on white rock or snow.
                for (int e = 0; e < 4; e++)
                {
                    var o = new GameObject("E").AddComponent<SpriteRenderer>();
                    o.transform.SetParent(d.transform, false);
                    o.sprite = cell;
                    o.sortingOrder = Space.OrderFxText - 1;
                    o.color = new Color(0.07f, 0.04f, 0.1f, 1f);
                    float off = 3.2f * Space.Scale / k;
                    o.transform.localPosition = new Vector3(e == 0 ? off : e == 1 ? -off : 0, e == 2 ? off : e == 3 ? -off : 0, 0);
                    edges.Add(o);
                }
            }
            var item = go.AddComponent<FxItem>();
            item.duration = 0.7f;
            item.start = go.transform.position;
            float popScale = big ? 1.55f : 1.25f;
            item.tick = (it, k) =>
            {
                float pop = k < 0.16f ? Mathf.Lerp(0.6f, popScale, k / 0.16f) : Mathf.Lerp(popScale, 1f, Mathf.Clamp01((k - 0.16f) / 0.14f));
                it.transform.localScale = Vector3.one * pop;
                float rise = Mathf.Clamp01((k - 0.35f) / 0.65f);
                it.transform.position = it.start + new Vector3(0, EaseOutCubic(rise) * 0.55f, 0);
                var c = new Color(tint.r, tint.g, tint.b, 1 - rise * rise);
                foreach (var d in srs) d.color = c;
                foreach (var o in edges) o.color = new Color(0.07f, 0.04f, 0.1f, c.a);
            };
            return true;
        }

        public void Number(float x, float y, string text, int color, bool big = false) => Number(x, y, text, color, big, 0.9f, big ? 40f : 30f);

        /// <summary>A pickup label ("海珍珠 1/3"): larger than a damage number and on screen longer, same dark outline.</summary>
        public void Label(float x, float y, string text, int color) => Number(x, y, text, color, true, 1.7f, 50f, false);

        void Number(float x, float y, string text, int color, bool big, float seconds, float sizePx, bool sheet = true)
        {
            if (sheet && SheetNumber(x, y, text, big, color)) return;
            var go = new GameObject("Number");
            go.transform.SetParent(root, false);
            go.transform.position = At(x + R(-10, 10), y);
            var tm = go.AddComponent<TextMesh>();
            tm.font = UI.UiKit.Font;
            tm.fontSize = 64;
            tm.characterSize = sizePx / 64f * 0.1f;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.text = text;
            tm.color = Colors.Rgb(color);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sortingOrder = Space.OrderFxText;
            mr.sharedMaterial = UI.UiKit.Font.material;
            // Outline: four dark copies around the text, so pale colours (gold, guard blue) still read on bright art.
            var edges = new TextMesh[4];
            var shadows = new GameObject[4];
            for (int e = 0; e < 4; e++)
            {
                // Cloned unparented, then attached: cloning into the original would copy the earlier shadows along, and
                // those extra copies never faded (a black smudge stayed where the text had been).
                var shadow = UnityEngine.Object.Instantiate(go);
                shadows[e] = shadow;
                edges[e] = shadow.GetComponent<TextMesh>();
                edges[e].color = Colors.Rgb(0x1a1020);
                shadow.GetComponent<MeshRenderer>().sortingOrder = Space.OrderFxText - 1;
            }
            for (int e = 0; e < 4; e++)
            {
                var shadow = shadows[e];
                shadow.transform.SetParent(go.transform, false);
                shadow.transform.localScale = Vector3.one;
                float off = 0.028f * Mathf.Max(1f, sizePx / 40f);
                shadow.transform.localPosition = new Vector3(e == 0 ? off : e == 1 ? -off : 0, e == 2 ? off : e == 3 ? -off : 0, 0);
            }
            var item = go.AddComponent<FxItem>();
            item.text = tm;
            item.duration = seconds;
            item.start = go.transform.position;
            float popScale = big ? 1.4f : 1.15f;
            item.tick = (it, k) =>
            {
                float pop = Mathf.Lerp(popScale, 1f, Mathf.Clamp01(k / 0.13f));
                it.transform.localScale = Vector3.one * pop;
                float hold = seconds > 1f ? 0.6f : 0.28f;
                float rise = Mathf.Clamp01((k - hold) / (1f - hold));
                it.transform.position = it.start + new Vector3(0, EaseOutCubic(rise) * 0.7f, 0);
                var c = tm.color; c.a = 1 - rise; tm.color = c;
                foreach (var sc in edges) { var cc = sc.color; cc.a = 1 - rise; sc.color = cc; }
            };
        }

        public void Spark(float x, float y, int color = 0xffffff, float size = 1f)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = R(0, Mathf.PI * 2);
                var it = Make("Spark", SpriteBank.Pixel, x, y, color, 1, Space.OrderFx, 0.22f);
                it.transform.localScale = new Vector3(10 * size / 4f, 3 * size / 4f, 1);
                it.transform.rotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
                var end = it.start + new Vector3(Mathf.Cos(a) * 0.55f * size, -Mathf.Sin(a) * 0.55f * size, 0);
                it.tick = (o, k) =>
                {
                    float e = EaseOutCubic(k);
                    o.transform.position = Vector3.Lerp(o.start, end, e);
                    o.transform.localScale = new Vector3(10 * size / 4f * Mathf.Lerp(1, 0.2f, e), 3 * size / 4f, 1);
                    var c = o.sr.color; c.a = 1 - e; o.sr.color = c;
                };
            }
            // Painted three-frame hit spark (fx/hit_spark_0…) instead of the solid white disc, which hid whoever was hit.
            var hs = Frames("hit_spark");
            if (hs != null)
            {
                var sp = Make("HitSpark", hs[0], x, y, 0xffffff, 1f, Space.OrderFx, 0.18f);
                sp.transform.rotation = Quaternion.Euler(0, 0, R(-25, 25));
                float k0 = 84f * size * Space.Scale / Mathf.Max(0.01f, hs[0].bounds.size.y);
                sp.tick = (o, k) =>
                {
                    o.sr.sprite = hs[Mathf.Min(hs.Length - 1, (int)(k * hs.Length))];
                    o.transform.localScale = Vector3.one * k0;
                    var c = o.sr.color; c.a = k < 0.7f ? 1f : (1 - k) / 0.3f; o.sr.color = c;
                };
                sp.tick(sp, 0);
                return;
            }
            var flash = Make("Flash", SpriteBank.Circle, x, y, 0xffffff, 0.9f, Space.OrderFx, 0.14f);
            float r0 = 16 * size / 32f;
            flash.tick = (o, k) => { o.transform.localScale = Vector3.one * r0 * Mathf.Lerp(1, 1.8f, k); var c = o.sr.color; c.a = 0.9f * (1 - k); o.sr.color = c; };
        }

        /// <summary>The swordsman's painted slash arcs (batch 1: slashA/B/C, four frames each, additive), one per combo step.</summary>
        bool FinalSlash(float x, float y, int facing, float radius, float depthY)
        {
            var p = world.Player;
            if (p == null || p.cls.id != "swordsman" || world.FxLane != p.y || FinalArt.Class(p.cls.id) == null) return false;
            string set = "slash" + "ABC"[Mathf.Clamp(p.state == FighterState.Attack ? p.combo : 2, 0, 2)];
            var frames = new Sprite[4];
            for (int i = 0; i < 4; i++) { frames[i] = FinalArt.Fx($"{set}_{i}"); if (frames[i] == null) return false; }
            var it = Make("Slash", frames[0], x, y, 0xffffff, 1f, Space.Order(depthY) + 2, 0.2f, 0, depthY);
            it.sr.sharedMaterial = FinalArt.Additive;
            // Drawn at the hero's scale; a wider hit box gets a wider arc.
            float px = 3f * FinalArt.HeroH / 382f * Mathf.Clamp(radius / 110f, 0.85f, 1.5f);
            float k = px * Space.Scale * frames[0].pixelsPerUnit / 3f;
            it.transform.localScale = new Vector3(k * facing, k, 1);
            it.tick = (o, t) =>
            {
                o.sr.sprite = frames[Mathf.Min(3, (int)(t * 4))];
                var c = o.sr.color; c.a = t < 0.6f ? 1f : 1 - (t - 0.6f) / 0.4f; o.sr.color = c;
            };
            return true;
        }

        public void Slash(float x, float y, int facing, int color, float radius, float depthY)
        {
            if (FinalSlash(x, y, facing, radius, depthY)) return;
            var it = Make("Slash", SpriteBank.Arc, x, y, color, 0.9f, Space.Order(depthY) + 1, 0.16f, 0, depthY);
            it.transform.localScale = new Vector3(radius / 64f * facing, radius / 64f, 1);
            it.tick = (o, k) => { var c = o.sr.color; c.a = 0.9f * (1 - k); o.sr.color = c; };
        }

        public void Ring(float x, float y, float radius, int color, float depthY)
        {
            var it = Make("Ring", SpriteBank.Ring, x, y, color, 0.8f, Space.Order(depthY), 0.36f, 0, depthY);
            it.tick = (o, k) =>
            {
                float e = EaseOutCubic(k);
                float wpx = Mathf.Lerp(20, radius * 2, e), hpx = Mathf.Lerp(9, radius * 0.9f, e);
                o.transform.localScale = new Vector3(wpx / 128f, hpx / 128f, 1);
                var c = o.sr.color; c.a = 0.8f * (1 - k); o.sr.color = c;
            };
        }

        readonly System.Collections.Generic.Dictionary<string, Sprite[]> frameSets = new();
        /// <summary>The frames fx/&lt;prefix&gt;_0, _1 … of the final art, or null when there are none.</summary>
        Sprite[] Frames(string prefix)
        {
            if (frameSets.TryGetValue(prefix, out var f)) return f;
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; i < 8; i++) { var s = FinalArt.Fx($"{prefix}_{i}"); if (s == null) break; list.Add(s); }
            return frameSets[prefix] = list.Count > 0 ? list.ToArray() : null;
        }

        /// <summary>Plays frames once, standing on the ground at (x, y): the bottom edge of each frame is the ground line.</summary>
        FxItem GroundFrames(Sprite[] fr, float x, float y, float widthPx, float seconds, int order, bool additive = false)
        {
            var it = Make("Burst", fr[0], x, y, 0xffffff, 1f, order, seconds, 0, y);
            if (additive) it.sr.sharedMaterial = FinalArt.Additive;
            float wRef = 0; foreach (var s in fr) wRef = Mathf.Max(wRef, s.bounds.size.x);
            float k0 = widthPx * Space.Scale / Mathf.Max(0.01f, wRef);
            it.tick = (o, k) =>
            {
                var s = fr[Mathf.Min(fr.Length - 1, (int)(k * fr.Length))];
                o.sr.sprite = s;
                o.transform.localScale = Vector3.one * k0;
                o.transform.position = o.start + new Vector3(-s.bounds.center.x * k0, -s.bounds.min.y * k0, 0);
                var c = o.sr.color; c.a = k < 0.75f ? 1f : (1 - k) / 0.25f; o.sr.color = c;
            };
            it.tick(it, 0);
            return it;
        }

        public bool Burst(float x, float y, string name, float widthPx)
        {
            var fr = Frames(name);
            if (fr == null) return false;
            GroundFrames(fr, x, y, widthPx, name.StartsWith("aoe_") ? 0.34f : 0.3f, Space.OrderGround + 6); // on the floor, behind every fighter
            return true;
        }

        public const float StrikeFallMs = 130f;
        public float StrikeDelayMs(string what) => !string.IsNullOrEmpty(what) && FinalArt.Fx($"strike_{what}_fall") != null ? StrikeFallMs : 0f;

        /// <summary>Painted strike: the "fall" image (drawn pointing down-right) comes down a slanted path in three
        /// staggered copies, then the "hit" frames play where it lands. Either half may be missing.</summary>
        bool PaintedStrike(float x, float y, string what)
        {
            if (string.IsNullOrEmpty(what)) return false;
            var fall = FinalArt.Fx($"strike_{what}_fall");
            var hit = Frames($"strike_{what}_hit") ?? (what == "ice_spikes" ? Frames("ice_spikes") : null);
            if (fall == null && hit == null) return false;
            const float FallS = StrikeFallMs / 1000f;
            if (fall != null)
            {
                float k0 = 150f * Space.Scale / Mathf.Max(0.01f, fall.bounds.size.x);
                int arrows = rand.Next(2, 4);
                for (int i = 0; i < arrows; i++)
                {
                    float ox = (i - (arrows - 1) / 2f) * 34f + R(-8, 8);
                    var a = Make("StrikeFall", fall, x + ox, y, 0xffffff, 1f, Space.Order(y) + 3, FallS, 0, y);
                    a.transform.localScale = Vector3.one * k0;
                    float slant = R(10f, 15f);                                     // degrees off vertical
                    a.transform.rotation = Quaternion.Euler(0, 0, -(90f - slant)); // art points right; the tip leads, down and a little right
                    float drop = 360f + i * 70f;                                   // later arrows start higher, all land together
                    // The sprite's centre is tracked, so the tip (half a length ahead) touches the ground at k = 1.
                    var tipBack = Quaternion.Euler(0, 0, -(90f - slant)) * new Vector3(-fall.bounds.extents.x * k0, 0, 0);
                    var land = a.start + tipBack; var from = land + new Vector3(-Mathf.Tan(slant * Mathf.Deg2Rad) * drop, drop, 0) * Space.Scale;
                    a.transform.position = from; a.sr.enabled = false;
                    a.tick = (o, k) => { o.sr.enabled = true; o.transform.position = Vector3.Lerp(from, land, k); var c = o.sr.color; c.a = Mathf.Min(1f, k * 4f); o.sr.color = c; };
                }
            }
            if (hit != null)
            {
                bool bolt = what == "lightning"; // one tall painting: 0.06 s flash, then two 0.12 s frames
                var h = GroundFrames(hit, x, y, what == "ice_spikes" ? 130f : bolt ? 140f : 130f, 0.3f, Space.Order(y) + 2);
                if (bolt && hit.Length == 3)
                {
                    var plain = h.tick;
                    h.tick = (o, k) => { plain(o, k); o.sr.sprite = hit[k < 0.2f ? 0 : k < 0.6f ? 1 : 2]; o.sr.color = new Color(1, 1, 1, k < 0.85f ? 1f : (1 - k) / 0.15f); };
                }
                if (fall != null) { h.delay = FallS; h.sr.enabled = false; var inner = h.tick; h.tick = (o, k) => { o.sr.enabled = true; inner(o, k); }; }
            }
            return true;
        }

        public void Pillar(float x, float y, int color, string what = null)
        {
            if (PaintedStrike(x, y, what)) return;
            var r = Make("Pillar", SpriteBank.Pixel, x, y, color, 0.9f, Space.Order(y) + 2, 0.26f);
            r.transform.localScale = new Vector3(26 / 4f, 520 / 4f, 1);
            r.transform.position = At(x, y) + new Vector3(0, 260 * Space.Scale, 0);
            r.tick = (o, k) => { o.transform.localScale = new Vector3(26 / 4f * Mathf.Lerp(1, 0.3f, k), 520 / 4f, 1); var c = o.sr.color; c.a = 0.9f * (1 - k); o.sr.color = c; };
            var g = Make("PillarGlow", SpriteBank.SoftCircle, x, y, color, 0.6f, Space.Order(y) + 1, 0.26f);
            g.transform.localScale = new Vector3(140 / 64f, 46 / 64f, 1);
            g.tick = (o, k) => { var c = o.sr.color; c.a = 0.6f * (1 - k); o.sr.color = c; };
        }

        public void Dust(float x, float y, int n = 5, float size = 1f)
        {
            // Painted three-frame puffs (fx/dust_puff_0…): fewer and smaller than the old solid circles.
            var puff = Frames("dust_puff");
            if (puff != null)
            {
                int m = n >= 10 ? 2 : 1;
                for (int i = 0; i < m; i++)
                {
                    float px = x + (m == 1 ? 0 : R(-18, 18) * size), wPx = (38 + R(0, 12)) * Mathf.Min(size, 2.2f);
                    var it = GroundFrames(puff, px, y, wPx, 0.3f + R(0, 0.1f), Space.Order(y) + 1);
                    it.sr.flipX = i % 2 == 1;
                    it.delay = i * 0.03f;
                }
                return;
            }
            for (int i = 0; i < n; i++)
            {
                float px = x + R(-12, 12), py = y - R(0, 6);
                float rad = (6 + R(0, 6)) * size;
                var it = Make("Dust", size > 1.1f ? SpriteBank.SoftCircle : SpriteBank.Circle, px, py, 0xf2ead8, size > 1.1f ? 0.55f : 0.7f, Space.Order(y) + 1, 0.32f + R(0, 0.12f));
                float dir = (i % 2 == 1 ? 1 : -1) * (0.5f + R(0, 1));
                var end = it.start + new Vector3(dir * 0.34f * size, (10 + R(0, 18)) * size * Space.Scale, 0);
                it.tick = (o, k) =>
                {
                    float e = EaseOutCubic(k);
                    o.transform.position = Vector3.Lerp(o.start, end, e);
                    o.transform.localScale = Vector3.one * (rad / 32f) * Mathf.Lerp(1, size > 1.1f ? 3.2f : 1.8f, e);
                    var c = o.sr.color; c.a = (size > 1.1f ? 0.55f : 0.7f) * (1 - e); o.sr.color = c;
                };
            }
        }

        /// <summary>A fading copy of the fighter's sprite (dash afterimage).</summary>
        public void Ghost(Fighter f)
        {
            if (!views.TryGetValue(f, out var v) || v.Body.sprite == null) return;
            int tint = f is Player p ? p.cls.accent : 0xffffff;
            var it = Make("Ghost", v.Body.sprite, f.x, f.y - f.z, tint, 0.45f, Space.Order(f.y) - 1, 0.26f);
            // Copy the body's world transform so the copy matches a rolling / squashed / re-pivoted sprite exactly.
            var bt = v.Body.transform;
            it.transform.position = new Vector3(bt.position.x, bt.position.y, it.transform.position.z);
            it.transform.rotation = bt.rotation;
            it.transform.localScale = bt.lossyScale;
            it.sr.material = SpriteBank.FlashMaterial;
            var mpb = new MaterialPropertyBlock();
            mpb.SetFloat("_Flash", 1f);
            mpb.SetColor("_FlashColor", Colors.Rgb(tint));
            it.sr.SetPropertyBlock(mpb);
            it.tick = (o, k) => { var c = o.sr.color; c.a = 0.45f * (1 - k); o.sr.color = c; };
        }

        [System.NonSerialized] public System.Collections.Generic.Dictionary<Fighter, FighterView> views = new();

        public void Flash(float alpha = 0.8f, float ms = 260f) => hud.ScreenFlash(alpha, ms / 1000f);

        public void Aura(float x, float y, int color)
        {
            // Soft motes and small crosses drifting up (審查 12/24: the old ones were hard-edged pixel bars).
            for (int i = 0; i < 10; i++)
            {
                bool cross = i % 3 == 0;
                var it = Make("Aura", cross ? SpriteBank.Plus : SpriteBank.SoftCircle, x + R(-30, 30), y - R(0, 30), color, 0.95f, Space.OrderFx, 0.6f, i * 0.03f);
                float s0 = cross ? (13 + R(0, 5)) / 32f : (18 + R(0, 10)) / 64f;
                float sway = R(-0.12f, 0.12f);
                it.transform.localScale = Vector3.one * s0;
                it.tick = (o, k) =>
                {
                    o.transform.position = o.start + new Vector3(sway * Mathf.Sin(k * 5f), 0.9f * EaseOutCubic(k), 0);
                    o.transform.localScale = Vector3.one * s0 * Mathf.Lerp(1f, 0.55f, k);
                    var c = o.sr.color; c.a = 0.95f * Mathf.Min(1f, (1 - k) * 2.2f); o.sr.color = c;
                };
            }
        }

        public void Banner(string text, int color = 0xffffff, int size = 64) => hud.Banner(text, color, size);

        public void Lob(float x0, float y0, float z0, float x1, float y1, float ms, string sprite)
        {
            var go = new GameObject("Lob");
            go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FinalArt.Fx(sprite) ?? SpriteBank.Circle;
            sr.sortingOrder = Space.OrderFx;
            float size = 46f * Space.Scale / Mathf.Max(0.01f, sr.sprite.bounds.size.y);
            go.transform.localScale = new Vector3(size, size, 1);
            var item = go.AddComponent<FxItem>();
            item.duration = Mathf.Max(0.05f, ms / 1000f);
            item.tick = (it, k) =>
            {
                float z = z0 * (1 - k) + 4 * 110f * k * (1 - k); // from the thrower's height, over an arc, to the ground
                it.transform.position = Space.ToWorld(Mathf.Lerp(x0, x1, k), Mathf.Lerp(y0, y1, k), z + 14);
                it.transform.rotation = Quaternion.Euler(0, 0, -k * 400f);
            };
            item.tick(item, 0);
        }

        public void Shake(float ms, float intensity) => cam.Shake(ms / 1000f, intensity);
    }
}
