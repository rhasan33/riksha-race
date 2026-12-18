using System.Collections.Generic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// Repaints the downloaded rickshaw in the hand-painted Dhaka style: a red hood with a big
    /// flower and yellow-green borders, a yellow flowered body panel under the seat with a green back, a red
    /// seat and a black frame. The model has no usable texture layout, so the painted parts get
    /// new UVs projected box-wise in the rickshaw's own space: side-facing surfaces show one half
    /// of a texture, the rest (top, or the back panel) the other half.
    /// </summary>
    public static class RickshawPaint
    {
        // the painted meshes are the same for every rickshaw, so each is made once
        private static readonly Dictionary<Mesh, Mesh> Painted = new Dictionary<Mesh, Mesh>();

        public static void Apply(Transform model, Transform body, MaterialLibrary lib)
        {
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var materials = renderer.sharedMaterials;
                var hood = -1;
                var panels = -1;
                for (var i = 0; i < materials.Length; i++)
                {
                    var name = materials[i] != null ? materials[i].name : "";
                    if (name.StartsWith("Material.006")) { materials[i] = lib.rickshawHood; hood = i; }
                    // the curved panel under the seat, and its back
                    else if (name.StartsWith("Material.007")) { materials[i] = lib.rickshawBody; panels = i; }
                    else if (name.StartsWith("Material.003")) materials[i] = lib.rickshawFrame;
                    else if (name == "seat" || name.StartsWith("seat ")) materials[i] = lib.rickshawSeat;
                    else if (name.StartsWith("steel_base")) materials[i] = lib.rickshawFrame;
                }

                renderer.sharedMaterials = materials;
                if (hood < 0 && panels < 0) continue;
                var toBody = body.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                filter.sharedMesh = PaintedMesh(filter.sharedMesh, toBody, hood, panels);
            }
        }

        private static Mesh PaintedMesh(Mesh source, Matrix4x4 toBody, int hood, int panels)
        {
            if (Painted.TryGetValue(source, out var cached) && cached != null) return cached;
            var mesh = Object.Instantiate(source);
            mesh.name = source.name + " (painted)";
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = new List<Vector2>();
            mesh.GetUVs(0, uv);
            if (uv.Count != vertices.Length) uv = new List<Vector2>(new Vector2[vertices.Length]);
            if (hood >= 0) Project(mesh, hood, vertices, normals, toBody, uv, backHalf: false);
            if (panels >= 0) Project(mesh, panels, vertices, normals, toBody, uv, backHalf: true);
            mesh.SetUVs(0, uv);
            Painted[source] = mesh;
            return mesh;
        }

        /// <summary>
        /// Sides (normal across the rickshaw) map to the left half of the texture, seen from the
        /// side: forward along u, up along v. The rest maps to the right half: for the hood its
        /// top, seen from above; for the body, the back panel seen from behind.
        /// </summary>
        private static void Project(Mesh mesh, int submesh, Vector3[] vertices, Vector3[] normals,
            Matrix4x4 toBody, List<Vector2> uv, bool backHalf)
        {
            var indices = mesh.GetIndices(submesh);
            var used = new HashSet<int>(indices);
            var min = Vector3.one * float.MaxValue;
            var max = Vector3.one * float.MinValue;
            foreach (var i in used)
            {
                var p = toBody.MultiplyPoint3x4(vertices[i]);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }

            var size = Vector3.Max(max - min, Vector3.one * 0.001f);
            foreach (var i in used)
            {
                var p = Vector3.Scale(toBody.MultiplyPoint3x4(vertices[i]) - min, new Vector3(1 / size.x, 1 / size.y, 1 / size.z));
                var n = normals.Length > i ? toBody.MultiplyVector(normals[i]).normalized : Vector3.right;
                var side = Mathf.Abs(n.x) >= Mathf.Abs(n.y) && Mathf.Abs(n.x) >= Mathf.Abs(n.z);
                if (side)
                    uv[i] = new Vector2(p.z * 0.5f, p.y);
                else if (backHalf)
                    uv[i] = new Vector2(0.5f + p.x * 0.5f, p.y);
                else
                    uv[i] = new Vector2(0.5f + p.x * 0.5f, p.z);
            }
        }
    }
}
