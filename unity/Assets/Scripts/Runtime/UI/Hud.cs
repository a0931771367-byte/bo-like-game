using System.Collections.Generic;
using BoLike.Core;
using BoLike.Sim;
using BoLike.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace BoLike.UI
{
    /// <summary>Port of ui/Hud.ts: bars, skill cooldowns, potions, boss bar, toast, GO arrow, combo and banners.</summary>
    public class Hud : MonoBehaviour
    {
        World world;
        Canvas canvas;
        RectTransform layer;
        Image hpBar, spBar, expBar, bossBar, bossFrame, flashImg, fogImg, toastPlate;
        Text hpText, spText, lvText, goldText, potText, buffText, toastText, goText, comboText, bossName, stardustText;
        readonly List<(Image bg, Image cover, Image label, Text key, Image locked, Image level, Button plus)> skillCd = new();
        float toastUntil, comboUntil, comboPop, flashUntil, flashDur, flashAlpha;
        Enemy boss;
        /// <summary>True when the bars are the art department's final frames (Resources/Final/ui).</summary>
        bool finalHud;
        Text lvNum;
        RectTransform comboRoot; CanvasGroup comboGroup; Image comboWord; bool comboFinal;
        readonly List<Image> comboDigits = new();
        static Sprite F(string name) => Game.FinalArt.Ui(name);

        static void SetBar(Image img, float frac, float w, float h)
        {
            if (img.type == Image.Type.Filled) img.fillAmount = frac;
            else img.rectTransform.sizeDelta = new Vector2(w * frac, h);
        }

        static Image Fill(Transform parent, Sprite s, float x, float y, float w, float h, Vector2? anchor = null)
        {
            var img = UiKit.Sprite(parent, s, x, y, w, h, anchor);
            img.preserveAspect = false;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return img;
        }

        /// <summary>Final HUD (art batch 3): portrait with level badge, framed HP / SP bars, stardust capsule.</summary>
        void BuildFinalBars()
        {
            finalHud = true;
            float px = 16, py = 10;
            if (F("portrait_bg") != null) UiKit.Sprite(layer, F("portrait_bg"), px, py, 88, 88);
            var face = F("portrait_" + P.cls.id);
            // Art's stack at 264 px: portrait_bg, the 224 px face at (20, 20), portrait_frame. Drawn at one third.
            if (face != null) UiKit.Sprite(layer, face, px + 20f / 3f, py + 20f / 3f, 224f / 3f, 224f / 3f);
            else
            {
                // No painted portrait for this class yet: show the head of its standing frame through a round window.
                var body = Game.FinalArt.Char(P.cls.id, "idle", 0);
                var window = F("portrait_bg");
                if (body != null && window != null)
                {
                    var mask = UiKit.Sprite(layer, window, px + 8, py + 8, 72, 72);
                    mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                    // The body fills the bottom refH pixels of the frame's canvas; scale it so the head fills the window.
                    float refH = Game.FinalArt.Class(P.cls.id)?.refH ?? body.rect.height;
                    float h = 165f * body.rect.height / refH, w = h * body.rect.width / body.rect.height;
                    var img = UiKit.Sprite(mask.transform, body, 36 - w / 2, 4 - (h - 165f), w, h);
                    img.preserveAspect = false;
                }
            }
            if (F("portrait_frame") != null) UiKit.Sprite(layer, F("portrait_frame"), px, py, 88, 88);
            if (F("level_badge") != null)
            {
                // On the frame's lower-right rim, outside the round window: it must not cover a chin (審查 12/2).
                var badge = UiKit.Sprite(layer, F("level_badge"), px + 66, py + 69, 38, 30);
                lvNum = UiKit.Text(badge.transform, 0, -1, "1", 14, 0xffffff, UiKit.Center, UiKit.Center, TextAnchor.MiddleCenter, true, 1);
            }
            float bx = 112, by = 22;
            lvText = UiKit.Text(layer, bx + 6, 0, "", 15, 0xffffff, bold: true);
            // hp_frame is 720×112 at 2x with a 672×52 track; drawn at 300 wide.
            const float s = 300f / 720f;
            UiKit.Sprite(layer, F("hp_frame"), bx, by, 720 * s, 112 * s);
            hpBar = Fill(layer, F("hp_fill"), bx + 24 * s, by + 30 * s, 672 * s, 52 * s);
            hpText = UiKit.Text(layer, bx + 720 * s - 16, by + 30 * s + 2, "", 13, 0xffffff, pivot: UiKit.TopRight, align: TextAnchor.UpperRight, bold: true, outline: 1);
            const float s2 = 216f / 720f;
            float sy = by + 112 * s - 6;
            UiKit.Sprite(layer, F("hp_frame"), bx, sy, 720 * s2, 112 * s2);
            spBar = Fill(layer, F("sp_fill") ?? F("hp_fill"), bx + 24 * s2, sy + 30 * s2, 672 * s2, 52 * s2);
            spText = UiKit.Text(layer, bx + 720 * s2 - 12, sy + 30 * s2, "", 11, 0xffffff, pivot: UiKit.TopRight, align: TextAnchor.UpperRight, bold: true, outline: 1);
            float ey = sy + 112 * s2 - 1;
            UiKit.Rect(layer, bx + 8, ey, 200, 4, 0x2b2140, 0.8f);
            expBar = UiKit.Rect(layer, bx + 8, ey, 0, 4, Colors.Gold);
            goldText = UiKit.Text(layer, bx + 200, 2, "", 15, Colors.Gold);
            if (F("counter_capsule") != null)
            {
                var cap = UiKit.Sprite(layer, F("counter_capsule"), bx + 720 * s2 + 10, sy + 1, 104, 33);
                stardustText = UiKit.Text(cap.transform, 4, -1, "", 15, 0xfff4de, UiKit.Center, UiKit.Center, TextAnchor.MiddleCenter, true, 1);
            }
            else stardustText = UiKit.Text(layer, bx + 240, 2, "", 15, 0xcfe8ff);
            buffText = UiKit.Text(layer, 20, ey + 12, "", 14, Colors.Buff);
        }

        static readonly (int min, string name)[] comboTiers = { (100, "t5_purple"), (60, "t4_red"), (30, "t3_orange"), (10, "t2_yellow"), (1, "t1_white") };

        /// <summary>Combo counter from the art's digit sheets: five colour tiers that grow with the chain (batch 3).</summary>
        bool FinalCombo(int n)
        {
            string tier = "t1_white";
            foreach (var (min, name) in comboTiers) if (n >= min) { tier = name; break; }
            var info = Game.FinalArt.Numbers("combo_" + tier);
            var sheet = F("combo_digits_" + tier);
            if (info == null || sheet == null) return false;
            if (comboRoot == null)
            {
                var go = new GameObject("Combo", typeof(RectTransform));
                comboRoot = (RectTransform)go.transform;
                comboRoot.SetParent(layer, false);
                comboRoot.anchorMin = comboRoot.anchorMax = UiKit.TopRight;
                comboRoot.pivot = UiKit.Center;
                comboRoot.anchoredPosition = new Vector2(-150, -250);
                comboRoot.sizeDelta = new Vector2(10, 10);
                comboGroup = go.AddComponent<CanvasGroup>();
                comboGroup.blocksRaycasts = false;
            }
            float cw = sheet.texture.width / 10f, ch = sheet.texture.height;
            float dh = info.digit_h * 0.66f, dw = dh * cw / ch, adv = dw * 0.8f;
            string s = n.ToString();
            for (int i = 0; i < Mathf.Max(s.Length, comboDigits.Count); i++)
            {
                if (i >= comboDigits.Count) { var img = UiKit.Sprite(comboRoot, null, 0, 0, 10, 10, UiKit.Center, UiKit.Center); comboDigits.Add(img); }
                var d = comboDigits[i];
                d.gameObject.SetActive(i < s.Length);
                if (i >= s.Length) continue;
                d.sprite = Game.FinalArt.Cell("ui/combo_digits_" + tier, new Rect((s[i] - '0') * cw, 0, cw, ch));
                d.rectTransform.sizeDelta = new Vector2(dw, dh);
                d.rectTransform.anchoredPosition = new Vector2((i - (s.Length - 1) / 2f) * adv, 0);
            }
            var full = F("combo_" + tier);
            if (full != null)
            {
                // The sample picture's lower band is the word "COMBO"; the digits above it are a placeholder.
                float tw = full.texture.width, th = full.texture.height;
                if (comboWord == null) comboWord = UiKit.Sprite(comboRoot, null, 0, 0, 10, 10, UiKit.Center, UiKit.Center);
                comboWord.sprite = Game.FinalArt.Cell("ui/combo_" + tier, new Rect(0, th * 0.04f, tw, th * 0.25f));
                float ww = 300 * info.scale * 0.66f, wh = ww * (th * 0.25f) / tw;
                comboWord.rectTransform.sizeDelta = new Vector2(ww, wh);
                comboWord.rectTransform.anchoredPosition = new Vector2(0, -(dh / 2 + wh / 2 - 4));
            }
            return true;
        }

        readonly List<(Text t, float until, float start)> banners = new();
        public System.Func<int> Stardust;
        /// <summary>Opens the skill panel on a slot (the "+" next to a skill button).</summary>
        public System.Action<int> OpenSkillPanel;

        public static Hud Create(World world, bool touch)
        {
            var go = new GameObject("Hud");
            var h = go.AddComponent<Hud>();
            h.world = world;
            h.Build(touch);
            return h;
        }

        Player P => world.Player;

        bool touch;
        void Build(bool touchControls)
        {
            touch = touchControls;
            canvas = UiKit.Canvas("HudCanvas", 10);
            canvas.transform.SetParent(transform, false);
            layer = UiKit.Layer(canvas, "Layer");
            float x0 = 24, y0 = 18;
            if (F("hp_frame") != null && F("hp_fill") != null) BuildFinalBars();
            else {
            UiKit.Rect(layer, x0, y0, 330, 86, 0x0b0d14, 0.55f);
            UiKit.Rect(layer, x0 + 10, y0 + 32, 300, 16, 0x3a1020);
            hpBar = UiKit.Rect(layer, x0 + 10, y0 + 32, 300, 16, 0xff4d5a);
            UiKit.Rect(layer, x0 + 10, y0 + 54, 300, 10, 0x10203a);
            spBar = UiKit.Rect(layer, x0 + 10, y0 + 54, 300, 10, 0x4da3ff);
            UiKit.Rect(layer, x0 + 10, y0 + 70, 300, 5, 0x2a2a1a);
            expBar = UiKit.Rect(layer, x0 + 10, y0 + 70, 0, 5, Colors.Gold);
            lvText = UiKit.Text(layer, x0 + 10, y0 + 4, "", 18, 0xffffff, bold: true);
            hpText = UiKit.Text(layer, x0 + 310, y0 + 31, "", 13, 0xffffff, pivot: UiKit.TopRight);
            spText = UiKit.Text(layer, x0 + 310, y0 + 51, "", 11, 0xffffff, pivot: UiKit.TopRight);
            goldText = UiKit.Text(layer, x0 + 200, y0 + 6, "", 15, Colors.Gold);
            stardustText = UiKit.Text(layer, x0 + 260, y0 + 6, "", 15, 0xcfe8ff);
            buffText = UiKit.Text(layer, x0 + 4, y0 + 92, "", 14, Colors.Buff);
            }
            hudLayer = layer;
            UiKit.Rect(layer, -76, 20, 190, 32, 0x0c0814, 0.6f, UiKit.TopRight, UiKit.TopRight); // plate: readable over bright clouds
            potText = UiKit.Text(layer, -84, 26, "", 16, 0xffffff, anchor: UiKit.TopRight, pivot: UiKit.TopRight, align: TextAnchor.UpperRight, bold: true, outline: 2);
            comboText = UiKit.Text(layer, -40, 250, "", 40, Colors.Crit, anchor: UiKit.TopRight, pivot: UiKit.TopRight, align: TextAnchor.UpperRight, bold: true, outline: 3);
            UiKit.SetAlpha(comboText, 0);

            var cls = P.cls;
            string[] keys = { "U", "I", "O", "P" };
            for (int i = 0; i < cls.skills.Count; i++)
            {
                float bx = -150 + i * 76 - 32, by = touch ? -200 : 20; // off-screen when touch controls draw their own
                var bg = UiKit.Rect(layer, bx, by, 64, 64, 0x000000, 0.4f, UiKit.TopCenter);
                var label = UiKit.Sprite(layer, Game.SpriteBank.Icon(cls.id, i), bx + 2, by + 2, 60, 60, UiKit.TopCenter);
                var cover = UiKit.Rect(layer, bx, by + 64, 64, 0, 0x000000, 0.65f, UiKit.TopCenter, UiKit.BottomLeft);
                var key = UiKit.Text(layer, bx + 4, by + 2, keys[i], 12, 0xffffff, UiKit.TopCenter);
                var lockSprite = Resources.Load<Sprite>("Icons/skill_locked");
                Image lockImg = lockSprite != null ? UiKit.Sprite(layer, lockSprite, bx + 8, by + 8, 48, 48, UiKit.TopCenter) : null;
                // Art: level capsule 36×20 at the bottom-right corner, protruding 4 px outside the slot.
                var levelImg = UiKit.Sprite(layer, SkillLevelBadge(1), bx + 64 - 36 + 4, by + 64 - 20 + 4, 36, 20, UiKit.TopCenter);
                int slot = i;
                var plus = UiKit.Button(layer, bx + 46, by - 12, 30, 30, "+", Colors.Crit, () => OpenSkillPanel?.Invoke(slot), 22, UiKit.TopCenter, UiKit.TopLeft);
                plus.gameObject.SetActive(false);
                skillCd.Add((bg, cover, label, key, lockImg, levelImg, plus));
            }
            if (!touch) UiKit.Text(layer, 0, 92, "J 攻擊  K 跳躍  L 防禦(+方向閃躲)  1/2 藥水  Esc 選單", 13, 0xcfd4e6, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter);

            // Dark plate behind the hint so it reads on any background.
            toastPlate = UiKit.Rect(layer, 0, 144, 10, 40, 0x0c0814, 0.72f, UiKit.TopCenter, UiKit.TopCenter);
            UiKit.SetAlpha(toastPlate, 0);
            toastText = UiKit.Text(layer, 0, 150, "", 20, 0xfff2b3, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true, 2);
            UiKit.SetAlpha(toastText, 0);
            goText = UiKit.Text(layer, -60, 300, "GO →", 44, Colors.Crit, UiKit.TopRight, UiKit.TopRight, TextAnchor.UpperRight, true);
            UiKit.SetAlpha(goText, 0);

            // Fog and flash cover the whole screen, not just the safe area: on a notched phone the layer stops short of
            // the left/right edges and a strip of untouched picture showed on either side of every "black screen".
            fogImg = UiKit.Rect(canvas.transform, 0, 0, 10, 10, 0x1a0f2e, 0f);
            UiKit.Stretch(fogImg.rectTransform);
            fogImg.raycastTarget = false;
            fogImg.transform.SetAsFirstSibling();
            flashImg = UiKit.Rect(canvas.transform, 0, 0, 10, 10, 0xffffff, 0f);
            UiKit.Stretch(flashImg.rectTransform);
            flashImg.raycastTarget = false;
        }

        public void ShowBoss(Enemy e)
        {
            boss = e;
            float y = 118;
            if (F("boss_hp_frame") != null && F("boss_hp_fill") != null)
            {
                // boss_hp_frame is 1440×192 at 2x: name plate on top, a 1368×52 track centred at y 124.
                const float s = 600f / 1440f;
                y = 70;
                // Narrow screens (4:3): the 600 px bar would sit on the gold and stardust counters, so it drops below them.
                var mc = Camera.main;
                if ((mc != null ? mc.aspect : Screen.width / (float)Mathf.Max(1, Screen.height)) < 1.55f) y = 112;
                bossFrame = UiKit.Sprite(layer, F("boss_hp_frame"), 0, y, 1440 * s, 192 * s, UiKit.TopCenter, UiKit.TopCenter);
                bossBar = Fill(layer, F("boss_hp_fill"), -1368 * s / 2, y + 98 * s, 1368 * s, 52 * s, UiKit.TopCenter);
                bossBar.rectTransform.pivot = UiKit.TopLeft;
                bossName = UiKit.Text(layer, 0, y + 45 * s, e.def.name, 16, 0xffffff, UiKit.TopCenter, UiKit.Center, TextAnchor.MiddleCenter, true, 1);
                return;
            }
            bossFrame = UiKit.Rect(layer, 0, y, 620, 22, 0x000000, 0.6f, UiKit.TopCenter, UiKit.TopCenter);
            bossBar = UiKit.Rect(layer, -308, y + 3, 616, 16, 0xc0304a, 1f, UiKit.TopCenter, UiKit.TopLeft);
            bossName = UiKit.Text(layer, 0, y - 26, e.def.name, 18, 0xffb3c6, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true);
        }

        static readonly Sprite[] levelBadges = new Sprite[10];
        /// <summary>Art's pre-rendered "LvN" capsule (skill_level_1…9); levels above 9 reuse 9.</summary>
        public static Sprite SkillLevelBadge(int level)
        {
            int n = Mathf.Clamp(level, 1, 9);
            return levelBadges[n] ??= Resources.Load<Sprite>("Icons/skill_level_" + n);
        }

        public void Toast(string msg) => Toast(msg, 2.0f);

        public void Toast(string msg, float seconds)
        {
            toastText.text = msg;
            UiKit.SetAlpha(toastText, 1);
            toastPlate.rectTransform.sizeDelta = new Vector2(toastText.preferredWidth + 48, 40);
            UiKit.SetAlpha(toastPlate, 0.72f);
            toastUntil = Time.time + seconds;
        }

        Image gemIcon; Text gemText; GameObject gemPlate; RectTransform hudLayer;
        /// <summary>章節寶石 counter beside the potion line: the gem's icon and "n/3" (設計文件 09 §9.2).</summary>
        public void SetGems(Sprite icon, int n)
        {
            if (gemPlate == null)
            {
                var plate = UiKit.Rect(hudLayer, -272, 20, 92, 32, 0x0c0814, 0.6f, UiKit.TopRight, UiKit.TopRight); // left of the potion line, clear of the potion buttons
                gemPlate = plate.gameObject;
                if (icon != null) { gemIcon = UiKit.Sprite(plate.transform, icon, 6, 4, 24, 24); gemIcon.preserveAspect = true; }
                gemText = UiKit.Text(plate.transform, -10, 5, "", 16, 0x9fe4ff, anchor: UiKit.TopRight, pivot: UiKit.TopRight, align: TextAnchor.UpperRight, bold: true, outline: 2);
            }
            gemText.text = $"{n}/3";
        }

        public void ShowGo(bool show) => UiKit.SetAlpha(goText, show ? 0.6f + Mathf.PingPong(Time.time * 2f, 0.4f) : 0);

        /// <summary>Shows the hit counter with a pop; fades when the chain breaks.</summary>
        public void Combo(int n)
        {
            if (n < 2) return;
            comboPop = 1.35f;
            comboUntil = Time.time + 1.8f;
            if (FinalCombo(n)) { comboFinal = true; comboGroup.alpha = 1; UiKit.SetAlpha(comboText, 0); return; }
            comboText.text = $"{n} HITS";
            UiKit.SetAlpha(comboText, 1);
            comboPop = 1.35f;
            comboUntil = Time.time + 1.8f;
        }

        public void Banner(string text, int color, int size)
        {
            // A title that is still up makes room: it steps up a line and leaves early, so two titles never sit on
            // top of each other (the chapter name and the first room's name did, 審查 12/2).
            for (int i = 0; i < banners.Count; i++)
            {
                var (old, until, start) = banners[i];
                old.rectTransform.anchoredPosition += new Vector2(0, (old.fontSize + size) * 0.56f);
                banners[i] = (old, Mathf.Min(until, Time.time + 0.6f), start);
            }
            var t = UiKit.Text(layer, 0, UiKit.H * 0.40f, text, size, color, UiKit.TopCenter, UiKit.Center, TextAnchor.MiddleCenter, true, 3); // 0.40: a stacked title stays clear of the hint plate above
            t.transform.SetAsLastSibling();
            banners.Add((t, Time.time + 1.9f, Time.time));
        }

        /// <summary>濃霧 room affix: a purple haze over the field (0 = clear). Sits under the HUD widgets.</summary>
        public void SetFog(float alpha) => UiKit.SetAlpha(fogImg, alpha);

        public void ScreenFlash(float alpha, float seconds)
        {
            flashAlpha = alpha; flashDur = seconds; flashUntil = Time.time + seconds;
            flashImg.transform.SetAsLastSibling();
        }

        void Update()
        {
            if (P == null) return;
            var p = P;
            SetBar(hpBar, Mathf.Clamp01(p.hp / p.maxHp), 300, 16);
            SetBar(spBar, Mathf.Clamp01(p.sp / p.maxSp), 300, 10);
            float expK = Mathf.Clamp01((float)p.prog.exp / StatFormulas.ExpToNext(p.prog.level));
            expBar.rectTransform.sizeDelta = finalHud ? new Vector2(200 * expK, 4) : new Vector2(300 * expK, 5);
            hpText.text = $"{Mathf.CeilToInt(p.hp)} / {Mathf.RoundToInt(p.maxHp)}";
            spText.text = $"{Mathf.FloorToInt(p.sp)} / {Mathf.RoundToInt(p.maxSp)}";
            lvText.text = lvNum != null ? p.cls.name : $"{p.cls.name}  Lv.{p.prog.level}";
            if (lvNum != null) lvNum.text = p.prog.level.ToString();
            goldText.text = ""; // beta hides gold (growth curve v2 E7): it is still tracked for the merchant room later
            stardustText.text = Stardust != null ? $"✦ {Stardust()}" : "";
            var sb = new System.Text.StringBuilder();
            foreach (var b in p.buffs)
            {
                if (sb.Length > 0) sb.Append("   ");
                sb.Append(b.name).Append(' ').Append(Mathf.CeilToInt((float)(b.until - p.Now) / 1000f)).Append('s');
                if (b.hits.HasValue) sb.Append(" ×").Append(b.hits.Value);
            }
            buffText.text = sb.ToString();
            potText.text = touch ? $"紅藥 ×{world.Inv.red}   藍藥 ×{world.Inv.blue}" : $"[1] 紅藥 ×{world.Inv.red}   [2] 藍藥 ×{world.Inv.blue}";
            string[] keys = { "U", "I", "O", "P" };
            for (int i = 0; i < skillCd.Count; i++)
            {
                var s = p.cls.skills[i];
                var (bg, cover, label, key, lockImg, levelImg, plus) = skillCd[i];
                bool learned = p.SkillLv(s) > 0;
                bool canSpend = Game.GameController.SkillUpBlocker(p, i) == null;
                if (plus.gameObject.activeSelf != canSpend) plus.gameObject.SetActive(canSpend);
                if (canSpend) UiKit.SetAlpha(plus.image, 0.6f + Mathf.PingPong(Time.time * 2.5f, 0.4f));
                if (levelImg != null)
                {
                    if (learned) levelImg.sprite = SkillLevelBadge(p.SkillLv(s));
                    UiKit.SetAlpha(levelImg, learned && levelImg.sprite != null ? 1f : 0f);
                }
                UiKit.SetAlpha(bg, learned ? 0.4f : 0.2f);
                UiKit.SetAlpha(label, learned ? 1f : 0.4f);
                if (lockImg != null) UiKit.SetAlpha(lockImg, learned ? 0f : 0.9f);
                float left = p.CooldownLeft(s);
                cover.rectTransform.sizeDelta = new Vector2(64, left > 0 ? 64 * Mathf.Min(1, left / p.CooldownTotal(s)) : 0);
                key.text = keys[i]; // the level now sits on the art badge
            }
            if (boss != null && bossBar != null)
            {
                SetBar(bossBar, Mathf.Clamp01(boss.hp / boss.maxHp), 616, 16);
                if (boss.dead) { bossBar.enabled = false; bossFrame.enabled = false; bossName.enabled = false; }
            }
            if (toastUntil > 0 && Time.time > toastUntil - 0.4f) { float ta = Mathf.Clamp01((toastUntil - Time.time) / 0.4f); UiKit.SetAlpha(toastText, ta); UiKit.SetAlpha(toastPlate, 0.72f * ta); }
            if (comboUntil > 0)
            {
                comboPop = Mathf.Lerp(comboPop, 1f, Time.deltaTime * 15f);
                (comboFinal ? comboRoot : comboText.transform).localScale = Vector3.one * comboPop;
                if (Time.time > comboUntil - 0.3f)
                {
                    float ca = Mathf.Clamp01((comboUntil - Time.time) / 0.3f);
                    if (comboFinal) comboGroup.alpha = ca; else UiKit.SetAlpha(comboText, ca);
                }
            }
            for (int i = banners.Count - 1; i >= 0; i--)
            {
                var (t, until, start) = banners[i];
                float age = Time.time - start;
                float inK = Mathf.Clamp01(age / 0.22f);
                float back = 1 + 2.7f * Mathf.Pow(inK - 1, 3) + 1.7f * Mathf.Pow(inK - 1, 2);
                t.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, back);
                float a = age < 0.22f ? Mathf.Clamp01(age / 0.1f) : Mathf.Clamp01((until - Time.time) / 0.4f); // full colour within 0.1 s: a half-faded gold title read as brown
                UiKit.SetAlpha(t, a);
                if (Time.time > until) { Destroy(t.gameObject); banners.RemoveAt(i); }
            }
            // Ease-out instead of a linear ramp: the boss-entry flash now pops and settles rather than greying the screen.
            float fk = flashUntil > Time.time ? Mathf.Clamp01((flashUntil - Time.time) / flashDur) : 0;
            UiKit.SetAlpha(flashImg, flashAlpha * fk * fk);
        }
    }
}
