using BoLike.Core;
using UnityEngine;

namespace BoLike.Game
{
    /// <summary>
    /// The stage painting split at bgGroundY: the sky half scrolls at half speed (parallax), the ground strip is
    /// tiled under the fighters and stretched to the walkable area. Port of GameScene.drawBackground().
    /// </summary>
    public class Background : MonoBehaviour
    {
        SpriteRenderer sky, ground;
        float groundY;
        /// <summary>Final-art layers: each one's root and how fast it scrolls against the stage (1 = with the ground).</summary>
        readonly System.Collections.Generic.List<(Transform t, float factor)> layers = new();

        public static Background Create(Transform parent, string bgKey, float groundYPx, float stageWidth, int? tint)
        {
            var go = new GameObject("Background");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Background>();
            b.Build(bgKey, groundYPx, stageWidth, tint);
            return b;
        }

        void Build(string bgKey, float groundYPx, float stageWidth, int? tint)
        {
            var final = FinalArt.Background(bgKey);
            if (final != null && BuildFinal(FinalArt.BackgroundFolder(bgKey), final, stageWidth, tint)) return;
            Space.ResetLane();
            var tex = SpriteBank.Background(bgKey);
            if (tex == null) { Debug.LogWarning($"Background: missing Bg/{bgKey}"); return; }
            groundY = groundYPx;
            float W = Units.ViewWidthPx * 1.5f; // extra so the widest phones never see the edge
            var skySprite = Sprite.Create(tex, new Rect(0, tex.height - groundYPx, tex.width, groundYPx), new Vector2(0, 1), 100f, 0, SpriteMeshType.FullRect);
            var groundSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height - groundYPx), new Vector2(0, 1), 100f, 0, SpriteMeshType.FullRect);

            sky = Make("Sky", skySprite, Space.OrderSky);
            sky.drawMode = SpriteDrawMode.Tiled;
            sky.size = new Vector2((stageWidth / 2f + W) * Space.Scale, groundYPx * Space.Scale);

            // The ground strip is drawn at its native scale (the web version stretched it ~1.6× vertically, which is
            // why grass and dirt looked smeared next to the crisp characters). Anything below the strip is filled with
            // the painting's bottom-row colour so short strips still reach the bottom of tall phone screens.
            ground = Make("Ground", groundSprite, Space.OrderGround);
            ground.drawMode = SpriteDrawMode.Tiled;
            float top = Units.GroundTopPx - 30;
            float gh = Units.ViewHeightPx + 200 - top; // 200 px of slack under the view for safe-area / aspect differences
            float srcH = tex.height - groundYPx;
            ground.size = new Vector2((stageWidth + W) * Space.Scale, srcH * Space.Scale);
            ground.transform.localPosition = new Vector3(0, -top * Space.Scale, 0);
            if (gh > srcH)
            {
                var fill = Make("GroundFill", SpriteBank.Pixel, Space.OrderGround - 1);
                fill.color = BottomRowColour(tex);
                float fillH = gh - srcH + 1;
                fill.transform.localPosition = new Vector3(0, -(top + srcH - 1 + fillH / 2) * Space.Scale, 0); // Pixel's pivot is its centre
                fill.transform.localScale = new Vector3((stageWidth + W) * Space.Scale / PixelSize(), fillH * Space.Scale / PixelSize(), 1);
                if (tint.HasValue) fill.color *= Colors.Rgb(tint.Value);
            }

            if (tint.HasValue) { sky.color = Colors.Rgb(tint.Value); ground.color = Colors.Rgb(tint.Value); }
        }

        // ---------- final-production layers ----------

        /// <summary>Where the fighters' feet go on the final ground painting: screen y of the far edge of the grass
        /// band and how much of the simulated depth (240 px) is shown. The art is a side view with a thin grass band.</summary>
        public const float FinalLaneTop = 566f, FinalLaneK = 0.25f;

        /// <summary>
        /// Five layers from the art department (batch 2 README): sky 0.05, far hills 0.3, near props 0.62, ground 1.0,
        /// foreground plants 1.45 (darkened, over the fighters). Each layer mirror-tiles sideways.
        /// </summary>
        bool BuildFinal(string folder, System.Collections.Generic.Dictionary<string, FinalArt.LayerInfo> info, float stageWidth, int? tint)
        {
            if (!info.ContainsKey("L3_ground") || FinalArt.Sprite($"bg/{folder}/L3_ground") == null) return false;
            Space.SetLane(FinalLaneTop, FinalLaneK);
            Color c = tint.HasValue ? Colors.Rgb(tint.Value) : Color.white;
            // Each chapter's ground painting has its walkable band at a different place: (height on screen, top y).
            float groundH = 496f, groundTop = 490f;
            Color soil = new Color(0.24f, 0.13f, 0.1f);
            switch (folder)
            {
                case "chapter2": groundH = 480f; groundTop = 500f; soil = new Color(0.07f, 0.12f, 0.13f); break;
                case "chapter3_boss":
                case "chapter3": groundH = 620f; groundTop = 538f; soil = new Color(0.3f, 0.16f, 0.08f); break;
                // 船塢: the deck is the top 14% of the painting, the rest is the water under the pier.
                case "chapter4": groundH = 849f; groundTop = 500f; soil = new Color(0.55f, 0.5f, 0.38f); break;
                // 冰洞: ice floor on the top 60%, drawn at 0.7x so the slabs are not wider than the fighters.
                case "chapter5": groundH = 470f; groundTop = 430f; soil = new Color(0.16f, 0.14f, 0.35f); break;
                // 鐵工廠: the grating is the top 3–40% of the painting (seen from above), then the front edge and the pipes below.
                case "chapter6": groundH = 520f; groundTop = 480f; soil = new Color(0.1f, 0.09f, 0.14f); break;
            }
            float H(string name, float cap) => info.TryGetValue(name, out var l) ? Mathf.Min(l.h, cap) : cap;
            float skyH = Units.ViewHeightPx + 30f, midH = H("L1_mid", 470f), nearH = H("L2_near", 470f);
            float fgTopH = H("L4_fg_top", 300f), fgBotH = H("L4_fg_bottom", 420f);
            //            layer        parallax  height on screen, top y (px)                order                 colour
            // Boss room painting (審查 12/2): it does not scroll with the room. The 2560-wide painting (12/24) has the statue
            // at its centre, which sits at the middle of the screen when the camera is at the middle of the room, with 3% of
            // drift for depth; the screen's aspect crops its sides (1778 px wide here, a 19.5:9 view is 1560).
            bool bossRoom = folder == "chapter3_boss";
            if (bossRoom) Layer(folder, info, "L0_sky", 0.03f, skyH, -27f, Space.OrderSky, c, stageWidth, 0.5f);
            else Layer(folder, info, "L0_sky", 0.05f, skyH, -27f, Space.OrderSky, c, stageWidth);
            Layer(folder, info, "L1_mid", 0.3f, midH, groundTop + 60f - midH, Space.OrderSky + 10, c, stageWidth);
            Layer(folder, info, "L2_near", 0.62f, nearH, groundTop + 42f - nearH, Space.OrderSky + 20, c, stageWidth);
            // The boss room floor is 15% darker so the fighters' ground shadows read against it.
            Layer(folder, info, "L3_ground", 1f, groundH, groundTop, Space.OrderGround, bossRoom ? new Color(c.r * 0.85f, c.g * 0.85f, c.b * 0.85f, 1f) : c, stageWidth);
            var dark = new Color(c.r * 0.72f, c.g * 0.72f, c.b * 0.72f, 1f);
            Layer(folder, info, "L4_fg_top", 1.45f, fgTopH, -0.37f * fgTopH, Space.OrderForeground, dark, stageWidth);
            Layer(folder, info, "L4_fg_bottom", 1.45f, fgBotH, Units.ViewHeightPx - 0.31f * fgBotH, Space.OrderForeground, dark, stageWidth);

            // Soil colour under the ground painting for tall screens.
            {
                var fill = Make("GroundFill", SpriteBank.Pixel, Space.OrderGround - 1);
                fill.color = soil * c;
                float top = groundTop + groundH - 2, fillH = 400;
                float w = stageWidth + Units.ViewWidthPx * 1.5f;
                fill.transform.localPosition = new Vector3(stageWidth / 2f * Space.Scale, -(top + fillH / 2) * Space.Scale, 0);
                fill.transform.localScale = new Vector3(w * Space.Scale / PixelSize(), fillH * Space.Scale / PixelSize(), 1);
            }
            return true;
        }

        void Layer(string folder, System.Collections.Generic.Dictionary<string, FinalArt.LayerInfo> info, string name, float factor,
            float heightPx, float topPx, int order, Color colour, float stageWidth, float? centreFrac = null)
        {
            var sprite = FinalArt.Sprite($"bg/{folder}/{name}");
            if (sprite == null || !info.TryGetValue(name, out var li)) return;
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            float h = heightPx, w = li.w * heightPx / li.h;
            // The layer's size in game px comes from the manifest, so the import resolution can change freely.
            float sx = w * Space.Scale / sprite.bounds.size.x, sy = h * Space.Scale / sprite.bounds.size.y;
            float slack = Units.ViewWidthPx * 0.5f; // widest phones + camera shake
            float span = Mathf.Max(0, stageWidth - Units.ViewWidthPx) * factor + Units.ViewWidthPx + slack * 2;
            int n = Mathf.CeilToInt(span / w);
            float y = -topPx * Space.Scale;
            float left = -slack; int first = 0;
            if (centreFrac.HasValue)
            {
                // One picture locked to the room's centre, with a mirrored copy on each side for wide screens.
                // The view is as wide as the screen's shape makes it (4:3 = 960 px, 19.5:9 = 1560), not always 1280.
                var mc = Camera.main;
                float viewW = Units.ViewHeightPx * (mc != null ? mc.aspect : Screen.width / (float)Mathf.Max(1, Screen.height));
                float camMid = Mathf.Max(0, stageWidth - viewW) / 2f;
                left = viewW / 2f + camMid * factor - centreFrac.Value * w;
                first = -1; n = 2;
            }
            for (int i = first; i < n; i++)
            {
                var sr = Make("Tile", sprite, order);
                sr.transform.SetParent(root, false);
                bool flip = (i & 1) == 1; // mirror every other tile so the seams match
                sr.flipX = flip;
                sr.color = colour;
                if (order == Space.OrderForeground) { var fm = FadeMaterialFor(sprite.texture); if (fm != null) sr.sharedMaterial = fm; }
                // 1 px overlap hides hairline seams between tiles
                sr.transform.localPosition = new Vector3((left + (flip ? i + 1 : i) * (w - 1)) * Space.Scale, y, 0);
                sr.transform.localScale = new Vector3(sx, sy, 1);
            }
            layers.Add((root, factor));
        }

        static readonly System.Collections.Generic.Dictionary<Texture, Material> fadeMaterials = new();
        /// <summary>Foreground layers fade out where the HUD and the touch buttons are. One material per painting with
        /// its texture set on the material itself: a shared material showed one layer's picture on the other.</summary>
        static Material FadeMaterialFor(Texture tex)
        {
            if (fadeMaterials.TryGetValue(tex, out var m) && m != null) return m;
            var sh = Resources.Load<Shader>("Shaders/SpriteScreenFade");
            if (sh == null) return null;
            m = new Material(sh) { mainTexture = tex };
            fadeMaterials[tex] = m;
            return m;
        }

        static float PixelSize() => SpriteBank.Pixel.bounds.size.x;

        /// <summary>Average colour of the painting's bottom row. Compressed iOS textures aren't readable, so the
        /// shipped paintings are tabled (measured from the PNGs with tools/bg_bottom_row.py); anything else falls back
        /// to dark soil. The band under the strip has to continue the walkable ground: the old chapter 1/2 values were
        /// taken from earlier paintings (brown soil / dark loam) and drew a "floor" 110 px below where the fighters
        /// actually stand, so the grass read as a wall (罐子 11/3 #2).</summary>
        static Color BottomRowColour(Texture2D tex)
        {
            switch (tex.name)
            {
                case "chapter1": return new Color(0.498f, 0.785f, 0.253f);
                case "chapter2": return new Color(0.379f, 0.581f, 0.385f);
                case "chapter3": return new Color(0.827f, 0.604f, 0.373f);
                case "chapter3_boss": return new Color(0.876f, 0.521f, 0.246f);
            }
            try
            {
                var px = tex.GetPixels(0, 0, tex.width, 1);
                Color sum = Color.black;
                foreach (var c in px) sum += c;
                return sum / Mathf.Max(1, px.Length);
            }
            catch (UnityException) { return new Color(0.26f, 0.18f, 0.12f); }
        }

        SpriteRenderer Make(string name, Sprite s, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Call after the camera moves: the sky layer scrolls at half speed.</summary>
        public void Parallax(float scrollXPx)
        {
            foreach (var (t, f) in layers) t.localPosition = new Vector3(scrollXPx * (1f - f) * Space.Scale, 0, 0);
            if (sky != null) sky.transform.localPosition = new Vector3(scrollXPx * 0.5f * Space.Scale, 0, 0);
        }
    }
}
