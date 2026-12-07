using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSkills.Visual
{
    /// <summary>
    /// Builds flat-shaded low-poly meshes from simple shapes. Every triangle gets its own
    /// vertices so faces read as crisp facets. Faces are automatically wound to point away
    /// from the "inside" point you pass, so shapes can't end up inside-out.
    /// </summary>
    public sealed class MeshBuilder
    {
        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly List<int> _tris = new List<int>();
        Matrix4x4 _matrix = Matrix4x4.identity;

        public int VertexCount => _verts.Count;

        public void SetTransform(Vector3 position, Quaternion rotation) => _matrix = Matrix4x4.TRS(position, rotation, Vector3.one);
        public void SetTransform(Vector3 position, Quaternion rotation, Vector3 scale) => _matrix = Matrix4x4.TRS(position, rotation, scale);
        public void ResetTransform() => _matrix = Matrix4x4.identity;

        /// <summary>Adds a triangle facing away from <paramref name="inside"/>.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, PaletteColor color, Vector3 inside)
        {
            a = _matrix.MultiplyPoint3x4(a);
            b = _matrix.MultiplyPoint3x4(b);
            c = _matrix.MultiplyPoint3x4(c);
            inside = _matrix.MultiplyPoint3x4(inside);

            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return;
            Vector3 centroid = (a + b + c) / 3f;
            if (Vector3.Dot(n, centroid - inside) < 0f)
            {
                (b, c) = (c, b);
                n = -n;
            }
            n.Normalize();

            int i = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _normals.Add(n); _normals.Add(n); _normals.Add(n);
            Vector2 uv = Palette.UV(color);
            _uvs.Add(uv); _uvs.Add(uv); _uvs.Add(uv);
            _tris.Add(i); _tris.Add(i + 1); _tris.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, PaletteColor color, Vector3 inside)
        {
            Tri(a, b, c, color, inside);
            Tri(a, c, d, color, inside);
        }

        /// <summary>A flat quad visible from both sides.</summary>
        public void DoubleQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, PaletteColor color)
        {
            Vector3 center = (a + b + c + d) * 0.25f;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized * 0.01f;
            Quad(a, b, c, d, color, center - n);
            Quad(a, b, c, d, color, center + n);
        }

        public void Box(Vector3 center, Vector3 size, PaletteColor color, PaletteColor? top = null, bool bottom = false)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(int x, int y, int z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            PaletteColor topColor = top ?? color;
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), topColor, center);
            if (bottom) Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), color, center);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), color, center);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), color, center);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), color, center);
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), color, center);
        }

        /// <summary>
        /// Cylinder / cone / frustum standing on <paramref name="baseCenter"/>.
        /// Use rTop = 0 for a cone, rBottom = 0 for an upside-down cone.
        /// </summary>
        public void Prism(Vector3 baseCenter, float rBottom, float rTop, float height, int sides,
            PaletteColor side, PaletteColor? top = null, float angleOffset = 0f, bool bottomCap = false)
        {
            Vector3 up = Vector3.up * height;
            Vector3 center = baseCenter + up * 0.5f;
            Vector3 topCenter = baseCenter + up;
            var bottomRing = new Vector3[sides];
            var topRing = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides * 360f + angleOffset) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bottomRing[i] = baseCenter + dir * rBottom;
                topRing[i] = topCenter + dir * rTop;
            }
            PaletteColor topColor = top ?? side;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Quad(bottomRing[i], bottomRing[j], topRing[j], topRing[i], side, center);
                if (rTop > 0.0001f) Tri(topCenter, topRing[i], topRing[j], topColor, center);
                if (bottomCap && rBottom > 0.0001f) Tri(baseCenter, bottomRing[i], bottomRing[j], side, center);
            }
        }

        static readonly Vector3[] IcoVerts = BuildIcoVerts();
        static readonly int[] IcoFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        static Vector3[] BuildIcoVerts()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized;
            return v;
        }

        /// <summary>A lumpy low-poly blob (rocks, bushes, tree canopies, ore).</summary>
        public void Blob(Vector3 center, Vector3 scale, PaletteColor color, int seed, float jitter = 0.25f)
        {
            var rng = new System.Random(seed);
            var pts = new Vector3[IcoVerts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                float k = 1f + ((float)rng.NextDouble() * 2f - 1f) * jitter;
                pts[i] = center + Vector3.Scale(IcoVerts[i] * k, scale);
            }
            for (int f = 0; f < IcoFaces.Length; f += 3)
                Tri(pts[IcoFaces[f]], pts[IcoFaces[f + 1]], pts[IcoFaces[f + 2]], color, center);
        }

        /// <summary>A double-pointed crystal.</summary>
        public void Crystal(Vector3 center, float radius, float height, PaletteColor color, int sides = 5)
        {
            Prism(center, radius, 0f, height * 0.6f, sides, color);
            Prism(center - Vector3.up * height * 0.4f, 0f, radius, height * 0.4f, sides, color);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_verts);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
