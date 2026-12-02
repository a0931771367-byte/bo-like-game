using System;
using System.Collections.Generic;
using BoLike.Core;
using BoLike.Data;

namespace BoLike.Sim
{
    /// <summary>設計文件 09 §9.1: a barrel on the lane. Any player attack breaks it in one hit; it blocks nobody and enemies ignore it.</summary>
    public class Breakable
    {
        public float x, y;
        public const float HalfW = 34f;
        public bool broken;
        /// <summary>Index inside the room (0 or 1), used to look its drop up in the room's plan.</summary>
        public int index;
    }

    public enum LootKind { Heal, Stardust, Sp, Potion, Gem }

    /// <summary>
    /// 設計文件 09 §9: where a room's barrels stand and what each one holds. Everything comes from the run seed and the
    /// room slot, never from the fight, so replaying a room after a resume gives the same barrels and the same drops.
    /// </summary>
    public static class RoomLoot
    {
        public const int BarrelsPerRoom = 2;
        /// <summary>Rooms (first four) whose barrels may hide the gem.</summary>
        public const int GemRooms = 4;
        public const int MaxBarrelPotions = 2;
        public const int MaxGems = 3;
        public const int GemStardust = 5, GemFullStardust = 15;
        public const float HealFraction = 0.08f, SpFraction = 0.15f;
        public const int StardustDrop = 3;
        const float EndMargin = 250f, MinGap = 300f, Jitter = 60f, PoisonClear = 90f + Breakable.HalfW;

        static Rng RngFor(ulong seed, int roomIndex, ulong salt) =>
            new Rng((seed ^ 0x4261727265UL) * 0x9E3779B97F4A7C15UL + (ulong)(roomIndex + 1) * 0xD1B54A32D192ED03UL + salt);

        static bool Blocked(float x, RoomFeatures f, IReadOnlyList<float> poisonXs, float width)
        {
            if (x < EndMargin || x > width - EndMargin) return true;
            if (f != null)
            {
                if (f.water != null) foreach (var s in f.water) if (x >= s.x0 - Breakable.HalfW && x <= s.x1 + Breakable.HalfW) return true;
                if (f.ice != null) foreach (var s in f.ice) if (x >= s.x0 - Breakable.HalfW && x <= s.x1 + Breakable.HalfW) return true;
            }
            if (poisonXs != null) foreach (var px in poisonXs) if (Math.Abs(x - px) < PoisonClear) return true;
            return false;
        }

        /// <summary>
        /// Barrel x positions: 35% and 70% of the room, each ±60 px; a spot in water, on ice, in a poison pool or too
        /// near an end slides to the nearest free ground. Fewer than two come back only when the room has no room for them.
        /// </summary>
        public static List<float> Place(ulong seed, int roomIndex, float width, RoomFeatures features, IReadOnlyList<float> poisonXs)
        {
            var rng = RngFor(seed, roomIndex, 1);
            var xs = new List<float>();
            foreach (float frac in new[] { 0.35f, 0.70f })
            {
                float want = width * frac + rng.Range(-Jitter, Jitter);
                float found = float.NaN;
                for (int step = 0; step <= 80 && float.IsNaN(found); step++)
                {
                    foreach (int sign in new[] { 1, -1 })
                    {
                        float x = want + sign * step * 20f;
                        if (Blocked(x, features, poisonXs, width)) continue;
                        bool near = false;
                        foreach (var o in xs) if (Math.Abs(o - x) < MinGap) near = true;
                        if (near) continue;
                        found = x; break;
                    }
                }
                if (!float.IsNaN(found)) xs.Add(found);
            }
            return xs;
        }

        /// <summary>One roll per barrel: 50% heal orb, 25% stardust, 15% SP orb, 10% red potion.</summary>
        public static LootKind Drop(ulong seed, int roomIndex, int barrel)
        {
            double r = RngFor(seed, roomIndex, 100 + (ulong)barrel).NextDouble();
            return r < 0.50 ? LootKind.Heal : r < 0.75 ? LootKind.Stardust : r < 0.90 ? LootKind.Sp : LootKind.Potion;
        }

        /// <summary>The one barrel among the first four rooms' eight that holds the chapter gem.</summary>
        public static (int room, int barrel) GemBarrel(ulong seed)
        {
            int pick = RngFor(seed, -1, 7).Range(0, GemRooms * BarrelsPerRoom);
            return (pick / BarrelsPerRoom, pick % BarrelsPerRoom);
        }
    }
}
