using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace BoLike.Systems
{
    /// <summary>One room of a run, for the balance log.</summary>
    [Serializable]
    public class RoomLogEntry
    {
        public string roomId;
        public int waveSet;
        /// <summary>Simulation ms from entering the room to the last enemy dying (0 when the room was not cleared).</summary>
        public int clearMs;
        public int hpAtClear, maxHp;
        public int potionsLeft;
        /// <summary>Run level when the room was cleared (0 when it was not).</summary>
        public int levelAtClear;
        /// <summary>The perk cards offered after this room, in the order shown; the one taken is <see cref="perk"/>.</summary>
        public List<string> offered = new();
        public string perk;
        /// <summary>Room affix id (design doc 08 §2.6), null when none; whether the room had an elite.</summary>
        public string affix;
        public bool elite;
    }

    /// <summary>One run, appended as a line of JSON to runs.jsonl next to the save.</summary>
    [Serializable]
    public class RunLogEntry
    {
        public string at;
        public string build;
        public string device;
        public string classId;
        /// <summary>Chapter gems picked up this run (0–3).</summary>
        public int gems;
        /// <summary>Chapter and stage the run played (S1); older logs have neither.</summary>
        public string chapterId, stageId;
        public string seed;
        /// <summary>win / lose / abandon</summary>
        public string result;
        public int roomsCleared;
        public bool bossKilled;
        /// <summary>Times the run was continued from a snapshot after the app was closed (S5); 0 = played in one go.</summary>
        public int resumes;
        /// <summary>Epic card the boss dropped this run (S2), null when none.</summary>
        public string cardDrop;
        /// <summary>Cards equipped when the run started.</summary>
        public List<string> cardsEquipped = new();
        /// <summary>Talent nodes the class had learned when the run started (S3).</summary>
        public List<string> talents = new();
        public int totalMs;
        public int stardust;
        public int level;
        public List<string> perks = new();
        /// <summary>Skill ids the player spent skill points on, in order (one entry per point).</summary>
        public List<string> skillUps = new();
        public List<RoomLogEntry> rooms = new();
    }

    /// <summary>
    /// Local, append-only log of finished runs for the design team: per-room clear times, HP after each room,
    /// perks taken, and the run outcome. No network; the file sits in Application.persistentDataPath and is
    /// pulled off the device by hand (devicectl copies the app container) or read from the Editor's data folder.
    /// </summary>
    public static class RunLog
    {
        const string FileName = "runs.jsonl";
        public static string PathOnDisk => Path.Combine(Application.persistentDataPath, FileName);

        public static void Append(RunLogEntry e)
        {
            try
            {
                e.at ??= DateTime.UtcNow.ToString("o");
                e.device ??= SystemInfo.deviceModel;
                File.AppendAllText(PathOnDisk, JsonConvert.SerializeObject(e) + "\n");
            }
            catch (Exception ex) { Debug.LogWarning($"RunLog: could not append: {ex.Message}"); }
        }

        /// <summary>Reads every logged run; unreadable lines are skipped.</summary>
        public static List<RunLogEntry> ReadAll(string path = null)
        {
            var list = new List<RunLogEntry>();
            path ??= PathOnDisk;
            if (!File.Exists(path)) return list;
            foreach (var line in File.ReadAllLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try { var e = JsonConvert.DeserializeObject<RunLogEntry>(line); if (e != null) list.Add(e); }
                catch (Exception) { }
            }
            return list;
        }

        public static string FormatMs(int ms) => $"{ms / 60000}:{ms / 1000 % 60:00}";
    }
}
