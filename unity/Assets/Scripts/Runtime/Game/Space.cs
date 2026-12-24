using UnityEngine;

namespace BoLike.Game
{
    /// <summary>
    /// Converts between the simulation's Phaser pixel space (x right, y down, z up) and Unity world units.
    /// 100 px = 1 unit; Unity y = -(lane(y) - z) / 100.
    ///
    /// The legacy paintings draw the walkable strip 1:1 (y 450–690). The final art is a side view with a thin grass
    /// band, so stages that use it squeeze the strip on screen (<see cref="SetLane"/>): the simulation still moves
    /// over the full 240 px of depth, only the picture is shallower. Heights (z) are never squeezed.
    /// </summary>
    public static class Space
    {
        public const float Scale = 0.01f;

        /// <summary>Screen y (px) of the strip's far edge, and how much of the strip's depth shows on screen.</summary>
        public static float LaneTop { get; private set; } = Core.Units.GroundTopPx;
        public static float LaneK { get; private set; } = 1f;

        public static void SetLane(float topPx, float k) { LaneTop = topPx; LaneK = k; }
        public static void ResetLane() => SetLane(Core.Units.GroundTopPx, 1f);

        /// <summary>Screen y (px, downwards) of a point standing on the strip at depth <paramref name="py"/>.</summary>
        public static float LaneY(float py) => LaneTop + (py - Core.Units.GroundTopPx) * LaneK;

        public static Vector3 ToWorld(float px, float py, float pz = 0f, float depth = 0f) => new(px * Scale, -(LaneY(py) - pz) * Scale, depth);

        /// <summary>Draw order from the lane y: lower on screen = in front. Leaves room for ±9 offsets per y.</summary>
        public static int Order(float py) => Mathf.RoundToInt(-py * 10f);

        // Renderer.sortingOrder is a 16-bit value (−32768…32767): everything here has to stay inside it.
        public const int OrderGround = -20000;
        public const int OrderSky = -30000;
        /// <summary>Foreground plants of the final backgrounds: over the fighters, under effects and numbers.</summary>
        public const int OrderForeground = 30000;
        public const int OrderFx = 31000;
        public const int OrderFxText = 31100;
        public const int OrderFlash = 32000;
    }
}
