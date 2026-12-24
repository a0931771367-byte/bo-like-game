using BoLike.Core;
using BoLike.Data;
using BoLike.Sim;
using UnityEngine;

namespace BoLike.Game
{
    /// <summary>
    /// Draws one fighter: root at the lane position, a "view" child that carries height, lean and squash,
    /// a ground shadow and (for enemies) a small HP bar. Port of the syncView() methods in Player.ts and Enemy.ts.
    /// </summary>
    public class FighterView : MonoBehaviour
    {
        [System.NonSerialized] public Fighter fighter;
        Transform view;
        SpriteRenderer body, shadow, hpBg, hpBar, aura;
        /// <summary>Art's hit poses for enemies (<id>_hurt/_knock/_down/_flat); null when the monster has none yet.</summary>
        Sprite sideSprite, hurtSprite, knockSprite, downSprite, flatSprite, pileSprite;
        /// <summary>ruinGuardian extras (art dept 11/1): _slam 砸地, _beam 雷射起手, _petrify 石化, _phase2 狂怒碎甲.</summary>
        Sprite slamSprite, beamSprite, petrifySprite, phase2Sprite;
        /// <summary>Gold silhouette copies behind an elite's body (design doc 08 §2.6: 金色輪廓).</summary>
        SpriteRenderer[] outlines;
        /// <summary>Placeholder art (SpriteBank.PlaceholderTint): borrowed poses, tinted so testers can tell the desert enemies apart.</summary>
        bool placeholder; int placeholderTint;
        MaterialPropertyBlock mpb;
        float bodyScale = 1f;
        /// <summary>Extra lift (px) applied this frame so a rotation turns around the body centre (roll).</summary>
        float pivotUp;
        AnimSet anim;
        string classId;
        /// <summary>Final-production frames (FinalArt); null while this class / monster still uses the beta art.</summary>
        FinalArt.ClassArt finalCls;
        FinalArt.EnemyArt finalEnemy;
        string castAnim = "skill";
        FighterState lastState, prevState;
        /// <summary>Height of the body on screen in game px (HP bar and effects sit on top of it).</summary>
        float bodyHeightPx;
        Color baseTint = Color.white;
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        public SpriteRenderer Body => body;
        public float BodyScale => bodyScale;
        public Transform View => view;

        public static FighterView Create(Fighter f, Transform parent)
        {
            var go = new GameObject(f is Player ? "Player" : "Enemy");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<FighterView>();
            v.Bind(f);
            return v;
        }

        void Bind(Fighter f)
        {
            fighter = f;
            mpb = new MaterialPropertyBlock();
            shadow = MakeSprite("Shadow", transform, SpriteBank.SoftCircle);
            shadow.color = new Color(0.04f, 0.02f, 0.08f, 0.6f);
            shadow.transform.localScale = new Vector3(f.w * 1.1f / 64f, Mathf.Max(16f, f.w * 0.34f) / 64f, 1);
            view = new GameObject("View").transform;
            view.SetParent(transform, false);

            if (f is Player p)
            {
                classId = p.cls.id;
                finalCls = FinalArt.Class(classId);
                anim = finalCls != null ? null : GameDb.Anim(classId);
                if (anim != null && !SpriteBank.Has(SpriteBank.AnimKey(classId, "idle", 0))) anim = null;
                aura = MakeSprite("Aura", view, SpriteBank.Ring);
                aura.transform.localPosition = new Vector3(0, 0.6f, 0);
                aura.transform.localScale = new Vector3(110f / 128f, 150f / 128f, 1);
                aura.color = new Color(0, 0, 0, 0);
                body = MakeSprite("Body", view, finalCls != null ? FinalArt.Char(classId, "idle", 0) : anim != null ? SpriteBank.Get(SpriteBank.AnimKey(classId, "idle", 0)) : SpriteBank.Get($"{classId}_side"));
                // Animation frames share one canvas with the feet on the bottom edge, so one scale fits every frame.
                float hPx = body.sprite != null ? body.sprite.rect.height : Player.PlayerH;
                bodyScale = (anim != null ? Player.PlayerH * 1.08f : Player.PlayerH) / hPx;
                // Final frames: every animation shares one drawing scale (the art keeps the head size constant), so the
                // scale comes from the idle pose's body height, not from each frame's canvas.
                if (finalCls != null)
                {
                    bodyScale = FinalArt.HeroH / finalCls.refH;
                    aura.transform.localPosition = new Vector3(0, 0.72f, 0);
                    shadow.color = new Color(0.06f, 0.03f, 0.1f, 0.66f); // art batch 1 v2: wider, darker shadow under the final hero
                }
            }
            else if (f is Enemy e)
            {
                finalEnemy = FinalArt.Enemy(e.def);
                sideSprite = finalEnemy != null ? EnemyRest(e) : SpriteBank.Get($"{e.def.SpriteId}_side");
                body = MakeSprite("Body", view, sideSprite);
                string poseId = finalEnemy != null ? null : e.def.SpriteId;
                if (finalEnemy == null && SpriteBank.PlaceholderTint(e.def.SpriteId, out placeholderTint)) { placeholder = true; poseId = null; }
                hurtSprite = poseId != null ? PoseOrNull(poseId, "hurt") : null;
                knockSprite = poseId != null ? PoseOrNull(poseId, "knock") : null;
                downSprite = poseId != null ? PoseOrNull(poseId, "down") : null;
                flatSprite = poseId != null ? PoseOrNull(poseId, "flat") : null;
                pileSprite = poseId != null ? PoseOrNull(poseId, "pile") : null; // 沙蟲 sand pile / 木乃伊 bandage pile (art dept keys)
                if (e.def.behavior == EnemyBehavior.BossGuardian && poseId != null)
                {
                    slamSprite = PoseOrNull(poseId, "slam");
                    beamSprite = PoseOrNull(poseId, "beam");
                    petrifySprite = PoseOrNull(poseId, "petrify");
                    phase2Sprite = PoseOrNull(poseId, "phase2");
                }
                if (e.def.tint.HasValue && !OwnFinalArt) baseTint = Colors.Rgb(e.def.tint.Value);
                else if (placeholder) baseTint = Colors.Rgb(placeholderTint);
                float hPx = body.sprite != null ? body.sprite.rect.height : e.def.spriteH;
                bodyScale = e.def.spriteH / hPx * e.sizeMult;
                bodyHeightPx = e.def.spriteH;
                if (finalEnemy != null)
                {
                    bodyHeightPx = e.def.spriteH * FinalArt.EnemyScale * FinalScale(e.def) * e.sizeMult;
                    // Batch 16 gives each monster's height against the hero's; the canvases leave room for swings and steam.
                    if (finalEnemy.own && finalEnemy.heroRatio > 0) bodyHeightPx = FinalArt.HeroH * finalEnemy.heroRatio * e.sizeMult;
                    bodyScale = bodyHeightPx / finalEnemy.refH;
                    shadow.color = new Color(0.06f, 0.03f, 0.1f, 0.62f);
                }
                if (e.elite)
                {
                    outlines = new SpriteRenderer[4];
                    var offs = new[] { new Vector2(3, 0), new Vector2(-3, 0), new Vector2(0, 3), new Vector2(0, -3) };
                    for (int i = 0; i < 4; i++)
                    {
                        var o = MakeSprite("Outline" + i, view, sideSprite);
                        o.material = SpriteBank.FlashMaterial;
                        o.transform.localPosition = new Vector3(offs[i].x * Space.Scale, offs[i].y * Space.Scale, 0);
                        var pb = new MaterialPropertyBlock();
                        pb.SetFloat(FlashId, 1f);
                        pb.SetColor(FlashColorId, Colors.Rgb(0xffd36b));
                        o.SetPropertyBlock(pb);
                        outlines[i] = o;
                    }
                }
                if (!e.def.BigBar) // bosses and mid-bosses use the big bar at the top of the screen
                {
                    hpBg = MakeSprite("HpBg", view, SpriteBank.Pixel);
                    // 8 px bar inside a dark 2 px frame so it reads on bright backgrounds.
                    hpBg.color = new Color(0.05f, 0.03f, 0.08f, 0.9f);
                    hpBg.transform.localPosition = new Vector3(0, (bodyHeightPx + 14) * Space.Scale, 0);
                    hpBg.transform.localScale = new Vector3((BarW(e) + 4f) / 4f, 12f / 4f, 1);
                    hpBar = MakeSprite("HpBar", view, SpriteBank.Pixel);
                    hpBar.color = Colors.Rgb(0xff4d4d);
                }
            }
            body.material = SpriteBank.FlashMaterial;
            body.color = baseTint;
            SetBodyScale(1, 1);
            Sync();
        }

        static Sprite PoseOrNull(string spriteId, string pose)
        {
            // Quiet lookup: monsters without the pose art yet fall back to the old rotate/squash, without a warning per pose.
            return Resources.Load<Sprite>($"Sprites/{spriteId}_{pose}");
        }

        static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            return sr;
        }

        void SetBodyScale(float sx, float sy)
        {
            // Sprites have a bottom-centre pivot (set by the importer), so scaling keeps the feet planted.
            body.transform.localScale = new Vector3(bodyScale * sx, bodyScale * sy, 1);
        }

        public void Sync()
        {
            var f = fighter;
            transform.position = Space.ToWorld(f.x, f.y);
            // The hero always draws in front of whoever shares the lane (審查部 12/2: a boss used to cover the player).
            // A monster lying on the ground stays visible on top of the ones still standing over it.
            bool lying = f is Enemy && (f.state == FighterState.Down || f.state == FighterState.Dying || f.state == FighterState.Knock);
            int order = Space.Order(f.y) + (f is Player ? 400 : lying ? 110 : 0);
            float shadowScale = Mathf.Max(0.45f, 1 - f.z / 400f);
            shadow.transform.localScale = new Vector3(f.w * 1.1f / 64f * shadowScale, Mathf.Max(16f, f.w * 0.34f) / 64f * shadowScale, 1);
            shadow.sortingOrder = order - 1;
            body.sortingOrder = order;
            if (aura != null) aura.sortingOrder = order - 1;
            if (hpBg != null) { hpBg.sortingOrder = order + 1; hpBar.sortingOrder = order + 2; }

            float lean = 0, sx = 1, sy = 1, bob = 0, alpha = 1;
            pivotUp = 0;
            if (f is Player p) SyncPlayer(p, ref lean, ref sx, ref sy, ref bob, ref alpha);
            else if (f is Enemy e) SyncEnemy(e, ref lean, ref sx, ref sy, ref alpha);

            // Sprites pivot at the feet, so `lean` tilts around the ground contact. A roll must turn about the body's
            // centre instead: the body is dropped by half its (squashed) height inside the view and the view raised by
            // the same amount, so the rotation revolves the sprite around its middle while the feet still land on y.
            view.localPosition = new Vector3(0, (f.z - bob + pivotUp) * Space.Scale, 0);
            body.transform.localPosition = new Vector3(0, -pivotUp * Space.Scale, 0);
            view.localScale = new Vector3(finalEnemy != null && finalEnemy.facesLeft ? -f.facing : f.facing, 1, 1);
            // Phaser angles are clockwise; Unity's z rotation is counter-clockwise.
            view.localRotation = Quaternion.Euler(0, 0, -lean * f.facing);
            SetBodyScale(sx, sy);

            var c = baseTint;
            c.a = alpha;
            body.color = c;
            if (outlines != null)
                foreach (var o in outlines)
                {
                    o.sprite = body.sprite;
                    o.transform.localScale = body.transform.localScale;
                    o.sortingOrder = order - 1;
                    o.color = new Color(1, 1, 1, alpha);
                }
            bool flashing = f.Now < f.flashUntil;
            body.GetPropertyBlock(mpb);
            mpb.SetFloat(FlashId, flashing ? (finalEnemy != null || finalCls != null ? 0.6f : 1f) : 0f);
            mpb.SetColor(FlashColorId, Colors.Rgb(f.flashColor));
            body.SetPropertyBlock(mpb);
        }

        // ---------- player ----------

        Sprite FrameFor(Player p)
        {
            var a = anim;
            string id = classId;
            float t = p.stateTime;
            string key;
            switch (p.state)
            {
                case FighterState.Walk: key = SpriteBank.AnimKey(id, "walk", (int)(t / 80) % a.walk); break;
                case FighterState.Attack:
                {
                    var h = p.Timing(p.cls.combo[p.combo]);
                    int i = t < h.startup ? 0 : t < h.startup + h.active ? 1 : t < h.startup + h.active + h.recovery * 0.45f ? 2 : 3;
                    key = SpriteBank.AnimKey(id, "attack", Mathf.Min(i, a.attack - 1));
                    break;
                }
                case FighterState.AirAttack: key = SpriteBank.AnimKey(id, "attack", Mathf.Min(t < p.cls.air.startup ? 0 : 1, a.attack - 1)); break;
                case FighterState.Jump: key = SpriteBank.AnimKey(id, "walk", Mathf.Min(1, a.walk - 1)); break;
                case FighterState.Dodge: key = SpriteBank.AnimKey(id, "walk", Mathf.Min(2, a.walk - 1)); break;
                case FighterState.Cast:
                case FighterState.CastEnd: key = SpriteBank.AnimKey(id, "attack", Mathf.Min(t < 200 ? 0 : 3, a.attack - 1)); break;
                default: key = SpriteBank.AnimKey(id, "idle", (int)(p.Now / 170) % a.idle); break;
            }
            return SpriteBank.Get(key);
        }

        void SyncPlayer(Player p, ref float lean, ref float sx, ref float sy, ref float bob, ref float alpha)
        {
            float t = p.stateTime;
            double now = p.Now;
            if (anim != null)
            {
                var s = FrameFor(p);
                if (s != null && body.sprite != s) body.sprite = s;
            }
            float k = anim != null ? 0.35f : 1f; // frames carry most of the motion; keep a little squash on top
            float breath = Mathf.Sin((float)(now / 420));
            if (finalCls != null) FinalPlayerFrame(p, ref lean, ref sx, ref sy, ref bob);
            else switch (p.state)
            {
                case FighterState.Idle: sy = 1 + breath * 0.028f * k; sx = 1 - breath * 0.014f * k; lean = Mathf.Sin((float)(now / 840)) * 1.5f * k; break;
                case FighterState.Walk:
                {
                    float ph = t / 75f;
                    bob = Mathf.Abs(Mathf.Sin(ph)) * 6 * k;
                    sy = 1 + Mathf.Sin(ph) * 0.04f * k;
                    sx = 1 - Mathf.Sin(ph) * 0.03f * k;
                    lean = (7 + Mathf.Sin(ph * 2) * 2.5f) * k;
                    break;
                }
                case FighterState.Guard: sx = 0.92f; sy = 1 + breath * 0.015f; lean = -6; break;
                case FighterState.Attack:
                {
                    var h = p.Timing(p.cls.combo[p.combo]);
                    if (t < h.startup) { sx = 1 - 0.1f * k * (1 - t / h.startup); lean = -8 * k; }
                    else if (t < h.startup + h.active) { sx = 1 + 0.15f * k; sy = 1 - 0.05f * k; lean = 10 * k; }
                    else { sx = 1 + 0.05f * k; lean = 6 * k; }
                    break;
                }
                case FighterState.AirAttack: lean = 18; sx = 1.1f; break;
                case FighterState.Jump: sy = 1.08f; sx = 0.95f; lean = 5; break;
                case FighterState.Cast: sy = 1.05f + Mathf.Sin(t / 50f) * 0.02f; lean = -4; break;
                case FighterState.CastEnd: sx = 1.1f; lean = 8; break;
                case FighterState.Dodge:
                {
                    float u = Mathf.Clamp01(t / p.dodgeMs);
                    switch (p.Dodge.kind)
                    {
                        case DodgeKind.Blink: sx = 1 - 0.25f * u; sy = 1 + 0.15f * u; break;                     // mage: gathers, then vanishes (alpha below)
                        case DodgeKind.Roll: Roll(u, ref lean, ref sx, ref sy, ref bob); break;                      // archer: forward roll (below)
                        case DodgeKind.JetDash: lean = 24; sx = 1.15f; sy = 0.92f; break;                         // merchant: jet slide
                        case DodgeKind.ShadowStep: lean = 32; sx = 1.15f; sy = 0.88f; break;                      // thief: low dash
                        case DodgeKind.GraceStep: lean = 8; bob = 10 + Mathf.Sin(u * Mathf.PI) * 8; sy = 1.04f; break; // acolyte: glides
                        default: lean = -8; sx = 1.12f; sy = 0.96f; break;                                        // swordsman: shield forward
                    }
                    break;
                }
                case FighterState.Hurt: lean = -14; sx = 0.92f; break;
                case FighterState.Knock: lean = -45; break;
                case FighterState.Down:
                case FighterState.Dead: lean = -90; break;
            }
            ActiveBuff glow = null;
            foreach (var b in p.buffs)
                if (b.eff.endure || (b.hits ?? 0) > 0 || b.eff.atkMult.HasValue || b.eff.allStats.HasValue || b.eff.aspdMult.HasValue) { glow = b; break; }
            aura.color = glow != null ? Colors.Rgb(glow.color, 0.6f + Mathf.Sin((float)(now / 90)) * 0.3f) : new Color(0, 0, 0, 0);
            if (now < p.glowUntil)
            {
                // Level-up: golden aura that swells and fades over the glow time.
                float g = Mathf.Clamp01((float)(p.glowUntil - now) / 1500f);
                aura.color = Colors.Rgb(Colors.Crit, 0.35f + 0.5f * g + Mathf.Sin((float)(now / 70)) * 0.15f);
                aura.transform.localScale = new Vector3(110f / 128f * (1.1f + 0.3f * (1 - g)), 150f / 128f * (1.1f + 0.3f * (1 - g)), 1);
            }
            else aura.transform.localScale = new Vector3(110f / 128f, 150f / 128f, 1);
            bool blink = now < p.invulnUntil && p.state != FighterState.Dodge;
            alpha = p.Hidden ? 0.3f : blink ? ((int)(now / 60) % 2 == 1 ? 0.35f : 1f)
                : p.state == FighterState.Dodge ? (p.Dodge.kind == DodgeKind.Blink ? Mathf.Clamp01(1 - t / p.dodgeMs)
                    : p.Dodge.kind == DodgeKind.ShadowStep ? 0.5f : p.Dodge.kind == DodgeKind.ShieldDash || p.Dodge.kind == DodgeKind.Roll ? 1f : 0.6f) : 1f;
        }

        /// <summary>
        /// Archer's roll (罐子 11/3 #7). Three beats over the dodge: a crouch (the body gathers, no turn yet), the tumble
        /// (one full turn about the body centre with ease-in/out so it carries momentum, tucked into a ball, lifting
        /// along a small arc) and the landing (a squash that springs back to standing). The old version spun the upright
        /// sprite 360° around its feet, which read as a cartwheel of the whole character.
        /// </summary>
        void Roll(float u, ref float lean, ref float sx, ref float sy, ref float bob)
        {
            const float crouchEnd = 0.14f, tumbleEnd = 0.82f;
            float h = body.sprite != null ? body.sprite.rect.height * bodyScale : Player.PlayerH;
            if (u < crouchEnd)
            {
                float c = u / crouchEnd;
                sx = 1 + 0.10f * c; sy = 1 - 0.20f * c;
                lean = 12f * c;
            }
            else if (u < tumbleEnd)
            {
                float r = (u - crouchEnd) / (tumbleEnd - crouchEnd);
                float e = 0.5f - 0.5f * Mathf.Cos(r * Mathf.PI); // ease-in-out: slow off the ground, fast over the top, slow into the landing
                lean = 12f + 348f * e;
                float tuck = Mathf.Sin(r * Mathf.PI);          // tightest mid-roll
                sx = 1.06f - 0.10f * tuck; sy = 0.80f - 0.14f * tuck;
                bob = Mathf.Sin(r * Mathf.PI) * 26f;
                pivotUp = h * sy * 0.5f;
            }
            else
            {
                float l = (u - tumbleEnd) / (1 - tumbleEnd);
                float spring = Mathf.Sin(l * Mathf.PI);
                sx = 1 + 0.14f * spring; sy = 1 - 0.16f * spring;
                lean = 360f + 6f * (1 - l);
            }
        }

        // ---------- enemy ----------

        void SyncEnemy(Enemy e, ref float lean, ref float sx, ref float sy, ref float alpha)
        {
            if (hpBar != null)
            {
                float frac = Mathf.Max(0, e.hp / e.maxHp);
                float bw = BarW(e);
                hpBar.transform.localScale = new Vector3(bw * frac / 4f, 8f / 4f, 1);
                hpBar.transform.localPosition = new Vector3((-bw / 2f + bw * frac / 2f) * Space.Scale, (bodyHeightPx + 14) * Space.Scale, 0);
            }
            float t = e.stateTime;
            double now = e.Now;
            var b = e.def.behavior;
            float wob = Mathf.Sin((float)((now + e.phase) / (b == EnemyBehavior.Hopper ? 260 : e.def.boss ? 520 : 380)));
            baseTint = e.Frozen ? Colors.Rgb(Colors.Ice) : e.Weakened ? Colors.Rgb(0xffb0b0) : e.Poisoned ? Colors.Rgb(0xc9a0ff)
                : e.PetrifiedBoss ? Colors.Rgb(0xc9b28a) : e.Enraged ? Colors.Rgb(0xff9090)
                : e.def.tint.HasValue ? Colors.Rgb(e.def.tint.Value) : placeholder ? Colors.Rgb(placeholderTint) : Color.white;
            if (finalEnemy != null)
            {
                // Art made for this very monster already has its colours; the data's tint was for the borrowed beta sprite.
                if (OwnFinalArt && !(e.Frozen || e.Weakened || e.Poisoned || e.PetrifiedBoss || e.Enraged)) baseTint = Color.white;
                FinalEnemyFrame(e, ref lean, ref sx, ref sy, ref alpha);
                return;
            }
            if (sideSprite != null) body.sprite = sideSprite;
            if (e.Enraged && phase2Sprite != null) body.sprite = phase2Sprite; // the hit poses below still override while they last
            if (e.PetrifiedBoss && petrifySprite != null) { body.sprite = petrifySprite; return; }
            if (e.state == FighterState.Stomp && slamSprite != null) { body.sprite = slamSprite; sy = t < 520 ? 1 + t / 520f * 0.06f : 0.96f; return; }
            if (e.state == FighterState.Beam && beamSprite != null) { body.sprite = beamSprite; lean = t < Enemy.BeamWarnMs ? -3 : 4; return; }
            if (e.Burrowed)
            {
                // Sand pile: the pile pose when the art has one, else the body squashed flat; it shakes while about to emerge.
                if (pileSprite != null) body.sprite = pileSprite; else { sy = 0.3f; sx = 1.25f; }
                if (e.EmergeAt > 0) { float sh = Mathf.Sin((float)(now / 25)); lean = sh * 6; sx *= 1 + sh * 0.05f; }
                return;
            }
            if (e.Pile)
            {
                if (pileSprite != null) body.sprite = pileSprite;
                else if (flatSprite != null) body.sprite = flatSprite;
                else sy = 0.35f;
                shadow.color = new Color(0.04f, 0.02f, 0.08f, 0.6f);
                return;
            }
            // Art-drawn hit poses (art dept 10/30): no rotation tricks when the pose exists.
            if (e.state == FighterState.Hurt && hurtSprite != null) { body.sprite = hurtSprite; sx = 0.96f; return; }
            if (e.state == FighterState.Knock && knockSprite != null)
            {
                body.sprite = knockSprite;
                lean = Mathf.Clamp(-e.vz / 40f, -15f, 15f); // leans back while rising, forward while falling
                return;
            }
            if (e.state == FighterState.Down && downSprite != null)
            {
                body.sprite = downSprite;
                sy = Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(t / 120f)); // landing rebound
                return;
            }
            if (e.state == FighterState.Dying && flatSprite != null)
            {
                // down 120 ms → flat 120 ms → fade 200 ms; the shadow fades with the body.
                float ms = (float)(now - e.dyingSince);
                body.sprite = ms < 120 && downSprite != null ? downSprite : flatSprite;
                float k = Mathf.Clamp01((ms - 240f) / 200f);
                alpha = 1 - k;
                shadow.color = new Color(0.04f, 0.02f, 0.08f, 0.6f * (1 - k));
                shadow.transform.localScale = new Vector3(shadow.transform.localScale.x * (1 - 0.5f * k), shadow.transform.localScale.y * (1 - 0.5f * k), 1);
                return;
            }
            switch (e.state)
            {
                case FighterState.Idle:
                    if (b == EnemyBehavior.Hopper || b == EnemyBehavior.BossSlime) { sy = 1 + wob * 0.07f; sx = 1 - wob * 0.05f; }
                    else if (b == EnemyBehavior.Lunger) { sy = 1 + wob * 0.03f; lean = wob * 2; }
                    else if (b == EnemyBehavior.Turret) { lean = wob * 4; sy = 1 + wob * 0.02f; }
                    else { sx = 1 + wob * 0.03f; sy = 1 - wob * 0.02f; lean = wob * 1.5f; }
                    break;
                case FighterState.Walk:
                    sy = 1 + Mathf.Sin(t / 90f) * 0.05f; sx = 1 - Mathf.Sin(t / 90f) * 0.04f;
                    lean = b == EnemyBehavior.Lunger ? 6 + Mathf.Sin(t / 90f) * 3 : Mathf.Sin(t / 90f) * 4;
                    break;
                case FighterState.Windup: sx = 1.15f; sy = 0.85f; lean = -8; break;
                case FighterState.Attack:
                case FighterState.Lunge: lean = 14; sx = 1.1f; break;
                case FighterState.Slam: sy = 1.25f; sx = 0.85f; break;
                case FighterState.Stomp: sy = t < 520 ? 1 + t / 520f * 0.18f : 0.85f; sx = t < 520 ? 1 - t / 520f * 0.08f : 1.15f; break;
                case FighterState.Beam: sx = 1.08f; lean = t < Enemy.BeamWarnMs ? -4 : 6; break;
                case FighterState.Hurt: lean = -10; sx = 0.92f; break;
                case FighterState.Knock: lean = -60; break;
                case FighterState.Down: lean = -90; sy = 0.6f; break;
                case FighterState.Frozen: lean = 0; break;
                case FighterState.Dying:
                {
                    // Squash into the ground and fade over 260 ms.
                    float k = Mathf.Clamp01((float)(now - e.dyingSince) / 260f);
                    sy = Mathf.Lerp(1f, 0.1f, k);
                    alpha = 1 - k;
                    shadow.color = new Color(0.04f, 0.02f, 0.08f, 0.6f * (1 - k));
                    break;
                }
            }
            if (b == EnemyBehavior.Flyer) sy *= 1 + Mathf.Sin((float)(now / 45)) * 0.02f;
            else if (e.Airborne && e.state != FighterState.Knock && e.state != FighterState.Slam) { sy = 1.1f; sx = 0.92f; }
        }
    
        // ---------- final-production frames ----------

        bool OwnFinalArt => finalEnemy != null && finalEnemy.own;

        /// <summary>
        /// Extra size for monsters whose final design is bigger than the beta sprite the data's spriteH was tuned for
        /// (the pudding is drawn nearly hero-sized in the art's combat previews). Hit boxes are unchanged.
        /// </summary>
        static float BarW(Enemy e) => Mathf.Max(64f, e.def.w);

        static float FinalScale(EnemyDef def)
        {
            switch (def.behavior)
            {
                case EnemyBehavior.Hopper: return 1.3f;
                case EnemyBehavior.BossSlime: return 1.25f;
                case EnemyBehavior.BossTreant:
                case EnemyBehavior.BossGuardian: return 1.15f;
                case EnemyBehavior.Lunger: return def.boss ? 1.25f : 1f; // 骷髏騎士: 2.2 heroes tall
                default: return 1f;
            }
        }

        Sprite Char(string anim, int i)
        {
            var a = finalCls.anims.TryGetValue(anim, out var info) ? info : null;
            if (a == null) return FinalArt.Char(classId, "idle", 0);
            return FinalArt.Char(classId, anim, Mathf.Clamp(i, 0, a.n - 1)) ?? FinalArt.Char(classId, "idle", 0);
        }

        int Count(string anim) => finalCls.anims.TryGetValue(anim, out var a) ? a.n : 1;
        float Ms(string anim) => finalCls.anims.TryGetValue(anim, out var a) && a.ms > 0 ? a.ms : 80f;

        /// <summary>Frame of a strike: the first half of the frames wind up over the startup, the middle frame holds
        /// while the attack can hit, the rest play over the recovery.</summary>
        /// <summary>The skill that plays the ultimate frames: the one marked castAnim "ult", else the last slot.</summary>
        public static BoLike.Data.SkillDef UltSkill(BoLike.Data.ClassDef cls)
        {
            foreach (var sk in cls.skills) if (sk.castAnim == "ult") return sk;
            return cls.skills.Count > 0 ? cls.skills[cls.skills.Count - 1] : null;
        }

        float turretAt = -10, turretX, turretY; int turretFace = 1; SpriteRenderer turret;
        void TurretProp()
        {
            float k = Time.time - turretAt;
            if (k > 0.8f) { if (turret != null) turret.enabled = false; return; }
            if (turret == null)
            {
                var go = new GameObject("TurretProp");
                go.transform.SetParent(transform.parent, false);
                turret = go.AddComponent<SpriteRenderer>();
            }
            var sp = FinalArt.Fx(k < 0.5f ? "turret_idle" : "turret_steam");
            if (sp == null) return;
            turret.enabled = true; turret.sprite = sp; turret.flipX = turretFace < 0;
            turret.sortingOrder = Space.Order(turretY) + 399;
            float size = 84f * Space.Scale / Mathf.Max(0.01f, sp.bounds.size.y);
            float pop = Mathf.Min(1f, k / 0.08f);
            turret.transform.localScale = new Vector3(size * pop, size * pop, 1);
            turret.transform.position = Space.ToWorld(turretX, turretY, 0) + new Vector3(0, (sp.bounds.extents.y - sp.bounds.center.y) * size * pop, 0);
            turret.color = new Color(1, 1, 1, k < 0.6f ? 1f : Mathf.Clamp01((0.8f - k) / 0.2f));
        }

        static int StrikeFrame(int n, float t, float startup, float active, float recovery)
        {
            int hit = Mathf.Max(1, n / 2);
            if (t < startup) return Mathf.Min(hit - 1, (int)(t / Mathf.Max(1f, startup) * hit));
            if (t < startup + active) return hit;
            float r = Mathf.Clamp01((t - startup - active) / Mathf.Max(1f, recovery));
            return Mathf.Min(n - 1, hit + 1 + (int)(r * (n - hit - 1)));
        }

        /// <summary>
        /// Picks the final frame for the player's state. The frames carry the pose, so the old lean / squash tricks are
        /// dropped except a faint breath on idle and the dodges that have no frames of their own.
        /// </summary>
        void FinalPlayerFrame(Player p, ref float lean, ref float sx, ref float sy, ref float bob)
        {
            float t = p.stateTime;
            double now = p.Now;
            Sprite s;
            switch (p.state)
            {
                case FighterState.Walk: s = Char("run", (int)(t * p.world.TravelBoost / Ms("run")) % Count("run")); break; // legs keep up with the faster walk to an open door (設計 10.1)
                case FighterState.Attack:
                {
                    var h = p.Timing(p.cls.combo[p.combo]);
                    // Three drawn strikes; 刺客's fourth, the launcher, spreads the paper wings of the ultimate frames.
                    string a = p.combo >= 3 && Count("ult") > 1 ? "ult" : "attack" + (Mathf.Min(p.combo, 2) + 1);
                    s = Char(a, StrikeFrame(Count(a), t, h.startup, h.active, h.recovery));
                    break;
                }
                case FighterState.AirAttack:
                    s = Char("attack3", StrikeFrame(Count("attack3"), t, p.cls.air.startup, p.cls.air.active, 220));
                    break;
                case FighterState.Jump:
                    // Rising: the airborne stride of the run; falling: the next one.
                    s = Char("run", Count("run") >= 8 ? (p.vz > 0 ? 2 : 3) : (p.vz > 0 ? 1 : 2));
                    break;
                case FighterState.Guard:
                    s = p.Dodge.kind == DodgeKind.ShieldDash ? Char("skill", 0) : Char("idle", 0);
                    if (p.Dodge.kind != DodgeKind.ShieldDash) sx = 0.95f;
                    break;
                case FighterState.Cast:
                {
                    if (p.casting != null)
                    {
                        castAnim = UltSkill(p.cls) == p.casting ? "ult" : "skill";
                    }
                    int n = Count(castAnim);
                    s = Char(castAnim, Mathf.Min(n / 2, (int)(t / Ms(castAnim))));
                    break;
                }
                case FighterState.CastEnd:
                {
                    int n = Count(castAnim);
                    s = Char(castAnim, Mathf.Min(n - 1, n / 2 + 1 + (int)(t / 55f)));
                    // 機關師 超頻: a turret unfolds in front as set dressing. It never fires: nothing here deals damage.
                    if (castAnim == "ult" && p.cls.id == "merchant" && Time.time - turretAt > 1.2f) { turretAt = Time.time; turretX = p.x + p.facing * 70; turretY = p.y; turretFace = p.facing; }
                    break;
                }
                case FighterState.Dodge:
                {
                    float u = Mathf.Clamp01(t / p.dodgeMs);
                    if (p.SkillDash && Count("skill") > 1) { s = Char("skill", Mathf.Min(Count("skill") - 1, (int)(u * Count("skill")))); break; }
                    switch (p.Dodge.kind)
                    {
                        case DodgeKind.ShieldDash: s = Char("skill", u < 0.2f ? 1 : u < 0.8f ? 2 : 3); break;       // shield-first charge
                        case DodgeKind.Roll: s = Char("skill", (int)(u * Count("skill"))); break;                    // 遊俠: the drawn roll
                        case DodgeKind.Blink: s = Char("idle", 0); sx = 1 - 0.25f * u; sy = 1 + 0.15f * u; break;
                        case DodgeKind.JetDash: s = Char("run", 2); lean = 14; break;
                        case DodgeKind.ShadowStep: s = Char("run", 2); lean = 18; break;
                        default: s = Char("run", 2); bob = 10 + Mathf.Sin(u * Mathf.PI) * 8; break;                 // 祭司 glides
                    }
                    break;
                }
                case FighterState.Hurt: s = Char("hurt", t < 90 ? 0 : 1); break;
                case FighterState.Knock: s = Char("hurt", p.vz > 0 ? 2 : 3); break;
                case FighterState.Down: s = Char("hurt", Count("hurt") - 2); break;
                case FighterState.Dead: s = Char("hurt", t < 220 ? Count("hurt") - 2 : Count("hurt") - 1); break;
                default:
                {
                    s = Char("idle", (int)(now / Ms("idle")) % Count("idle"));
                    sy = 1 + Mathf.Sin((float)(now / 420)) * 0.008f;
                    break;
                }
            }
            if (s != null && body.sprite != s) body.sprite = s;
            if (p.cls.id == "merchant") TurretProp();
        }

        Sprite EF(params string[] frames)
        {
            foreach (var f in frames)
                if (finalEnemy.Has(f)) { var s = FinalArt.EnemyFrame(finalEnemy, f); if (s != null) return s; }
            return null;
        }

        /// <summary>Looping frames "name_0…": returns the frame for <paramref name="timeMs"/>, or null when the art has no such loop.</summary>
        Sprite Loop(string name, double timeMs, float frameMs)
        {
            int n = 0;
            while (finalEnemy.Has($"{name}_{n}")) n++;
            if (n == 0) return null;
            return FinalArt.EnemyFrame(finalEnemy, $"{name}_{(int)(timeMs / frameMs) % n}");
        }

        /// <summary>The standing pose: first idle / walk / fly frame.</summary>
        Sprite EnemyRest(Enemy e) => EF("idle_0", "walk_0", "fly_0", "float_0", "run_0") ?? FinalArt.EnemyFrame(finalEnemy, finalEnemy.frames[0]);

        /// <summary>Two-frame red warning blink used by every boss wind-up (art: "_warn 格＝紅色預警").</summary>
        Sprite Warn(string plain, string warn, float t, float total)
        {
            // Steady for the first third, then blinking, faster in the last 0.4 s.
            if (t < total * 0.33f) return EF(plain, warn);
            float period = total - t < 400 ? 110f : 190f;
            return (int)(t / period) % 2 == 0 ? EF(warn, plain) : EF(plain, warn);
        }

        void FinalEnemyFrame(Enemy e, ref float lean, ref float sx, ref float sy, ref float alpha)
        {
            float t = e.stateTime;
            double now = e.Now;
            var b = e.def.behavior;
            if (e.state != lastState) { prevState = lastState; lastState = e.state; }
            Sprite s = null;
            bool flyer = b == EnemyBehavior.Flyer;
            float phase = e.phase;

            // 觸手 under water is not drawn at all (only its bubbles are, as effects).
            shadow.enabled = !e.Submerged;
            if (hpBg != null) hpBg.enabled = hpBar.enabled = !e.Submerged;
            if (e.Submerged) { s = EnemyRest(e); alpha = 0; }
            else if (e.Hiding) s = EF("hide");
            else if (e.Blocking) s = EF("block");
            else if (e.Staggered) s = EF("stagger", "hurt");
            else if (e.Broken) s = EF("hurt");
            else if (e.PetrifiedBoss) s = EF("retreat", "idle_0");
            else if (e.Howling && !e.dead && e.state != FighterState.Knock) s = EF("howl");
            else if (e.Burrowed)
            {
                s = EnemyRest(e); sy = 0.3f; sx = 1.25f;
                if (e.EmergeAt > 0) { float sh = Mathf.Sin((float)(now / 25)); lean = sh * 6; sx *= 1 + sh * 0.05f; }
            }
            else if (e.Pile) { s = EF("collapsed", "dead", "knock"); shadow.color = new Color(0.06f, 0.03f, 0.1f, 0.62f); }
            else switch (e.state)
            {
                case FighterState.Hurt:
                    s = EF("hurt") ?? (t < 70 ? EF("hitdeath_0") : EF("hitdeath_1"));
                    break;
                case FighterState.Knock:
                    s = EF("knock", "hitdeath_1", "hurt");
                    lean = Mathf.Clamp(-e.vz / 60f, -10f, 10f);
                    break;
                case FighterState.Down:
                    s = EF("dead", "hitdeath_2", "knock", "hurt");
                    break;
                case FighterState.Dying:
                {
                    float ms = (float)(now - e.dyingSince);
                    if (finalEnemy.Has("hitdeath_3"))
                    {
                        // 布丁: cracks → bursts into jelly drops and stardust → stardust smoke.
                        s = ms < 110 ? EF("hitdeath_3") : ms < 260 ? EF("hitdeath_4") : EF("hitdeath_5");
                        alpha = 1 - Mathf.Clamp01((ms - 330f) / 110f);
                        shadow.color = new Color(0.06f, 0.03f, 0.1f, 0.62f * (1 - Mathf.Clamp01(ms / 200f)));
                    }
                    else
                    {
                        s = ms < 90 ? EF("hurt", "knock") : ms < 200 ? EF("knock", "dead") : EF("dead", "knock", "hurt");
                        float k = Mathf.Clamp01((ms - 260f) / 180f);
                        alpha = 1 - k;
                        shadow.color = new Color(0.06f, 0.03f, 0.1f, 0.62f * (1 - k));
                    }
                    break;
                }
                case FighterState.Frozen: s = EF("hurt", "idle_0", "walk_0", "fly_0"); break;
                case FighterState.Windup:
                    switch (b)
                    {
                        case EnemyBehavior.BossSlime:
                            // 湯匙: charge (red warning blink) → raised high just before it comes down.
                            s = t > e.def.windup - 140 ? EF("spoon_windup") : Warn("spoon_charge", "spoon_charge_warn", t, e.def.windup - 140);
                            break;
                        case EnemyBehavior.BossTreant:
                        case EnemyBehavior.BossGuardian:
                            s = Warn("slam_windup", "slam_windup_warn", t, e.def.windup);
                            break;
                        default:
                            // 骷髏騎士 (lunger boss) has a blinking charge wind-up; 寄居蟹 leans back first, then shows the red frame.
                            if (finalEnemy.Has("charge_windup")) s = Warn("charge_windup", "charge_windup_warn", t, e.def.windup);
                            else if (finalEnemy.Has("attack_windup") && t < e.def.windup * 0.45f) s = EF("attack_windup");
                            else s = EF("attack_ready", "attack_windup") ?? EnemyRest(e);
                            break;
                    }
                    break;
                case FighterState.Attack:
                case FighterState.Lunge:
                    s = (e.state == FighterState.Lunge ? EF("charge", "attack") : EF("attack", "spoon_slam", "slam", "charge")) ?? EnemyRest(e);
                    break;
                case FighterState.Slam: // 巨像 jump: airborne from the first frame
                    s = EF("jump_air") ?? EnemyRest(e);
                    break;
                case FighterState.Stomp:
                    s = b == EnemyBehavior.BossTreant
                        ? (t < 520 ? Warn("root_cast", "root_cast_warn", t, 520) : EF("root_burst"))
                        : (t < e.StompWindup ? Warn("slam_windup", "slam_windup_warn", t, e.StompWindup) : EF("slam"));
                    s ??= EnemyRest(e);
                    break;
                case FighterState.Beam:
                    s = (finalEnemy.Has("ink_charge")
                        ? (t < Enemy.BeamWarnMs ? Warn("ink_charge", "ink_charge_warn", t, Enemy.BeamWarnMs) : EF("ink_spray"))
                        : (t < Enemy.BeamWarnMs ? Warn("beam_charge", "beam_charge_warn", t, Enemy.BeamWarnMs) : EF("beam"))) ?? EnemyRest(e);
                    break;
                case FighterState.Recover:
                    // Hold the strike for a moment, then settle back.
                    if (t < 260)
                        s = prevState == FighterState.Slam ? EF("jump_land")
                            : prevState == FighterState.Stomp ? (b == EnemyBehavior.BossTreant ? EF("root_burst") : EF("slam"))
                            : prevState == FighterState.Beam ? EF("beam", "ink_spray")
                            : prevState == FighterState.Lunge ? EF("charge", "attack")
                            : EF("attack", "spoon_slam", "slam");
                    break;
                case FighterState.Walk:
                    s = Loop("walk", now + phase, finalEnemy.walkMs > 0 ? finalEnemy.walkMs : 125f) ?? Loop("run", now + phase, finalEnemy.walkMs > 0 ? finalEnemy.walkMs : 83f) ?? Loop("fly", now + phase, 83f) ?? Loop("float", now + phase, 140f) ?? Loop("idle", now + phase, 95f);
                    break;
            }
            // Idle, and anything the art has no frame for.
            if (s == null && flyer) s = Loop("fly", now + phase, 83f);
            s ??= Loop("idle", now + phase, finalEnemy.idleMs > 0 ? finalEnemy.idleMs : e.def.boss ? 500f : 140f) ?? Loop("float", now + phase, 140f) ?? EnemyRest(e);
            if (body.sprite != s) body.sprite = s;
        }
    }
}
