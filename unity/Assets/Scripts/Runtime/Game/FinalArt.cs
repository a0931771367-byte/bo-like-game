using System.Collections.Generic;
using BoLike.Data;
using Newtonsoft.Json;
using UnityEngine;

namespace BoLike.Game
{
    /// <summary>
    /// The art department's final-production art (Resources/Final, written by tools/import_final_art.py).
    /// Everything is looked up through Final/manifest.json, so a class, monster or chapter that has no final art yet
    /// simply returns null here and the caller keeps drawing the beta art.
    /// </summary>
    public static class FinalArt
    {
        public class AnimInfo { public int n; public float ms; public float hold; }
        public class ClassArt { public float refH; public Dictionary<string, AnimInfo> anims; }
        public class EnemyArt
        {
            public List<string> frames; public float refH, refW; public bool facesLeft;
            /// <summary>Ms per walk frame when the art sets its own pace (狼王 110); 0 = the default 125.</summary>
            public float walkMs;
            /// <summary>Batch 16: ms per idle frame, body height as a multiple of the hero's (0 = use the data's spriteH), and
            /// anchors in imported px (right of the pivot, above the feet; for art that faces left, x is negative).</summary>
            public float idleMs, heroRatio; public float[] muzzle, impact;
            [JsonIgnore] public string folder;
            /// <summary>True when the art was made for this monster itself (not borrowed from its base sprite), so the data's tint is not applied.</summary>
            [JsonIgnore] public bool own;
            [JsonIgnore] HashSet<string> set;
            public bool Has(string frame) => (set ??= new HashSet<string>(frames)).Contains(frame);
        }
        public class LayerInfo { public float w, h; }
        public class NumberSheet { public string chars; public float cell_w, cell_h, scale, digit_w, digit_h; public int min_combo; }
        class Manifest
        {
            public Dictionary<string, ClassArt> classes = new();
            public Dictionary<string, EnemyArt> enemies = new();
            public Dictionary<string, Dictionary<string, LayerInfo>> bg = new();
            public Dictionary<string, NumberSheet> numbers = new();
        }

        /// <summary>Height of the hero on screen in game pixels (the beta frames were 132 × 1.08; the final hero is ~16% larger, art batch 1).</summary>
        public const float HeroH = 158f;
        /// <summary>Monsters grow with the hero so the proportions of the data tables hold.</summary>
        public const float EnemyScale = HeroH / (132f * 1.08f);

        static Manifest manifest;
        static readonly Dictionary<string, Sprite> cache = new();
        static readonly Dictionary<string, Texture2D> texCache = new();

        static Manifest M
        {
            get
            {
                if (manifest != null) return manifest;
                var text = Resources.Load<TextAsset>("Final/manifest");
                manifest = text != null ? JsonConvert.DeserializeObject<Manifest>(text.text) : new Manifest();
                manifest.classes ??= new(); manifest.enemies ??= new(); manifest.bg ??= new(); manifest.numbers ??= new();
                return manifest;
            }
        }

        /// <summary>For tests and for the editor after a re-import.</summary>
        public static void Reload() { manifest = null; cache.Clear(); texCache.Clear(); }

        public static bool Any => M.classes.Count > 0 || M.bg.Count > 0;

        public static ClassArt Class(string classId) => M.classes.TryGetValue(classId, out var c) && Sprite($"chars/{classId}/idle_0") != null ? c : null;

        /// <summary>Art for a monster: its own folder first, else its base sprite's (wolfLord → wolf), else null.</summary>
        public static EnemyArt Enemy(EnemyDef def)
        {
            foreach (var id in new[] { def.id, def.SpriteId })
            {
                if (!M.enemies.TryGetValue(id, out var e) || e.frames == null || e.frames.Count == 0) continue;
                if (Sprite($"enemies/{id}/{e.frames[0]}") == null) continue;
                e.folder = id;
                return new EnemyArt { frames = e.frames, refH = e.refH, refW = e.refW, facesLeft = e.facesLeft, walkMs = e.walkMs, idleMs = e.idleMs, heroRatio = e.heroRatio, muzzle = e.muzzle, impact = e.impact, folder = id, own = id == def.id };
            }
            return null;
        }

        public static Dictionary<string, LayerInfo> Background(string bgKey)
        {
            string key = bgKey.Replace("bg_", "");
            if (M.bg.TryGetValue(key, out var l)) return l;
            // A chapter's boss room ("chapter3_boss") shares the chapter's layers until it gets its own.
            int us = key.IndexOf('_');
            return us > 0 && M.bg.TryGetValue(key.Substring(0, us), out l) ? l : null;
        }

        public static string BackgroundFolder(string bgKey)
        {
            string key = bgKey.Replace("bg_", "");
            if (M.bg.ContainsKey(key)) return key;
            int us = key.IndexOf('_');
            return us > 0 ? key.Substring(0, us) : key;
        }

        public static NumberSheet Numbers(string name) => M.numbers.TryGetValue(name, out var n) ? n : null;

        /// <summary>Sprite under Resources/Final, or null (quietly: callers fall back to the beta art).</summary>
        public static Sprite Sprite(string path)
        {
            if (cache.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>("Final/" + path);
            cache[path] = s;
            return s;
        }

        public static Sprite Char(string classId, string anim, int i) => Sprite($"chars/{classId}/{anim}_{i}");
        public static Sprite EnemyFrame(EnemyArt art, string frame) => Sprite($"enemies/{art.folder}/{frame}");
        public static Sprite Fx(string name) => Sprite("fx/" + name);
        public static Sprite Item(string name) => Sprite("items/" + name);
        public static Sprite Ui(string name) => Sprite("ui/" + name);

        static Material additive;
        /// <summary>Additive material for glow textures (slash arcs).</summary>
        public static Material Additive
        {
            get
            {
                if (additive == null)
                {
                    var shader = Shader.Find("BoLike/SpriteAdditive");
                    additive = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
                }
                return additive;
            }
        }

        /// <summary>
        /// A sub-sprite cut from a sheet under Resources/Final (damage digits, combo digits). <paramref name="cell"/> is
        /// in the sheet's own pixels; the pivot is the cell's centre.
        /// </summary>
        public static Sprite Cell(string path, Rect cell)
        {
            string key = $"{path}#{cell.x},{cell.y},{cell.width},{cell.height}";
            if (cache.TryGetValue(key, out var s)) return s;
            var sheet = Sprite(path);
            if (sheet != null)
            {
                var tex = sheet.texture;
                cell.x = Mathf.Clamp(cell.x, 0, tex.width - 1);
                cell.width = Mathf.Min(cell.width, tex.width - cell.x);
                cell.height = Mathf.Min(cell.height, tex.height - cell.y);
                s = UnityEngine.Sprite.Create(tex, cell, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            cache[key] = s;
            return s;
        }
    }
}
