using BoLike.Core;
using BoLike.Sim;
using UnityEngine;

namespace BoLike.Game
{
    /// <summary>Draws a projectile: an arrow shaft or a glowing orb. Destroys itself when the sim marks it done.</summary>
    public class ProjectileView : MonoBehaviour
    {
        Projectile p;
        Transform g;

        public static ProjectileView Create(Projectile p, Transform parent)
        {
            var go = new GameObject("Projectile");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ProjectileView>();
            v.p = p;
            v.Build();
            return v;
        }

        SpriteRenderer Part(Sprite s, float xPx, float yPx, float wPx, float hPx, int color, float alpha, int order, float sx = 1)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(g, false);
            go.transform.localPosition = new Vector3(xPx * Space.Scale, -yPx * Space.Scale, 0);
            float unit = s == SpriteBank.Pixel ? 4f : 64f;
            go.transform.localScale = new Vector3(wPx / unit, hPx / unit, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.color = Colors.Rgb(color, alpha); sr.sortingOrder = order;
            return sr;
        }

        void Build()
        {
            g = new GameObject("G").transform;
            g.SetParent(transform, false);
            int order = Space.Order(p.o.y) + 1;
            if (p.o.arrow)
            {
                Part(SpriteBank.Pixel, -6, 0, 52, 4, 0xd9c7a0, 1, order);
                Part(SpriteBank.Circle, 24, 0, 14, 8, 0xf4f4f4, 1, order + 1);
                Part(SpriteBank.Circle, -30, 0, 12, 12, p.o.color, 1, order);
                Part(SpriteBank.Pixel, -4, 0, 60, 10, p.o.color, 0.18f, order - 1);
            }
            else
            {
                Part(SpriteBank.SoftCircle, -10, 0, 46, 24, p.o.color, 0.35f, order);
                Part(SpriteBank.Circle, 0, 0, 34, 18, p.o.color, 1, order + 1);
                Part(SpriteBank.Circle, 6, 0, 16, 8, 0xffffff, 0.9f, order + 2);
            }
            Sync();
        }

        public void Sync()
        {
            transform.position = Space.ToWorld(p.o.x, p.o.y + p.Bob, p.o.z);
            g.localScale = new Vector3(p.o.dir, 1, 1);
        }

        void LateUpdate()
        {
            if (p.done) { Destroy(gameObject); return; }
            Sync();
        }
    }

    /// <summary>Draws a fire wall: five flickering flame triangles (approximated with stretched soft circles).</summary>
    public class WallView : MonoBehaviour
    {
        Wall w;
        readonly SpriteRenderer[] flames = new SpriteRenderer[5];
        float fadeStart = -1;

        public static WallView Create(Wall w, Transform parent)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<WallView>();
            v.w = w;
            v.Build();
            return v;
        }

        Sprite[] art; SpriteRenderer[] painted;

        void Build()
        {
            transform.position = Space.ToWorld(w.o.x, w.o.y);
            int order = Space.Order(w.o.y);
            // Painted flames (fx/wall_fire_0… or the shared fx/flame_ground_0…): three tongues side by side, looping.
            var list = new System.Collections.Generic.List<Sprite>();
            foreach (var prefix in new[] { "wall_fire", "flame_ground" })
            {
                for (int i = 0; i < 8; i++) { var s = FinalArt.Fx($"{prefix}_{i}"); if (s == null) break; list.Add(s); }
                if (list.Count > 0) break;
            }
            if (list.Count > 0)
            {
                art = list.ToArray();
                painted = new SpriteRenderer[3];
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("Flame");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = order + (i == 1 ? 1 : 0); sr.flipX = i == 2;
                    painted[i] = sr;
                }
                LateUpdate();
                return;
            }
            for (int i = -2; i <= 2; i++)
            {
                var go = new GameObject("Flame");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteBank.SoftCircle;
                sr.color = Colors.Rgb(w.o.color, 0.9f);
                sr.sortingOrder = order + (i == 0 ? 1 : 0);
                float h = 110 + Mathf.Abs(i) * 20;
                go.transform.localPosition = new Vector3(i * 20 * Space.Scale, h / 2 * Space.Scale, 0);
                go.transform.localScale = new Vector3(60 / 64f, h / 64f, 1);
                flames[i + 2] = sr;
            }
        }

        void LateUpdate()
        {
            if (painted != null)
            {
                float a = 1f;
                if (w.done)
                {
                    if (fadeStart < 0) fadeStart = Time.time;
                    a = 1 - (Time.time - fadeStart) / 0.2f;
                    if (a <= 0) { Destroy(gameObject); return; }
                }
                for (int i = 0; i < 3; i++)
                {
                    var s = art[((int)(Time.time / 0.1f) + i) % art.Length]; // each tongue starts on a different frame
                    float hPx = i == 1 ? 158f : 140f, k = hPx * Space.Scale / Mathf.Max(0.01f, s.bounds.size.y);
                    painted[i].sprite = s; painted[i].color = new Color(1, 1, 1, a);
                    painted[i].transform.localScale = new Vector3(k, k, 1);
                    painted[i].transform.localPosition = new Vector3((i - 1) * 34f * Space.Scale - s.bounds.center.x * k * (painted[i].flipX ? -1 : 1), -s.bounds.min.y * k, 0);
                }
                return;
            }
            if (w.done)
            {
                if (fadeStart < 0) fadeStart = Time.time;
                float k = (Time.time - fadeStart) / 0.2f;
                if (k >= 1) { Destroy(gameObject); return; }
                foreach (var f in flames) { var c = f.color; c.a = 0.9f * (1 - k); f.color = c; }
                return;
            }
            for (int i = 0; i < flames.Length; i++)
            {
                float ph = Time.time * (1000f / (180f + (i - 2) * 30f)) * Mathf.PI;
                float h = 110 + Mathf.Abs(i - 2) * 20;
                float sy = Mathf.Lerp(1f, 0.75f, (Mathf.Sin(ph) + 1) / 2);
                flames[i].transform.localScale = new Vector3(60 / 64f, h / 64f * sy, 1);
                flames[i].transform.localPosition = new Vector3((i - 2) * 20 * Space.Scale, h * sy / 2 * Space.Scale, 0);
            }
        }
    }

    /// <summary>A card zone on the ground (S2): a soft ellipse in the zone's colour that breathes and fades out at the end.</summary>
    public class ZoneView : MonoBehaviour
    {
        Zone z;
        SpriteRenderer disc, rim;
        float fadeStart = -1;

        public static ZoneView Create(Zone z, Transform parent)
        {
            var go = new GameObject("Zone");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ZoneView>();
            v.z = z;
            v.Build();
            return v;
        }

        void Build()
        {
            transform.position = Space.ToWorld(z.o.x, z.o.y);
            disc = Make("Disc", SpriteBank.SoftCircle, Colors.Rgb(z.o.color, 0.55f), Space.OrderGround + 2);
            rim = Make("Rim", SpriteBank.Circle, Colors.Rgb(z.o.color, 0.35f), Space.OrderGround + 1);
            Scale(1f);
        }

        SpriteRenderer Make(string name, Sprite sprite, Color c, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = c;
            sr.sortingOrder = order;
            return sr;
        }

        void Scale(float k)
        {
            float d = z.o.radius * 2 * Space.Scale / 0.64f; // SoftCircle/Circle are 64 px wide at 100 px per unit
            float flat = Mathf.Lerp(0.5f, 1f, Space.LaneK); // flatter where the strip is drawn shallow (final backgrounds)
            disc.transform.localScale = new Vector3(d * k, d * 0.62f * k * flat, 1);
            rim.transform.localScale = new Vector3(d * 1.08f * k, d * 0.67f * k * flat, 1);
        }

        void LateUpdate()
        {
            if (z.done)
            {
                if (fadeStart < 0) fadeStart = Time.time;
                float f = (Time.time - fadeStart) / 0.25f;
                if (f >= 1) { Destroy(gameObject); return; }
                foreach (var sr in new[] { disc, rim }) { var c = sr.color; c.a *= 1 - f * 0.2f; sr.color = c; }
                return;
            }
            float breathe = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
            float shrink = z.o.what == "stickyBlob" ? 1f : Mathf.Lerp(1f, 0.85f, z.Progress); // walls and sand settle as they expire
            Scale(breathe * shrink);
        }
    }
}
