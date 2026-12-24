using BoLike.Core;
using BoLike.Data;
using BoLike.Sim;
using BoLike.Systems;
using BoLike.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BoLike.Game
{
    /// <summary>
    /// The only component the scene needs. Shows a minimal title screen (class pick, stardust, build number)
    /// and starts a run. Everything else is created from code.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        static Bootstrap instance;
        Canvas canvas;
        GameObject title;

        void Awake()
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            CrashLog.Start(BuildInfo.Number);
            SaveSystem.Load();
            GameDb.Load();
            UiKit.EnsureEventSystem(); // UI buttons need one on every platform, not only touch devices
            AudioManager.Instance.transform.SetParent(transform, false); // survives ToTitle()'s root sweep
            // A always-on camera so the title (pure UI) still has something rendering; the game camera draws on top.
            var camGo = new GameObject("TitleCamera");
            camGo.transform.SetParent(transform, false);
            var tc = camGo.AddComponent<Camera>();
            tc.clearFlags = CameraClearFlags.SolidColor;
            tc.backgroundColor = Colors.Rgb(0x2b2140);
            tc.cullingMask = 0;
            tc.depth = -100;
            tc.orthographic = true;
            ShowTitle();
        }

        public static void ToTitle()
        {
            foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.transform.parent == null && go != instance.gameObject && go.GetComponent<UnityEngine.EventSystems.EventSystem>() == null && go.GetComponent<ScreenTransition>() == null) Destroy(go);
            instance.ShowTitle();
        }

        void ShowTitle()
        {
            AudioManager.Instance.PlayMusic("title");
            AudioManager.Instance.StopAmbience();
            var save = SaveSystem.Current;
            canvas = UiKit.Canvas("Title", 5);
            canvas.transform.SetParent(transform, false);
            title = canvas.gameObject;
            // Backdrop covers the whole screen (wider than the 1280×720 design layer on iPhone).
            UiKit.Dim(canvas.transform, 1f).color = Colors.Rgb(0x2b2140);
            var art = Resources.Load<Texture2D>("Bg/title");
            if (art != null)
            {
                var img = UiKit.Rect(canvas.transform, 0, 0, 10, 10, 0xffffff, 0.55f);
                img.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f), 100f);
                var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.preserveAspect = false;
                img.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>().aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
                img.GetComponent<UnityEngine.UI.AspectRatioFitter>().aspectRatio = (float)art.width / art.height;
            }
            var layer = titleLayer = UiKit.Layer(canvas, "Layer");
            var lockSprite0 = Resources.Load<Sprite>("Icons/skill_locked");
            UiKit.Text(layer, 0, 90, "口袋冒險團", 64, 0xfff4de, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true, 4);
            UiKit.Text(layer, 0, 170, "Pocket Adventurers · 封測版", 20, 0xcfd4e6, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter);
            var star = Resources.Load<Sprite>("UI/stardust");
            if (star != null) UiKit.Sprite(layer, star, -52, 196, 28, 28, UiKit.TopCenter, UiKit.TopCenter);
            UiKit.Text(layer, 14, 199, star != null ? $"星塵 {save.stardust}" : $"✦ 星塵 {save.stardust}", 20, 0xcfe8ff, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter);

            // Chapter row (S1): every chapter in order. Locked ones say which boss opens them, chapters without data say
            // "coming soon"; tapping an open one selects it and the class buttons below start a run there.
            var chapter = Progress.DefaultChapter(save);
            var chapters = GameDb.Chapters;
            float cx = -(chapters.Count * 300 - 16) / 2f;
            foreach (var ch in chapters)
            {
                var c = ch;
                bool ready = Progress.ChapterReady(c);
                bool open = ready && (Application.isEditor || Progress.ChapterUnlocked(save, c)); // in the Unity editor every chapter is open for testing
                bool selected = open && c.id == chapter.id;
                var cb = UiKit.Button(layer, cx, 232, 284, 64, "", selected ? 0xf28c28 : open ? 0x1b1830 : 0x14121f, () =>
                {
                    if (!open) { Flash(layer, ready ? GameDb.Str("chapter.locked").Replace("{boss}", UnlockBossName(c)) : GameDb.Str("chapter.soon")); return; }
                    save.lastChapterId = c.id;
                    SaveSystem.Save();
                    AudioManager.Instance.Play("select");
                    Destroy(title);
                    ShowTitle();
                }, 20, UiKit.TopCenter);
                string sub = !ready ? GameDb.Str("chapter.soon")
                    : !open ? GameDb.Str("chapter.locked").Replace("{boss}", UnlockBossName(c))
                    : Progress.ChapterCleared(save, c) ? $"{GameDb.Str("chapter.cleared")} ✓  {c.desc}" : c.desc;
                if (open && c.props != null && !string.IsNullOrEmpty(c.props.gem) && save.chapterGemsBest != null && save.chapterGemsBest.TryGetValue(c.id, out int gemBest) && gemBest > 0)
                    sub = $"◆ {gemBest}/3  {sub}";
                UiKit.Text(cb.transform, 0, 6, $"{GameDb.Str("chapter.start").Replace("{n}", c.order.ToString())}  {c.name}", 20, open ? 0xfff4de : 0x9aa0b4, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true, 1);
                var subText = UiKit.Text(cb.transform, 0, 34, sub, 12, open ? 0xe6e9f5 : 0xffd36b, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, false, 1);
                subText.rectTransform.sizeDelta = new Vector2(270, 24);
                if (!open && lockSprite0 != null) UiKit.Sprite(cb.transform, lockSprite0, -118, 16, 32, 32, UiKit.TopCenter, UiKit.TopCenter);
                cx += 300;
            }
            string stageId = Progress.NextStage(save, chapter).id;

            // Class row: starting classes plus every class that has a stardust unlock. Locked ones show a lock and the
            // price (growth curve v2 §5); tapping one buys it when the stardust is there, like the shop button below.
            var unlocked = new System.Collections.Generic.List<string>(GameDb.StartingClasses);
            var shown = new System.Collections.Generic.List<(string id, UnlockDef unlock)>();
            foreach (var id in unlocked) shown.Add((id, null));
            foreach (var u in GameDb.Unlocks)
            {
                if (u.kind != UnlockKind.Class || unlocked.Contains(u.ValueId)) continue;
                if (save.unlocks.Contains(u.id)) { unlocked.Add(u.ValueId); shown.Add((u.ValueId, null)); }
                else shown.Add((u.ValueId, u));
            }
            var lockSprite = lockSprite0;
            float x = -(shown.Count * 220 - 20) / 2f;
            foreach (var (id, lockedBy) in shown)
            {
                var cls = GameDb.Class(id);
                bool locked = lockedBy != null;
                var btn = UiKit.Button(layer, x, 312, 200, 200, "", locked ? 0x14121f : 0x1b1830, () =>
                {
                    if (!locked) { StartRun(id, stageId); return; }
                    if (save.stardust < lockedBy.cost) { Flash(layer, GameDb.Str("unlock.notEnough")); return; }
                    Buy(save, lockedBy);
                }, 22, UiKit.TopCenter);
                var portrait = SpriteBank.Get($"{id}_front");
                if (portrait != null)
                {
                    var img = UiKit.Sprite(btn.transform, portrait, 0, 8, 130, 122, UiKit.TopCenter, UiKit.TopCenter);
                    if (locked) img.color = new Color(0.35f, 0.35f, 0.4f, 1f);
                }
                if (locked && lockSprite != null) UiKit.Sprite(btn.transform, lockSprite, 0, 40, 72, 72, UiKit.TopCenter, UiKit.TopCenter);
                UiKit.Text(btn.transform, 0, 142, cls.name, 24, locked ? 0x9aa0b4 : 0xfff4de, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true);
                UiKit.Text(btn.transform, 0, 174, locked ? $"✦ {lockedBy.cost} 解鎖" : cls.role, 12, locked ? 0xffd36b : 0xcfd4e6, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter);
                x += 220;
            }
            // Resume (S5): a run saved at a room start continues from that room; discarding it just drops the snapshot
            // (the stardust it earned is already banked).
            var snap = save.runSnapshot;
            bool canResume = snap != null && snap.version == RunSnapshot.CurrentVersion && GameDb.HasRunStage(snap.stageId) && snap.classId != null && unlocked.Contains(snap.classId);
            if (canResume)
            {
                UiKit.Button(layer, -70, 296, 300, 34, GameDb.Str("chapter.resume").Replace("{n}", (snap.roomIndex + 1).ToString()), 0xf28c28, () =>
                {
                    if (ScreenTransition.Playing) return;
                    string name = GameDb.HasRunStage(snap.stageId) ? GameDb.Chapter(GameDb.RunStage(snap.stageId).chapterId).name : "";
                    ScreenTransition.Play(GameDb.Str("chapter.resume").Replace("{n}", (snap.roomIndex + 1).ToString()), name, () =>
                    {
                        Destroy(title);
                        GameController.Resume(snap);
                    }, hold: 0.7f);
                }, 16, UiKit.TopCenter);
                UiKit.Button(layer, 160, 296, 140, 34, GameDb.Str("chapter.resumeDiscard"), 0x7a2a2a, () =>
                {
                    save.runSnapshot = null;
                    SaveSystem.Save();
                    Destroy(title);
                    ShowTitle();
                }, 14, UiKit.TopCenter);
            }
            else if (snap != null) { save.runSnapshot = null; SaveSystem.Save(); } // stale snapshot (data removed): drop it quietly
            string nextLine = GameController.NextUnlockLine(save);
            if (nextLine != null && !canResume) UiKit.Text(layer, 0, 300, nextLine, 14, 0xffd36b, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter);
            ShowUnlockShop(layer, save);
            if (Debug.isDebugBuild || Application.isEditor)
                UiKit.Button(layer, 0, -12, 150, 32, "種子開局", 0x3a3a4a, () => ShowSeedPanel(layer, unlocked), 14, UiKit.BottomCenter, new Vector2(0.5f, 0));
            if (Feedback.Available)
                UiKit.Button(layer, -170, -12, 150, 32, "封測問卷", 0x2f6fb5, () => Feedback.Open(BuildInfo.Number, "title", save.lastSeedCode ?? "-", 0), 14, UiKit.BottomCenter, new Vector2(0.5f, 0));
            if (GameDb.Cards.Count > 0)
            {
                var (ownedCards, totalCards) = Cards.Collection(save);
                UiKit.Button(layer, 170, -12, 150, 32, $"{GameDb.Str("card.title")} {ownedCards}/{totalCards}", ownedCards > 0 ? 0x8a4fd1 : 0x3a3a4a, () => ShowCardBook(layer, save), 14, UiKit.BottomCenter, new Vector2(0.5f, 0));
            }
            if (GameDb.Talents.Count > 0)
            {
                int ownedTalents = save.talents.Count;
                UiKit.Button(layer, 340, -12, 150, 32, $"{GameDb.Str("talent.title")} {ownedTalents}/{GameDb.Talents.Count}", ownedTalents > 0 ? 0x2f8f5f : 0x3a3a4a, () => ShowTalents(layer, save, unlocked, unlocked[0]), 14, UiKit.BottomCenter, new Vector2(0.5f, 0));
            }
            UiKit.Text(layer, -16, -12, $"v{Application.version} ({BuildInfo.Number}) {BuildInfo.Commit}", 12, 0x9aa0b4, UiKit.BottomRight, UiKit.BottomRight, TextAnchor.LowerRight, false, 1);
#if BOLIKE_QA || DEVELOPMENT_BUILD || UNITY_EDITOR
            // Hidden QA entry for beta builds only (BuildIos sets BOLIKE_QA; the App Store menu item does not, since
            // App Review guideline 2.3.1 forbids undocumented features): tap the version label five times within
            // three seconds to open the seed panel with every class, so testers can replay a seed or try the mage/archer.
            var secret = UiKit.Button(layer, 0, 0, 260, 40, "", 0x000000, () =>
            {
                if (Time.unscaledTime - secretTapAt > 3f) secretTaps = 0;
                secretTapAt = Time.unscaledTime;
                if (++secretTaps >= 5) { secretTaps = 0; ShowSeedPanel(layer, new System.Collections.Generic.List<string>(System.Linq.Enumerable.Select(GameDb.Classes, c => c.id))); }
            }, 12, UiKit.BottomRight, UiKit.BottomRight);
            secret.image.color = new Color(0, 0, 0, 0);
            secret.transition = UnityEngine.UI.Selectable.Transition.None;
#endif
            UiKit.Text(layer, 16, -12, TouchControls.IsTouchDevice ? "點選職業開始" : "點選職業開始 · 鍵盤 WASD 移動 J 攻擊 K 跳 L 防禦 UIOP 技能", 12, 0x9aa0b4, UiKit.BottomLeft, UiKit.BottomLeft, TextAnchor.LowerLeft, false, 1);
        }

        void ShowUnlockShop(RectTransform layer, SaveData save)
        {
            float y = 540;
            UiKit.Text(layer, 0, y - 30, "星塵解鎖", 18, 0xcfe8ff, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true);
            int i = 0;
            foreach (var u in GameDb.Unlocks)
            {
                bool owned = save.unlocks.Contains(u.id);
                bool afford = save.stardust >= u.cost;
                var unlock = u;
                float bx = -(GameDb.Unlocks.Count * 180 - 20) / 2f + i * 180;
                var btn = UiKit.Button(layer, bx, y, 160, 70, "", owned ? 0x2f6fb5 : afford ? 0xf28c28 : 0x3a3a4a, () =>
                {
                    if (owned) return;
                    if (save.stardust < unlock.cost) { Flash(layer, GameDb.Str("unlock.notEnough")); return; }
                    Buy(save, unlock);
                }, 16, UiKit.TopCenter);
                UiKit.Text(btn.transform, 0, 8, u.name, 16, 0xffffff, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true, 1);
                UiKit.Text(btn.transform, 0, 30, owned ? "已解鎖" : $"✦ {u.cost}", 13, 0xffffff, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, false, 1);
                UiKit.Text(btn.transform, 0, 48, u.desc, 10, 0xe0e0e0, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, false, 1);
                i++;
            }
        }

        /// <summary>Spends stardust on an unlock and rebuilds the title with a short purchase flash.</summary>
        void Buy(SaveData save, UnlockDef unlock)
        {
            save.stardust -= unlock.cost;
            save.unlocks.Add(unlock.id);
            SaveSystem.Save();
            AudioManager.Instance.Play("buff");
            Destroy(title);
            ShowTitle();
            Flash(titleLayer, $"已解鎖：{unlock.name}");
        }

        RectTransform titleLayer;

        Text flashText;
        float flashUntil;

        /// <summary>One-line notice on the title screen (not enough stardust, purchase done) that fades after a moment.</summary>
        void Flash(RectTransform layer, string msg)
        {
            if (flashText == null || flashText.transform.parent != layer)
                flashText = UiKit.Text(layer, 0, 622, "", 18, 0xfff2b3, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true, 2);
            flashText.text = msg;
            UiKit.SetAlpha(flashText, 1);
            flashUntil = Time.unscaledTime + 2.2f;
        }

        void Update()
        {
            if (flashText != null && flashUntil > 0 && Time.unscaledTime > flashUntil - 0.5f)
                UiKit.SetAlpha(flashText, Mathf.Clamp01((flashUntil - Time.unscaledTime) / 0.5f));
        }

        /// <summary>Debug/QA: start a run from a seed code so a reported run can be replayed (editor and development builds).</summary>
        int secretTaps;
        float secretTapAt;

        void ShowSeedPanel(RectTransform layer, System.Collections.Generic.List<string> classes)
        {
            var panel = UiKit.Modal(layer, 0.8f, layer);
            UiKit.Text(panel, 0, 200, "輸入 8 碼種子碼（留空＝隨機）", 24, 0xfff4de, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true);
            var box = UiKit.Rect(panel, 0, 250, 320, 56, 0xffffff, 0.95f, UiKit.TopCenter, UiKit.TopCenter);
            box.raycastTarget = true;
            var text = UiKit.Text(box.transform, 12, 0, "", 28, 0x111111, UiKit.TopLeft, UiKit.TopLeft, TextAnchor.MiddleLeft, true, 0);
            var textRt = text.rectTransform; textRt.anchorMin = Vector2.zero; textRt.anchorMax = Vector2.one; textRt.offsetMin = new Vector2(12, 0); textRt.offsetMax = new Vector2(-12, 0);
            var field = box.gameObject.AddComponent<UnityEngine.UI.InputField>();
            field.textComponent = text;
            field.characterLimit = 8;
            field.contentType = UnityEngine.UI.InputField.ContentType.Alphanumeric;
            field.text = SaveSystem.Current.lastSeedCode ?? "";
            float x = -(classes.Count * 170 - 10) / 2f;
            foreach (var id in classes)
            {
                var cid = id;
                UiKit.Button(panel, x, 330, 160, 50, GameDb.Class(id).name, 0x2f6fb5, () =>
                {
                    if (ScreenTransition.Playing) return;
                    var code = field.text.Trim();
                    var chapter = Progress.DefaultChapter(SaveSystem.Current);
                    string stage = Progress.NextStage(SaveSystem.Current, chapter).id;
                    ScreenTransition.Play(chapter.name, chapter.desc, () =>
                    {
                        Destroy(title);
                        GameController.Launch(cid, stage, code.Length == 0 ? 0 : Rng.CodeToSeed(code));
                    }, hold: 0.7f);
                }, 20, UiKit.TopCenter);
                x += 170;
            }
            UiKit.Button(panel, 0, 400, 160, 44, "取消", 0x7a2a2a, () => UiKit.CloseModal(panel), 18, UiKit.TopCenter);
            field.ActivateInputField();
        }

        /// <summary>
        /// Card book (S2, design doc 07 §3): every epic card in boss order; owned ones show stars and can be equipped into
        /// the account's slots (2, 3 with the cardSlot unlock), unowned ones say which boss drops them. Set bonuses light
        /// up when two cards of one boss are worn. Layout (罐子 11/3 #5): the cards carry only portrait, name and stars,
        /// the selected card's description, shards and equip button live in a detail strip underneath, so no text ever
        /// runs off a card; the title screen is hidden while the book is open.
        /// </summary>
        void ShowCardBook(RectTransform layer, SaveData save, string selectedId = null)
        {
            var panel = UiKit.Modal(layer, 0.92f, layer);
            int slots = Cards.Slots(save);
            UiKit.Text(panel, 0, 18, GameDb.Str("card.title"), 32, 0xfff4de, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true);
            UiKit.Text(panel, 0, 60, GameDb.Str("card.slots").Replace("{n}", save.equippedCards.Count.ToString()).Replace("{max}", slots.ToString()), 17, 0xcfe8ff, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter);
            var frameSprite = Resources.Load<Sprite>("UI/card_epic");
            var lockSprite = Resources.Load<Sprite>("Icons/skill_locked");
            var cards = GameDb.Cards;
            if (cards.Count == 0) { UiKit.Button(panel, 0, -14, 180, 40, "關閉", 0x2f6fb5, () => UiKit.CloseModal(panel), 18, UiKit.BottomCenter, UiKit.BottomCenter); return; }
            // Default selection: the first equipped card, else the first owned, else the first card.
            if (selectedId == null || Find(cards, c => c.id == selectedId) == null)
            {
                var first = Find(cards, c => Cards.Equipped(save, c.id)) ?? Find(cards, c => save.Card(c.id) != null) ?? cards[0];
                selectedId = first.id;
            }
            int cols = 6;
            float cw = 140, ch = cw * 520 / 360, gap = 12, k = cw / 360f;
            int rows = (cards.Count + cols - 1) / cols;
            float x0 = -(cols * cw + (cols - 1) * gap) / 2f, y0 = 86;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                var prog = save.Card(card.id);
                bool owned = prog != null;
                bool equipped = Cards.Equipped(save, card.id);
                bool selected = card.id == selectedId;
                float cx = x0 + (i % cols) * (cw + gap), cy = y0 + (i / cols) * (ch + gap);
                if (selected) UiKit.Rect(panel, cx - 5, cy - 5, cw + 10, ch + 10, 0xffd36b, 0.95f, UiKit.TopCenter, UiKit.TopLeft);
                Image frame = frameSprite != null
                    ? UiKit.Sprite(panel, frameSprite, cx, cy, cw, ch, UiKit.TopCenter, UiKit.TopLeft)
                    : UiKit.Rect(panel, cx, cy, cw, ch, 0x8a4fd1, 0.95f, UiKit.TopCenter, UiKit.TopLeft);
                if (frameSprite != null) { frame.type = Image.Type.Sliced; frame.preserveAspect = false; }
                if (!owned) frame.color = new Color(0.45f, 0.45f, 0.5f, 1f);
                frame.raycastTarget = true;
                var pick = frame.gameObject.AddComponent<Button>();
                pick.transition = Selectable.Transition.None;
                var cid = card.id;
                pick.onClick.AddListener(() =>
                {
                    if (cid == selectedId) return;
                    AudioManager.Instance.Play("select");
                    UiKit.CloseModal(panel);
                    ShowCardBook(layer, save, cid);
                });
                var portrait = SpriteBank.Get(string.IsNullOrEmpty(card.icon) ? GameDb.Enemy(card.boss).SpriteId + "_side" : card.icon);
                if (portrait != null)
                {
                    var img = UiKit.Sprite(frame.transform, portrait, 0, 40 * k, 210 * k, 210 * k, UiKit.TopCenter, UiKit.TopCenter);
                    img.preserveAspect = true;
                    if (!owned) img.color = new Color(0.3f, 0.3f, 0.35f, 1f);
                }
                if (!owned && lockSprite != null) UiKit.Sprite(frame.transform, lockSprite, 0, 100 * k, 110 * k, 110 * k, UiKit.TopCenter, UiKit.TopCenter);
                var nameText = UiKit.Text(frame.transform, 0, 282 * k, card.name, 16, owned ? 0x2b2140 : 0x6a6a7a, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true, 0);
                nameText.rectTransform.sizeDelta = new Vector2(cw - 40, 24);
                nameText.resizeTextForBestFit = true; nameText.resizeTextMinSize = 11; nameText.resizeTextMaxSize = 16;
                string stars = owned ? new string('★', prog.stars) + new string('☆', System.Math.Max(0, GameDb.Rules.cards.maxStars - prog.stars)) : "";
                if (owned) UiKit.Text(frame.transform, 0, 345 * k, stars, 15, 0xf2a81d, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, false, 0);
                else UiKit.Text(frame.transform, 0, 345 * k, GameDb.Str("card.locked"), 12, 0x7a7a8a, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, false, 0);
                // Status ribbon at the foot of the card.
                string ribbon = equipped ? GameDb.Str("card.equipped") : owned ? GameDb.Str("card.owned") : GameDb.Str("card.source").Replace("{boss}", GameDb.Enemy(card.boss).name);
                var rib = UiKit.Rect(frame.transform, 0, -16, cw - 40, 24, equipped ? 0xf28c28 : owned ? 0x2f6fb5 : 0x3a3a4a, 0.95f, UiKit.BottomCenter, UiKit.BottomCenter);
                var ribText = UiKit.Text(rib.transform, 0, 0, ribbon, 12, 0xffffff, UiKit.Center, UiKit.Center, TextAnchor.MiddleCenter, true, 0);
                ribText.rectTransform.sizeDelta = new Vector2(cw - 44, 22);
                ribText.resizeTextForBestFit = true; ribText.resizeTextMinSize = 9; ribText.resizeTextMaxSize = 12;
                if (equipped) UiKit.Rect(frame.transform, 0, 0, cw, 6, 0xf28c28, 1f, UiKit.TopCenter, UiKit.TopCenter);
            }

            // Detail strip for the selected card.
            float stripY = y0 + rows * (ch + gap) + 4, stripH = 108;
            float stripW = cols * cw + (cols - 1) * gap;
            var sel = Find(cards, c => c.id == selectedId);
            var selProg = save.Card(sel.id);
            bool selOwned = selProg != null, selEquipped = Cards.Equipped(save, sel.id);
            var strip = UiKit.Rect(panel, 0, stripY, stripW, stripH, 0x1b1830, 0.96f, UiKit.TopCenter, UiKit.TopCenter);
            UiKit.Rect(strip.transform, 0, 0, stripW, 3, selOwned ? 0xffd36b : 0x5c6b7a, 1f, UiKit.TopCenter, UiKit.TopCenter);
            var selPortrait = SpriteBank.Get(string.IsNullOrEmpty(sel.icon) ? GameDb.Enemy(sel.boss).SpriteId + "_side" : sel.icon);
            if (selPortrait != null)
            {
                var pi = UiKit.Sprite(strip.transform, selPortrait, 14, 12, 84, 84);
                pi.preserveAspect = true;
                if (!selOwned) pi.color = new Color(0.3f, 0.3f, 0.35f, 1f);
            }
            string selStars = selOwned ? new string('★', selProg.stars) + new string('☆', System.Math.Max(0, GameDb.Rules.cards.maxStars - selProg.stars)) : "";
            UiKit.Text(strip.transform, 112, 12, sel.name + (selOwned ? "  " + selStars : ""), 22, 0xfff4de, bold: true, outline: 1);
            string sub;
            if (!selOwned) sub = GameDb.Str("card.source").Replace("{boss}", GameDb.Enemy(sel.boss).name) + "　" + GameDb.Str("card.locked");
            else
            {
                sub = selProg.stars < GameDb.Rules.cards.maxStars && sel.starScale > 0
                    ? GameDb.Str("card.shards").Replace("{n}", selProg.shards.ToString()).Replace("{need}", GameDb.Rules.cards.shardsPerStar.ToString())
                    : GameDb.Str("card.maxStars");
            }
            UiKit.Text(strip.transform, 112, 44, sub, 14, 0x9aa0b4, outline: 1);
            bool implemented = sel.effects.TrueForAll(ef => RunMods.Handles(ef.kind));
            string descStr = implemented ? sel.desc : sel.desc + "（" + GameDb.Str("card.soon") + "）";
            var descText = UiKit.Text(strip.transform, 112, 66, descStr, 17, selOwned ? 0xffffff : 0xb0b4c4, outline: 1);
            descText.rectTransform.sizeDelta = new Vector2(stripW - 112 - 220, 40);
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText.verticalOverflow = VerticalWrapMode.Truncate;
            descText.resizeTextForBestFit = true; descText.resizeTextMinSize = 12; descText.resizeTextMaxSize = 17;
            string label = !selOwned ? GameDb.Str("card.locked") : selEquipped ? GameDb.Str("card.unequip") : GameDb.Str("card.equip");
            int color = !selOwned ? 0x3a3a4a : selEquipped ? 0x7a2a2a : 0xf28c28;
            var selId = sel.id;
            var eq = UiKit.Button(strip.transform, -16, 0, 170, 48, label, color, () =>
            {
                if (!selOwned) return;
                if (Cards.Equipped(save, selId)) Cards.Unequip(save, selId);
                else if (!Cards.Equip(save, selId)) { Flash(panel, GameDb.Str("card.slotsFull")); return; }
                SaveSystem.Save();
                AudioManager.Instance.Play("select");
                UiKit.CloseModal(panel);
                ShowCardBook(layer, save, selId);
            }, 18, UiKit.MiddleRight, UiKit.MiddleRight);
            eq.interactable = selOwned;

            float footY = stripY + stripH + 8;
            var sets = Cards.ActiveSets(save);
            string setLine = sets.Count > 0
                ? string.Join("   ", sets.ConvertAll(st => GameDb.Str("card.set").Replace("{name}", st.name) + "：" + st.desc))
                : GameDb.Str("card.setHint");
            var setText = UiKit.Text(panel, 0, footY, setLine, 15, sets.Count > 0 ? 0xffd36b : 0x9aa0b4, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, sets.Count > 0, 1);
            setText.rectTransform.sizeDelta = new Vector2(stripW, 24);
            UiKit.Button(panel, 0, -12, 180, 40, "關閉", 0x2f6fb5, () => UiKit.CloseModal(panel), 18, UiKit.BottomCenter, UiKit.BottomCenter);
        }

        /// <summary>
        /// Talent page (S3, design doc 08 §2.3): one tab per unlocked class, ten nodes bought in order with stardust,
        /// keystones (★) marked, and a free reset that refunds everything spent on the class.
        /// </summary>
        void ShowTalents(RectTransform layer, SaveData save, System.Collections.Generic.List<string> classes, string classId)
        {
            var panel = UiKit.Modal(layer, 0.92f, layer);
            var nodes = GameDb.TalentsFor(classId);
            var cls = GameDb.Class(classId);
            UiKit.Text(panel, 0, 22, GameDb.Str("talent.title"), 34, 0xfff4de, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true);
            UiKit.Text(panel, -16, 28, $"✦ {save.stardust}", 20, 0xffd36b, UiKit.TopRight, UiKit.TopRight, TextAnchor.UpperRight, true);
            // Class tabs.
            float tabW = 150, tabX = -(classes.Count * (tabW + 10) - 10) / 2f;
            for (int i = 0; i < classes.Count; i++)
            {
                var cid = classes[i];
                var c = GameDb.Class(cid);
                bool hasLine = GameDb.TalentsFor(cid).Count > 0;
                UiKit.Button(panel, tabX + i * (tabW + 10), 68, tabW, 36, c.name + (hasLine ? "" : "（籌備中）"), cid == classId ? 0xf28c28 : hasLine ? 0x2f6fb5 : 0x3a3a4a, () =>
                {
                    if (cid == classId) return;
                    AudioManager.Instance.Play("select");
                    UiKit.CloseModal(panel);
                    ShowTalents(layer, save, classes, cid);
                }, 16, UiKit.TopCenter, UiKit.TopLeft);
            }
            int ownedCount = Talents.OwnedFor(save, classId).Count;
            UiKit.Text(panel, 0, 112, GameDb.Str("talent.progress").Replace("{n}", ownedCount.ToString()) + (ownedCount >= nodes.Count && nodes.Count > 0 ? "  " + GameDb.Str("talent.owned") : ""), 16, 0xcfe8ff, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter);
            // Nodes: two rows of five, connected left to right.
            int cols = 5;
            float nw = 220, nh = 150, gap = 16;
            float x0 = -(cols * nw + (cols - 1) * gap) / 2f;
            var next = Talents.Next(save, classId);
            for (int i = 0; i < nodes.Count; i++)
            {
                var t = nodes[i];
                bool owned = Talents.Owned(save, t);
                bool isNext = next != null && next.id == t.id;
                bool afford = save.stardust >= t.cost;
                float nx = x0 + (i % cols) * (nw + gap), ny = 140 + (i / cols) * (nh + gap + 10);
                int color = owned ? 0x2f8f5f : isNext ? (afford ? 0xf28c28 : 0x6a4a2a) : 0x2a2a3a;
                var box = UiKit.Rect(panel, nx, ny, nw, nh, color, 0.95f, UiKit.TopCenter, UiKit.TopLeft);
                if (t.keystone) UiKit.Rect(box.transform, 0, 0, nw, 5, 0xffd36b, 1f, UiKit.TopCenter, UiKit.TopCenter);
                if (i % cols != cols - 1 && i + 1 < nodes.Count) UiKit.Rect(panel, nx + nw, ny + nh / 2 - 2, gap, 4, owned ? 0x2f8f5f : 0x3a3a4a, 1f, UiKit.TopCenter, UiKit.TopLeft);
                UiKit.Text(box.transform, 0, 10, $"{t.tier}. {t.name}" + (t.keystone ? " ★" : ""), 18, owned || isNext ? 0xffffff : 0x8a8a9a, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true, 1);
                var desc = UiKit.Text(box.transform, 0, 38, t.desc, 13, owned || isNext ? 0xf0f0f0 : 0x8a8a9a, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, false, 0);
                desc.rectTransform.sizeDelta = new Vector2(nw - 20, 64);
                if (t.keystone) UiKit.Text(box.transform, 0, 100, GameDb.Str("talent.keystone"), 11, 0xffd36b, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, false, 0);
                string label = owned ? GameDb.Str("talent.owned") : isNext ? GameDb.Str("talent.buy").Replace("{cost}", t.cost.ToString()) : GameDb.Str("talent.needPrev");
                var node = t;
                UiKit.Button(box.transform, 0, -8, nw - 24, 28, label, owned ? 0x1f5f3f : isNext && afford ? 0xd9731a : 0x3a3a4a, () =>
                {
                    string why = Talents.Blocker(save, node);
                    if (why != null) { Flash(panel, GameDb.Str(why)); return; }
                    Talents.Buy(save, node);
                    SaveSystem.Save();
                    AudioManager.Instance.Play("talentBuy");
                    UiKit.CloseModal(panel);
                    ShowTalents(layer, save, classes, classId);
                }, 13, UiKit.BottomCenter, UiKit.BottomCenter);
            }
            int spent = Talents.Spent(save, classId);
            if (spent > 0)
            {
                UiKit.Button(panel, -110, -14, 200, 40, GameDb.Str("talent.reset"), 0x7a2a2a, () =>
                {
                    var confirm = UiKit.Modal(panel, 0.85f);
                    UiKit.Text(confirm, 0, 280, GameDb.Str("talent.resetConfirm").Replace("{n}", spent.ToString()), 20, 0xfff4de, UiKit.TopCenter, UiKit.TopCenter, TextAnchor.UpperCenter, true);
                    UiKit.Button(confirm, -110, 340, 200, 44, "確定重置", 0xd9731a, () =>
                    {
                        Talents.Reset(save, classId);
                        SaveSystem.Save();
                        AudioManager.Instance.Play("talentReset");
                        UiKit.CloseModal(confirm);
                        UiKit.CloseModal(panel);
                        ShowTalents(layer, save, classes, classId);
                    }, 18, UiKit.TopCenter);
                    UiKit.Button(confirm, 110, 340, 200, 44, "取消", 0x3a3a4a, () => UiKit.CloseModal(confirm), 18, UiKit.TopCenter);
                }, 18, UiKit.BottomCenter, UiKit.BottomCenter);
            }
            UiKit.Button(panel, spent > 0 ? 110 : 0, -14, 180, 40, "關閉", 0x2f6fb5, () => UiKit.CloseModal(panel), 18, UiKit.BottomCenter, UiKit.BottomCenter);
        }

        static CardDef Find(System.Collections.Generic.IReadOnlyList<CardDef> cards, System.Predicate<CardDef> match)
        {
            foreach (var c in cards) if (match(c)) return c;
            return null;
        }

        void StartRun(string classId, string stageId)
        {
            if (ScreenTransition.Playing) return;
            var chapter = GameDb.HasRunStage(stageId) ? GameDb.Chapter(GameDb.RunStage(stageId).chapterId) : null;
            string name = chapter != null ? $"{GameDb.Str("chapter.start").Replace("{n}", chapter.order.ToString())}  {chapter.name}" : "";
            // The shutter covers the screen before the title is torn down and the run built, so neither the empty
            // frame between them nor the first room's setup is ever seen.
            ScreenTransition.Play(name, chapter?.desc, () =>
            {
                Destroy(title);
                GameController.Launch(classId, stageId);
            }, hold: 0.7f);
        }

        /// <summary>Name of the boss whose first kill opens a chapter, for the locked label.</summary>
        static string UnlockBossName(ChapterDef c)
        {
            string id = c.unlock?.bossKill;
            if (string.IsNullOrEmpty(id)) return "";
            try { return GameDb.Enemy(id).name; } catch (System.Collections.Generic.KeyNotFoundException) { return id; }
        }
    }

    /// <summary>Build number and commit shown on the title screen; filled in by the build script.</summary>
    public static class BuildInfo
    {
        public static string Number => Resources.Load<TextAsset>("build-number")?.text.Trim() ?? "dev";
        public static string Commit => Resources.Load<TextAsset>("build-commit")?.text.Trim() ?? "";
    }
}
