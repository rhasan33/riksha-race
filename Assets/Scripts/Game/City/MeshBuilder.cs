using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RikshaRace.Game
{
    /// <summary>
    /// Collects boxes, quads and cylinders and bakes them into one mesh per material. Texture
    /// coordinates are in metres (divided by a tile size), so plaster, brick and metal keep their
    /// real scale on walls of any size instead of stretching like a scaled cube does.
    /// </summary>
    public sealed class MeshBuilder
    {
        private sealed class Part
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
        }

        private readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();

        private Part For(Material m)
        {
            if (!parts.TryGetValue(m, out var p)) parts[m] = p = new Part();
            return p;
        }

        /// <summary>
        /// One flat face: <paramref name="center"/>, edges <paramref name="right"/> and
        /// <paramref name="up"/> (full lengths), facing right × up. UVs span <paramref name="uv"/>,
        /// or metres / <paramref name="tile"/> when uv is null.
        /// </summary>
        public void Face(Material m, Vector3 center, Vector3 right, Vector3 up, float tile = 2f, Rect? uv = null, bool twoSided = false)
        {
            if (m == null) return;
            var p = For(m);
            var normal = Vector3.Cross(up, right).normalized;
            var r = uv ?? new Rect(0, 0, right.magnitude / tile, up.magnitude / tile);
            var start = p.vertices.Count;
            p.vertices.Add(center - right * 0.5f - up * 0.5f);
            p.vertices.Add(center + right * 0.5f - up * 0.5f);
            p.vertices.Add(center + right * 0.5f + up * 0.5f);
            p.vertices.Add(center - right * 0.5f + up * 0.5f);
            for (var i = 0; i < 4; i++) p.normals.Add(normal);
            p.uvs.Add(new Vector2(r.xMin, r.yMin));
            p.uvs.Add(new Vector2(r.xMax, r.yMin));
            p.uvs.Add(new Vector2(r.xMax, r.yMax));
            p.uvs.Add(new Vector2(r.xMin, r.yMax));
            p.triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            if (twoSided) Face(m, center, -right, up, tile, uv == null ? (Rect?)null : new Rect(r.xMax, r.yMin, -r.width, r.height));
        }

        /// <summary>An axis-aligned box from <paramref name="min"/> to <paramref name="max"/>, all six faces outward.</summary>
        public void Box(Material m, Vector3 min, Vector3 max, float tile = 2f, bool bottom = false)
        {
            var c = (min + max) * 0.5f;
            var s = max - min;
            var x = new Vector3(s.x, 0, 0);
            var y = new Vector3(0, s.y, 0);
            var z = new Vector3(0, 0, s.z);
            Face(m, c + z * 0.5f, -x, y, tile);  // +Z
            Face(m, c - z * 0.5f, x, y, tile);   // -Z
            Face(m, c + x * 0.5f, z, y, tile);   // +X
            Face(m, c - x * 0.5f, -z, y, tile);  // -X
            Face(m, c + y * 0.5f, x, z, tile);   // top
            if (bottom) Face(m, c - y * 0.5f, x, -z, tile);
        }

        /// <summary>A box given by centre and size, for small parts.</summary>
        public void BoxAt(Material m, Vector3 center, Vector3 size, float tile = 2f, bool bottom = true) =>
            Box(m, center - size * 0.5f, center + size * 0.5f, tile, bottom);

        /// <summary>An upright cylinder with a lid.</summary>
        public void Cylinder(Material m, Vector3 baseCenter, float radius, float height, int sides = 12, float tile = 1f)
        {
            if (m == null) return;
            var p = For(m);
            var circumference = 2f * Mathf.PI * radius;
            var start = p.vertices.Count;
            for (var i = 0; i <= sides; i++)
            {
                var a = i * Mathf.PI * 2f / sides;
                var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var u = circumference * i / sides / tile;
                p.vertices.Add(baseCenter + n * radius);
                p.vertices.Add(baseCenter + n * radius + Vector3.up * height);
                p.normals.Add(n);
                p.normals.Add(n);
                p.uvs.Add(new Vector2(u, 0));
                p.uvs.Add(new Vector2(u, height / tile));
            }

            for (var i = 0; i < sides; i++)
            {
                var a = start + i * 2;
                p.triangles.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
            }

            var top = baseCenter + Vector3.up * height;
            var centerIndex = p.vertices.Count;
            p.vertices.Add(top);
            p.normals.Add(Vector3.up);
            p.uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i <= sides; i++)
            {
                var a = i * Mathf.PI * 2f / sides;
                p.vertices.Add(top + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius);
                p.normals.Add(Vector3.up);
                p.uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }

            for (var i = 0; i < sides; i++)
                p.triangles.AddRange(new[] { centerIndex, centerIndex + i + 2, centerIndex + i + 1 });
        }

        /// <summary>Bakes everything into child objects of <paramref name="parent"/>, one per material.</summary>
        public void Build(Transform parent, string name, bool castShadows = true)
        {
            foreach (var pair in parts)
            {
                var p = pair.Value;
                var mesh = new Mesh { name = $"{name}_{pair.Key.name}" };
                if (p.vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(p.vertices);
                mesh.SetNormals(p.normals);
                mesh.SetUVs(0, p.uvs);
                mesh.SetTriangles(p.triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var go = new GameObject(mesh.name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }

            parts.Clear();
        }
    }
}
