using System;
using System.IO;
using System.Reflection;
using BoLike.Game;
using BoLike.Sim;
using BoLike.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace BoLike.Editor
{
    /// <summary>
    /// Plays a stage by itself and saves screenshots, so art changes can be checked from the terminal:
    ///   Unity -projectPath unity -executeMethod BoLike.Editor.ShotRunner.Run -shotClass swordsman -shotStage 1-1 -shotSeconds 20
    /// Pictures go to Builds/shots/. The player's save file is copied before the run and put back afterwards.
    /// </summary>
    [InitializeOnLoad]
    public static class ShotRunner
    {
        const string Key = "BoLike.ShotRunner";
        const string OutDir = "Builds/shots";
        static double t0, nextShot, nextTap;
        static int shot;
        static GameController gc;
        static int lootShown;
        static string cls, stage, tag;
        static float seconds;
        static bool started, bossSpawned;
        static int segment;

        static ShotRunner()
        {
            if (SessionState.GetString(Key, "") == "") return;
            EditorApplication.playModeStateChanged += OnState;
            EditorApplication.update += Tick;
        }

        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return fallback;
        }

        public static void Run()
        {
            Directory.CreateDirectory(OutDir);
            string save = Path.Combine(Application.persistentDataPath, "save.json");
            foreach (var f in Directory.Exists(Application.persistentDataPath) ? Directory.GetFiles(Application.persistentDataPath) : new string[0])
                File.Copy(f, Path.Combine(OutDir, "savebackup_" + Path.GetFileName(f)), true);
            SessionState.SetString(Key, $"{Arg("-shotClass", "swordsman")}|{Arg("-shotStage", "1-1")}|{Arg("-shotSeconds", "20")}|{Arg("-shotTag", "")}|{Arg("-shotTerrain", "")}|{Arg("-shotSeed", "12345")}|{Arg("-shotAspect", "1280x720")}");
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.playModeStateChanged += OnState;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void OnState(PlayModeStateChange c)
        {
            Debug.Log($"[ShotRunner] state {c}");
            if (c != PlayModeStateChange.EnteredEditMode || SessionState.GetString(Key, "") == "") return;
            SessionState.SetString(Key, "");
            // Put the save files back the way they were.
            foreach (var f in Directory.GetFiles(OutDir, "savebackup_*"))
            {
                File.Copy(f, Path.Combine(Application.persistentDataPath, Path.GetFileName(f).Substring("savebackup_".Length)), true);
                File.Delete(f);
            }
            EditorApplication.Exit(0);
        }

        /// <summary>Batch mode has no game view, so render the main camera into a texture (the uGUI overlay is not included).
        /// Lets the capture run while the Mac is busy with another full-screen app.</summary>
        static int shotW = 1280, shotH = 720;
        static void CameraShot(string file, int w = 0, int h = 0)
        {
            if (w <= 0) { w = shotW; h = shotH; }
            var cam = Camera.main;
            if (cam == null) return;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            // Overlay canvases are not part of a camera render: hang them on the camera for this one frame so the HUD shows.
            var moved = new System.Collections.Generic.List<(Canvas c, int order)>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                moved.Add((c, c.sortingOrder));
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f;
                c.sortingOrder = Mathf.Min(32767, 32200 + c.sortingOrder);
            }
            Canvas.ForceUpdateCanvases();
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            foreach (var (c, order) in moved) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; }
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(file, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static int fullRoom;
        static double resumeAt;
        static double fullRoomAt;
        static bool fullForced;
        static ulong runSeed;
        /// <summary>-shotTag pace / pacebasic (設計 10.3): the full playthrough on a fixed 0.02 s step with every bot timer on game
        /// time, skills used as they come off cooldown and skill points spent; "pacebasic" keeps to the basic attack.</summary>
        static bool Pace => tag == "pace" || tag == "pacebasic" || tag == "pace1x" || tag == "poses"; // poses: a pace run that also has the ultimate learned, for pose shots; // pace1x: the same at real speed (50 steps a second), to check the fast runs against
        static float stClip; static bool stBoss;
        // Review shots taken once per segment while a pace run plays (狼王 poses, the hero's idle / attack / ultimate, the chapter 3 boss room at two aspects).
        static readonly System.Collections.Generic.HashSet<string> posed = new();
        static float wolfAt = -1; static bool ultPressed; static int ultSeq; static float ultCastAt = -10; static float ultSeqAt; static FighterState ultSeqState;
        static string fxSkill; static int fxSeq; static float fxUntil = -1, fxLast = -1;
        static void Pose(string name, int w = 0, int h = 0)
        {
            if (!posed.Add(name)) return;
            CameraShot($"{OutDir}/pose_{cls}_{stage}_{name}.png", w, h);
        }

        static void PoseShots(World world, RunState run)
        {
            var p = world.Player;
            foreach (var e in world.Enemies)
            {
                if (e.def.AiKind != "alphaWolf") continue;
                if (wolfAt < 0) { wolfAt = Time.time; Debug.Log($"[ShotRunner] WOLF {cls} seed={runSeed} appears in room {run.roomIndex + 1} hp={e.maxHp:0}"); }
                if (e.dead) { if (posed.Add("wolfDead")) Debug.Log($"[ShotRunner] WOLF {cls} seed={runSeed} down after {Time.time - wolfAt:0.0}s playerHp={p.hp:0}/{p.maxHp:0} playerDead={p.dead}"); continue; }
                float d = Mathf.Abs(e.x - p.x);
                if (e.Howling && e.hp > e.maxHp * 0.6f && e.stateTime > 300) Pose("wolf_howl");
                if (e.Howling && e.hp <= e.maxHp * 0.5f && world.AliveEnemies > 1) Pose("wolf_call");
                if (e.state == FighterState.Windup && e.stateTime > 300) Pose("wolf_windup");
                if (e.state == FighterState.Lunge && e.stateTime > 120) Pose("wolf_bite");
                if (!e.Howling && !e.Entering && d > 140 && d < 260 && (e.state == FighterState.Idle || e.state == FighterState.Walk) && (p.state == FighterState.Idle || p.state == FighterState.Attack)) Pose("wolf_stand");
            }
            if (tag == "poses" && fxSkill != null)
            {
                if (fxSkill == "basic")
                {
                    // Starts on the swing that is about to land, ends 0.2 s after the first hit.
                    if (fxUntil < 0 && fxSeq == 0 && p.state == FighterState.Attack && world.AliveEnemies > 0 && Time.time - stRoomAt > 5f)
                        foreach (var e in world.Enemies) if (!e.dead && world.Now - e.lastHitAt < 30) fxUntil = Time.time + 0.2f;
                }
                else if (ultPressed && fxSeq == 0 && fxUntil < 0 && p.state == FighterState.Cast) fxUntil = Time.time + 2.2f;
                if (fxUntil > 0 && Time.time <= fxUntil && fxSeq < 60 && Time.time - fxLast >= (fxSkill == "basic" ? 0.019f : 0.039f))
                { fxLast = Time.time; CameraShot($"{OutDir}/fxseq_{cls}_{fxSkill}_{fxSeq++:00}.png"); }
                return;
            }
            if (tag == "poses")
            {
                if (p.state == FighterState.Idle && Time.time > 1.5f && world.AliveEnemies == 0) Pose("idle");
                if (p.state == FighterState.Attack && p.stateTime > 140 && world.AliveEnemies > 0 && Time.time - stRoomAt > 5f) Pose("attack");
                if (ultPressed && p.state == FighterState.CastEnd) ultCastAt = Time.time;
                if (ultPressed && p.state == FighterState.Cast && p.stateTime > 300) Pose("ult");
                // Six-or-so consecutive looks at the ultimate, for checking that the body stays over its shadow.
                if (((ultPressed && (p.state == FighterState.Cast || p.state == FighterState.CastEnd || Time.time - ultCastAt < 0.9f)) || (p.cls.id == "thief" && p.state == FighterState.Attack && p.combo >= 3 && Time.time - stRoomAt > 5f)) && ultSeq < 12 && (ultSeq == 0 || p.stateTime - ultSeqAt >= 70 || p.state != ultSeqState))
                { ultSeqAt = p.stateTime; ultSeqState = p.state; CameraShot($"{OutDir}/ultseq_{cls}_{ultSeq++:00}.png"); }
            }
            if (run.InBossRoom && stage.StartsWith("desertRuins") && world.AliveEnemies > 0 && Time.time - stRoomAt > 4f)
            {
                Pose($"bossroom_{shotW}x{shotH}");
            }
        }
        static float stRoomAt;
        static float stFight, stIdle, stWalk, stDmg, stWorst; static int stFrames, stSlow, stFrame; static float stLast;
        static T Field<T>(string name) => (T)typeof(GameController).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(gc);
        // ---- pacing report (design doc 10 §10.6): what the bot cast, where the fight time went, what dealt the damage ----
        static readonly System.Collections.Generic.Dictionary<string, float> statCasts = new(), statSpShort = new(), statDmg = new();
        static readonly System.Collections.Generic.HashSet<string> statShort = new(), statCooling = new();
        static float statHit, statMiss, statCast, statWalk, statOther, statSwing, statGapSum; static int statGapN; static bool statSwingHit;
        static double statLaunchAt = -1; static float statPrevStateTime; static FighterState statPrevState; static World statWorld;
        static void Bump(System.Collections.Generic.Dictionary<string, float> d, string k, float v) { d.TryGetValue(k, out var c); d[k] = c + v; }
        static string Dump(System.Collections.Generic.Dictionary<string, float> d) { var sb = new System.Text.StringBuilder(); foreach (var kv in d) sb.Append($"{kv.Key}:{kv.Value:0} "); return sb.Length == 0 ? "-" : sb.ToString().Trim().Replace(' ', ','); }
        static void StatReset()
        {
            statCasts.Clear(); statSpShort.Clear(); statDmg.Clear(); statShort.Clear(); statCooling.Clear();
            statHit = statMiss = statCast = statWalk = statOther = statSwing = statGapSum = 0; statGapN = 0; statSwingHit = false; statLaunchAt = -1;
        }
        static void StatFlushSwing() { if (statSwing > 0) { if (statSwingHit) statHit += statSwing; else statMiss += statSwing; } statSwing = 0; statSwingHit = false; }
        static void StatSample(World world, float dts, bool fighting)
        {
            var p = world.Player;
            if (statWorld != world)
            {
                statWorld = world;
                world.EnemyDamaged += (e, h) =>
                {
                    if (!(h.source is Player)) return;
                    string k = h.tag ?? "basic";
                    Bump(statDmg, k, h.damage);
                    if (k == "basic") statSwingHit = true;
                    if (statLaunchAt >= 0 && world.Now - statLaunchAt > 50) { statGapSum += (float)(world.Now - statLaunchAt) / 1000f; statGapN++; statLaunchAt = -1; }
                    if (k == "basic" && h.launch > 0 && statLaunchAt < 0) statLaunchAt = world.Now;
                };
            }
            foreach (var sk in p.cls.skills)
            {
                bool cooling = p.CooldownLeft(sk) > 0;
                if (cooling && !statCooling.Contains(sk.id)) { statCooling.Add(sk.id); Bump(statCasts, sk.id, 1); }
                else if (!cooling) statCooling.Remove(sk.id);
            }
            bool swing = p.state == FighterState.Attack || p.state == FighterState.AirAttack;
            if (statSwing > 0 && (!swing || p.state != statPrevState || p.stateTime < statPrevStateTime)) StatFlushSwing();
            statPrevState = p.state; statPrevStateTime = (float)p.stateTime;
            if (!fighting) return;
            if (swing) statSwing += dts;
            else if (p.state == FighterState.Cast || p.state == FighterState.CastEnd) statCast += dts;
            else if (p.state == FighterState.Walk) statWalk += dts;
            else statOther += dts;
        }
        static void StatLog()
        {
            StatFlushSwing();
            float tot = Mathf.Max(0.01f, statHit + statMiss + statCast + statWalk + statOther);
            Debug.Log($"[ShotRunner] STAT {cls} {stage} seed={runSeed} casts={Dump(statCasts)} spShort={Dump(statSpShort)} dmg={Dump(statDmg)} time hit={statHit / tot * 100:0}% miss={statMiss / tot * 100:0}% cast={statCast / tot * 100:0}% walk={statWalk / tot * 100:0}% other={statOther / tot * 100:0}% fightTotal={tot:0.0}s launchGap={(statGapN > 0 ? statGapSum / statGapN : 0):0.00}s n={statGapN}");
        }

        static void Call(string name, params object[] args) => typeof(GameController).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(gc, args);

        /// <summary>
        /// -shotTag full: plays the stage from its first room to the boss. Picks the first perk of every offer, walks to
        /// the door, and reports each room. A room that takes too long has its monsters removed (logged as "forced") so the
        /// run still reaches the later rooms; a room that then still does not end is reported as STUCK. True = segment over.
        /// </summary>
        static bool FullRun(World world, double now, double t)
        {
            var run = Field<RunState>("run");
            bool finished = Field<bool>("finished");
            var overlay = Field<GameObject>("overlay");
            // Pacing numbers for the room being played (game seconds): fighting, waiting with nothing alive, walking to the door.
            if (!world.Player.dead && overlay == null)
            {
                float dts = Mathf.Min(0.2f, Time.time - stLast); // the editor ticks more often than the game renders
                bool clr = Field<bool>("roomCleared");
                if (clr) stWalk += dts; else if (world.AliveEnemies == 0) stIdle += dts; else stFight += dts;
                StatSample(world, dts, !clr && world.AliveEnemies > 0);
                if (Time.frameCount != stFrame) { stFrame = Time.frameCount; stClip += Mathf.Max(0, Time.deltaTime - 0.05f); stWorst = Mathf.Max(stWorst, Time.unscaledDeltaTime); stFrames++; stSlow += Time.unscaledDeltaTime > 0.034f ? 1 : 0; }
            }
            stLast = Time.time;
            if (overlay == null) PoseShots(world, run);
            if (run.roomIndex != fullRoom)
            {
                if (fullRoom >= 0) Debug.Log($"[ShotRunner] PACE {cls} {stage} room {fullRoom + 1} fight={stFight:0.0} idle={stIdle:0.0} walk={stWalk:0.0} dmg={stDmg:0} forced={fullForced} worstFrame={stWorst * 1000:0}ms slow={stSlow}/{stFrames} seed={runSeed} tag={tag} clipped={stClip:0.00} boss={stBoss} lv={world.Player.prog.level}");
                stFight = stIdle = stWalk = stDmg = stWorst = stClip = 0; stFrames = stSlow = 0;
                fullRoom = run.roomIndex; fullRoomAt = now; fullForced = false; stBoss = run.InBossRoom; stRoomAt = Time.time;
                Debug.Log($"[ShotRunner] FULL {cls} {stage} room {fullRoom + 1} {run.CurrentRoomId} affix={run.AffixAt(fullRoom)} elite={run.EliteAt(fullRoom)} barrels={world.Breakables.Count} t={t:0}");
            }
            if (overlay != null)
            {
                var choices = Field<System.Collections.Generic.List<BoLike.Data.PerkDef>>("perkChoices");
                if (choices != null && choices.Count > 0) { Call("PickPerk", choices[0]); return false; }
                if (finished)
                {
                    Debug.Log($"[ShotRunner] PACE {cls} {stage} room {fullRoom + 1} fight={stFight:0.0} idle={stIdle:0.0} walk={stWalk:0.0} dmg={stDmg:0} forced={fullForced} worstFrame={stWorst * 1000:0}ms slow={stSlow}/{stFrames} seed={runSeed} tag={tag} clipped={stClip:0.00} boss={stBoss} lv={world.Player.prog.level}");
                    StatLog();
                    Debug.Log($"[ShotRunner] FULL DONE {cls} {stage} rooms={run.roomsCleared}/{run.CombatRooms} boss={run.bossKilled} gems={GameController.GemCount(run.gemMask)} barrelPotions={run.barrelPotions} t={t:0}");
                    CameraShot($"{OutDir}/full{cls}_{stage}_result.png");
                    Time.timeScale = 1f; Time.captureDeltaTime = 0f;
                    segment++; started = false; resumeAt = EditorApplication.timeSinceStartup + 1.0;
                    Bootstrap.ToTitle();
                    return true;
                }
                return false;
            }
            double inRoom = now - fullRoomAt;
            bool cleared = Field<bool>("roomCleared");
            if (!cleared && !fullForced && inRoom > (Pace ? (run.InBossRoom ? 175 : 120) : run.InBossRoom ? 70 : 48))
            {
                fullForced = true;
                Debug.Log($"[ShotRunner] FULL forced room {fullRoom + 1}: alive={world.AliveEnemies} after {inRoom:0}s");
                foreach (var e in world.Enemies) if (!e.dead) Debug.Log($"[ShotRunner]   left {e.def.id} x={e.x:0} y={e.y:0} z={e.z:0} hp={e.hp:0}/{e.maxHp:0} state={e.state} sub={e.Submerged} hit={e.CanBeHit} | player x={world.Player.x:0} y={world.Player.y:0} state={world.Player.state} lock={world.LockRight:0} cam={world.CamX:0}");
                CameraShot($"{OutDir}/full{cls}_{stage}_forced{fullRoom + 1}.png");
            }
            if (fullForced && !cleared) foreach (var e in world.Enemies.ToArray()) if (!e.dead && !e.Submerged) e.TakeHit(new HitInfo { damage = 99999 });
            if (inRoom > (Pace ? 275 : 110) && !finished)
            {
                Debug.Log($"[ShotRunner] FULL STUCK {cls} {stage} room {fullRoom + 1} {run.CurrentRoomId}: cleared={cleared} alive={world.AliveEnemies} pending={Field<int>("pendingSpawns")} doorOpen={Field<bool>("doorOpen")} wave={Field<int>("waveIndex")} px={world.Player.x:0} width={world.StageWidth:0} lock={world.LockRight:0} state={world.Player.state}");
                foreach (var e in world.Enemies) if (!e.dead) Debug.Log($"[ShotRunner]   alive {e.def.id} x={e.x:0} state={e.state} submerged={e.Submerged} canBeHit={e.CanBeHit}");
                CameraShot($"{OutDir}/full{cls}_{stage}_stuck.png");
                Time.timeScale = 1f; Time.captureDeltaTime = 0f;
                segment++; started = false; resumeAt = EditorApplication.timeSinceStartup + 1.0;
                Bootstrap.ToTitle();
                return true;
            }
            return false;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            AudioListener.volume = 0f; // 罐子 12/2: automated runs are silent; this only lives in the batch process, not in his own Play sessions
            var parts = SessionState.GetString(Key, "").Split('|');
            if (parts.Length < 4) return;
            // -shotAspect WxH: the camera plays and is filmed at that shape (the batch process has a 640x480 screen, which made
            // the game lay itself out for 4:3 while the shots were rendered 16:9).
            if (parts.Length > 6 && parts[6].Contains("x")) { var wh = parts[6].Split('x'); int.TryParse(wh[0], out shotW); int.TryParse(wh[1], out shotH); }
            if (Camera.main != null) Camera.main.aspect = shotW / (float)shotH;
            double now = EditorApplication.timeSinceStartup;
            if (!started)
            {
                if (Time.frameCount < 30) return;
                if (segment > 0 && now < resumeAt) return; // let the title rebuild for a second
                started = true;
                // -shotClass / -shotStage take comma lists: one segment per pair, played one after another.
                var cl = parts[0].Split(','); var sl = parts[1].Split(',');
                if (segment >= Mathf.Max(cl.Length, sl.Length)) { GameInput.MoveOverride = null; EditorApplication.ExitPlaymode(); return; }
                cls = cl[Mathf.Min(segment, cl.Length - 1)]; stage = sl[Mathf.Min(segment, sl.Length - 1)];
                seconds = float.Parse(parts[2]); tag = parts[3];
                // -shotTag poses-<skill id | basic>: a poses run that films that skill (or a basic hit) every 0.04 s instead of the ultimate.
                fxSkill = null; fxSeq = 0; fxUntil = -1; fxLast = -1;
                if (tag.StartsWith("poses-")) { fxSkill = tag.Substring(6); tag = "poses"; } shot = 0; bossSpawned = false; lootShown = 0;
                foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.name == "Title") UnityEngine.Object.Destroy(c.gameObject);
                var seeds = (parts.Length > 5 ? parts[5] : "12345").Split(',');
                runSeed = ulong.Parse(seeds[Mathf.Min(segment, seeds.Length - 1)]);
                gc = GameController.Launch(cls, stage, runSeed);
                Debug.Log($"[ShotRunner] launched {cls} {stage}");
                // -shotTerrain <roomId>: lay that room's water / ice in the first room, to film it without playing up to it.
                if (parts.Length > 4 && parts[4] != "")
                {
                    var tl = parts[4].Split(','); var tr = BoLike.Data.GameDb.Room(tl[Mathf.Min(segment, tl.Length - 1)]);
                    var w0 = (World)typeof(GameController).GetField("world", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(gc);
                    if (tr != null && w0 != null) { w0.Features = tr.features; Call("BuildTerrain", tr); }
                }
                t0 = now; nextShot = now + 1.2; nextTap = now + 1.0;
                fullRoom = -1; fullForced = false; posed.Clear(); StatReset(); ultSeq = 0; wolfAt = -1; ultPressed = false; if (tag == "full") Time.timeScale = 2.5f;
                if (Pace) { Time.timeScale = 1f; Time.captureDeltaTime = 0.02f; QualitySettings.vSyncCount = 0; Application.targetFrameRate = tag == "pace1x" ? 50 : -1; }
                return;
            }
            double t = now - t0;
            // Story scenes block the stage: press their skip button.
            foreach (var btn in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            {
                var label = btn.GetComponentInChildren<UnityEngine.UI.Text>();
                if (label != null && label.text == "跳過") btn.onClick.Invoke();
            }
            var world = (World)typeof(GameController).GetField("world", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(gc);
            if (Pace) { now = Time.time; if (nextTap > now + 5) nextTap = now; } // game seconds from here on: taps, room timers
            if ((tag == "full" || Pace) && world?.Player != null && FullRun(world, now, t)) return;
            if (world?.Player != null)
            {
                stDmg += Mathf.Max(0, world.Player.maxHp - world.Player.hp); world.Player.hp = world.Player.maxHp; // keep going to the end of the capture
                if (!bossSpawned && tag == "" && t > seconds * 0.55)
                {
                    // Drop the chapter's boss in so its frames get captured without playing the whole stage.
                    bossSpawned = true;
                    string boss = stage.StartsWith("mist") || stage.StartsWith("2") ? "treant" : stage.StartsWith("desert") ? "ruinGuardian" : stage.StartsWith("harbor") ? "dockOctopus" : stage.StartsWith("ice") ? "skeletonKnight" : "jellyKing";
                    foreach (var e in world.Enemies.ToArray()) if (!e.dead) e.TakeHit(new HitInfo { damage = 99999 });
                    world.SpawnEnemy(BoLike.Data.GameDb.Enemy(boss), world.Player.x + 330, world.Player.y);
                }
                // Loot check: break the room's barrels early and drop one gem so the pickups and the counter get captured.
                // -shotTag loot: one of every pickup laid out in front of the hero, who stands still.
                if (tag == "loot" && lootShown == 0 && t > 1.6)
                {
                    lootShown = 1;
                    int k = 0;
                    foreach (LootKind kind in Enum.GetValues(typeof(LootKind)))
                        Call("SpawnPickup", kind, world.Player.x + 110 + 85 * k++, false, kind == LootKind.Gem ? 2 : 0);
                }
                // Timed a moment before a capture so the flying pieces and the gem on the ground are in the picture.
                if (tag == "" && lootShown == 0 && t > 3.0 && nextShot - now < 0.12)
                {
                    lootShown = 1;
                    foreach (var b in world.Breakables.ToArray()) world.BreakNear(b.x, b.y, 1);
                }
                else if (lootShown == 1 && t > 4.5 && nextShot - now < 0.3)
                {
                    lootShown = 2;
                    typeof(GameController).GetMethod("DropGem", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(gc, new object[] { 1, world.Player.x + 200 });
                }
                // Walk right, towards whatever is alive; stop next to it and swing.
                Enemy near = null; float best = 1e9f;
                if (tag != "run") foreach (var e in world.Enemies) if (!e.dead && Mathf.Abs(e.x - world.Player.x) < best) { best = Mathf.Abs(e.x - world.Player.x); near = e; }
                Vector2 move = Vector2.right;
                if (near != null)
                {
                    float dx = near.x - world.Player.x, dy = near.y - world.Player.y;
                    move = new Vector2(Mathf.Abs(dx) > 95 ? Mathf.Sign(dx) : 0, Mathf.Abs(dy) > 14 ? -Mathf.Sign(dy) : 0);
                    // Turn round when the target has got behind: without this the bot swung at the air with its back to it.
                    if ((tag == "full" || Pace) && Mathf.Abs(dx) > 8 && Mathf.Sign(dx) != world.Player.facing) move.x = Mathf.Sign(dx);
                }
                if (tag == "loot") move = Vector2.zero;
                GameInput.MoveOverride = move;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    var st = new KeyboardState();
                    if (move.x > 0) st.Press(UnityEngine.InputSystem.Key.D); if (move.x < 0) st.Press(UnityEngine.InputSystem.Key.A);
                    if (move.y > 0) st.Press(UnityEngine.InputSystem.Key.W); if (move.y < 0) st.Press(UnityEngine.InputSystem.Key.S);
                    InputSystem.QueueStateEvent(kb, st);
                }
                if (now >= nextTap)
                {
                    nextTap = now + (Pace ? 0.14 : tag == "full" ? 0.11 : 0.28);
                    if (Pace)
                    {
                        var pl = world.Player;
                        if (tag != "pacebasic")
                        {
                            // Skill points: learn a new skill first, otherwise raise the lowest one.
                            for (int guard = 0; guard < 8 && pl.prog.skillPoints > 0; guard++)
                            {
                                int pick = -1, low = int.MaxValue;
                                for (int i = 0; i < pl.cls.skills.Count; i++)
                                {
                                    if (GameController.SkillUpBlocker(pl, i) != null) continue;
                                    int lv = GameController.BaseSkillLv(pl, pl.cls.skills[i]);
                                    if (lv < low) { low = lv; pick = i; }
                                }
                                if (pick < 0 || !GameController.SpendSkillPoint(pl, pick)) break;
                            }
                            if (tag == "poses" && near != null && best < 230 && !posed.Contains("ult") && Time.time - stRoomAt > 6f)
                            {
                                // Pose shots: the ultimate is learned and affordable from the start, and goes first.
                                int ui = pl.cls.skills.IndexOf(FighterView.UltSkill(pl.cls));
                                if (fxSkill != null) { ui = pl.cls.skills.FindIndex(k => k.id == fxSkill); if (ui < 0 || ultPressed || near.x < pl.x + 60 || pl.x < 320 || pl.facing < 0) goto noUlt; } // filmed facing right, away from the room's edge
                                if (pl.SkillLv(pl.cls.skills[ui]) <= 0) { pl.prog.skillLv[pl.cls.skills[ui].id] = 1; pl.Recompute(false); }
                                pl.sp = pl.maxSp;
                                if (pl.CooldownLeft(pl.cls.skills[ui]) <= 0 && ui < 4) { GameInput.Press(GameAction.Skill0 + ui); ultPressed = true; }
                                noUlt:;
                            }
                            // Design doc 10 §10.6: the old loop pressed the first learned skill off cooldown and stopped, so a
                            // passive in slot 1 (刺客) or a heal at full HP (祭司) blocked every other skill.
                            if (tag != "poses" && near != null && best < 230)
                                for (int i = 0; i < pl.cls.skills.Count && i < 4; i++)
                                {
                                    var sk = pl.cls.skills[i];
                                    if (pl.SkillLv(sk) <= 0 || sk.type == BoLike.Data.SkillType.Passive || sk.type == BoLike.Data.SkillType.Dash) continue;
                                    if (pl.CooldownLeft(sk) > 0) continue;
                                    if (sk.type == BoLike.Data.SkillType.Buff && pl.buffs.Exists(b => b.id == sk.id)) continue;
                                    if (sk.type == BoLike.Data.SkillType.Heal)
                                    {
                                        bool dark = false;
                                        foreach (var e in world.Enemies) if (!e.dead && e.def.element == BoLike.Data.Element.Dark && Mathf.Abs(e.x - pl.x) < 150) dark = true;
                                        if (!dark) continue;
                                    }
                                    bool shortSp = pl.sp < pl.SkillCost(sk);
                                    if (shortSp) { if (!statShort.Contains(sk.id)) { statShort.Add(sk.id); Bump(statSpShort, sk.id, 1); } continue; }
                                    statShort.Remove(sk.id);
                                    GameInput.Press(GameAction.Skill0 + i); break;
                                }
                        }
                        if (near != null && best < 170) GameInput.Press(GameAction.Attack);
                    }
                    else {
                    int n = (int)(t / 0.28);
                    if (near != null && best < 170) GameInput.Press(n % 23 == 22 ? GameAction.Skill0 : n % 37 == 36 ? GameAction.Skill1 : GameAction.Attack);
                    }
                }
            }
            if (now >= nextShot)
            {
                nextShot = now + (Pace ? 1e9 : tag == "run" ? 0.08 : tag == "full" ? 7.0 : t < 8 ? 0.83 : 1.7); // -shotTag run: a burst, to see the run cycle frame by frame
                Debug.Log($"[ShotRunner] shot {shot} t={t:0.0} x={world?.Player?.x:0} state={world?.Player?.state} dt={Time.deltaTime:0.0000} frame={Time.frameCount}");
                string file = $"{OutDir}/{tag}{cls}_{stage}_{shot++:00}.png";
                if (Application.isBatchMode) CameraShot(file); // no game view in batch mode: world only, without the HUD
                else ScreenCapture.CaptureScreenshot(file);
            }
            if (t > seconds)
            {
                if (tag == "full" || Pace) Debug.Log($"[ShotRunner] FULL TIMEOUT {cls} {stage} after {t:0}s in room {fullRoom + 1}");
                Time.timeScale = 1f; Time.captureDeltaTime = 0f;
                segment++; started = false; resumeAt = EditorApplication.timeSinceStartup + 1.0;
                Bootstrap.ToTitle();
            }
        }
    }
}
