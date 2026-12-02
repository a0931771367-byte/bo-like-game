using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoLike.UI
{
    /// <summary>
    /// Text outline drawn as copies of the glyphs on a circle around them (8, or 12 for a thick ring), all behind the
    /// text and in the same mesh: it moves, scales and fades exactly with the text it belongs to.
    /// </summary>
    public class RingOutline : BaseMeshEffect
    {
        public Color colour = Color.black;
        public float radius = 1f;
        static readonly List<UIVertex> verts = new();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || radius <= 0) return;
            verts.Clear();
            vh.GetUIVertexStream(verts);
            int count = verts.Count;
            int dirs = radius >= 2.5f ? 12 : 8;
            var result = new List<UIVertex>(count * (dirs + 1));
            for (int d = 0; d < dirs; d++)
            {
                float a = d * Mathf.PI * 2f / dirs;
                var off = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
                for (int i = 0; i < count; i++)
                {
                    var v = verts[i];
                    v.position += off;
                    // Squared alpha: the overlapping copies would otherwise stay dark long after the text has faded.
                    float k = v.color.a / 255f;
                    var c = colour; c.a *= k * k;
                    v.color = c;
                    result.Add(v);
                }
            }
            result.AddRange(verts);
            vh.Clear();
            vh.AddUIVertexTriangleStream(result);
        }
    }
}
