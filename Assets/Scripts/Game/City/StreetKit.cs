using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// Pieces of a Dhaka divided road like Shahid Baki Road in Khilgaon: the planted median with
    /// painted kerbs, leafy street trees, and fruit stalls with umbrellas and stacked crates.
    /// Foliage is built from alpha-clipped leaf cards merged into one mesh per tree.
    /// </summary>
    public sealed class StreetKit
    {
        private readonly MaterialLibrary lib;
        private readonly System.Random random;

        public StreetKit(MaterialLibrary lib, System.Random random)
        {
            this.lib = lib;
            this.random = random;
        }

        private float Rand(float min, float max) => min + (float)random.NextDouble() * (max - min);
        private bool Chance(double p) => random.NextDouble() < p;

        /// <summary>A painted yellow-and-black kerb, <paramref name="length"/> long, centred on x.</summary>
        public void Kerb(Transform seg, float x, float length, float height = 0.22f)
        {
            Parts.Box(seg, lib.kerbStriped, new Vector3(x, height / 2, length / 2), new Vector3(0.24f, height, length));
        }

        /// <summary>
        /// The raised median from <paramref name="x0"/> to <paramref name="x1"/>: kerbs both sides,
        /// soil, a clipped hedge of shrubs and now and then a young tree.
        /// </summary>
        public void Median(Transform seg, float x0, float x1, float length)
        {
            Kerb(seg, x0 + 0.12f, length, 0.25f);
            Kerb(seg, x1 - 0.12f, length, 0.25f);
            var mid = (x0 + x1) / 2;
            Parts.Box(seg, lib.soil, new Vector3(mid, 0.12f, length / 2), new Vector3(x1 - x0 - 0.4f, 0.24f, length));

            var hedge = new MeshBuilder();
            for (var z = 0.8f; z < length; z += Rand(1.1f, 1.6f))
            {
                // a gap now and then where the shrubs died back
                if (Chance(0.12)) { z += 1.5f; continue; }
                var size = Rand(0.9f, 1.35f);
                var center = new Vector3(mid + Rand(-0.2f, 0.2f), 0.24f + size * 0.42f, z);
                for (var k = 0; k < 3; k++)
                {
                    var q = Quaternion.Euler(Rand(-15f, 15f), k * 60f + Rand(-15f, 15f), 0);
                    hedge.Face(lib.hedge, center, q * Vector3.right * size, q * Vector3.up * size * 0.85f, 1f, new Rect(0, 0, 1, 1));
                }

                var top = Quaternion.Euler(90f, Rand(0f, 360f), 0);
                hedge.Face(lib.hedge, center + Vector3.up * size * 0.3f, top * Vector3.right * size, top * Vector3.up * size, 1f, new Rect(0, 0, 1, 1));
            }

            hedge.Build(seg, "MedianHedge");
            if (Chance(0.5)) LeafyTree(seg, new Vector3(mid, 0.24f, Rand(4f, length - 4f)), Rand(5.5f, 7f));
        }

        /// <summary>
        /// A broad-leaved street tree: a trunk forking into limbs under a rounded canopy of leaf
        /// cards, lighter on top.
        /// </summary>
        public void LeafyTree(Transform seg, Vector3 at, float height)
        {
            var tree = Parts.Group("Tree", seg).transform;
            tree.localPosition = at;
            tree.localRotation = Quaternion.Euler(0, Rand(0f, 360f), 0);
            var trunk = height * Rand(0.36f, 0.45f);
            Parts.Add(tree, PrimitiveType.Cylinder, lib.bark, new Vector3(0, trunk / 2, 0), new Vector3(0.32f, trunk / 2, 0.32f));
            var limbs = random.Next(3, 5);
            for (var i = 0; i < limbs; i++)
            {
                var dir = Quaternion.Euler(0, i * 360f / limbs + Rand(-25f, 25f), 0) * Quaternion.Euler(Rand(25f, 45f), 0, 0) * Vector3.up;
                var length = height * 0.3f;
                Parts.Add(tree, PrimitiveType.Cylinder, lib.bark, new Vector3(0, trunk - 0.2f, 0) + dir * length / 2,
                    new Vector3(0.16f, length / 2, 0.16f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }

            var canopy = new MeshBuilder();
            var radius = height * Rand(0.32f, 0.4f);
            var centerY = trunk + radius * 0.85f;
            for (var i = 0; i < 44; i++)
            {
                // points spread through an ellipsoid, flatter underneath
                var dir = Random3(out var r);
                var p = new Vector3(dir.x * radius * r, dir.y * radius * 0.75f * r, dir.z * radius * r);
                var size = Rand(1.6f, 2.4f) * height / 7f;
                var q = Quaternion.Euler(Rand(-70f, 70f), Rand(0f, 360f), Rand(-25f, 25f));
                canopy.Face(lib.leaves, new Vector3(0, centerY, 0) + p, q * Vector3.right * size, q * Vector3.up * size, 1f, new Rect(0, 0, 1, 1));
            }

            canopy.Build(tree, "Canopy");
        }

        private Vector3 Random3(out float r)
        {
            Vector3 v;
            do v = new Vector3(Rand(-1f, 1f), Rand(-1f, 1f), Rand(-1f, 1f));
            while (v.sqrMagnitude > 1f || v.sqrMagnitude < 0.01f);
            r = Mathf.Pow(Rand(0.2f, 1f), 0.5f);
            return v.normalized;
        }

        /// <summary>
        /// A fruit seller's pitch on the footpath, facing the road at <paramref name="side"/>:
        /// a trestle table with a heap of oranges, bananas hanging from a frame, stacked plastic
        /// crates and a big umbrella.
        /// </summary>
        public void FruitStall(Transform seg, float x, float z, float side)
        {
            var stall = Parts.Group("FruitStall", seg).transform;
            stall.localPosition = new Vector3(x, 0.2f, z);
            // face the road
            stall.localRotation = Quaternion.Euler(0, side < 0 ? 90f : -90f, 0);

            // table: top and four legs
            Parts.Box(stall, lib.wood, new Vector3(0, 0.78f, 0), new Vector3(1.9f, 0.06f, 0.9f));
            foreach (var lx in new[] { -0.85f, 0.85f })
            foreach (var lz in new[] { -0.38f, 0.38f })
                Parts.Box(stall, lib.wood, new Vector3(lx, 0.39f, lz), new Vector3(0.06f, 0.78f, 0.06f));

            // the heap of oranges: a low mound with the drawn fruit on its slopes
            var heap = Parts.Add(stall, PrimitiveType.Sphere, lib.fruitOranges, new Vector3(0, 0.84f, 0.05f), new Vector3(1.7f, 0.34f, 0.75f));
            heap.name = "Oranges";

            // bananas hanging from a frame at the back
            Parts.Box(stall, lib.wood, new Vector3(-0.9f, 1.35f, -0.42f), new Vector3(0.05f, 1.1f, 0.05f));
            Parts.Box(stall, lib.wood, new Vector3(0.9f, 1.35f, -0.42f), new Vector3(0.05f, 1.1f, 0.05f));
            Parts.Box(stall, lib.wood, new Vector3(0, 1.88f, -0.42f), new Vector3(1.85f, 0.05f, 0.05f));
            var banana = Parts.Add(stall, PrimitiveType.Quad, lib.fruitBananas, new Vector3(0, 1.45f, -0.4f), new Vector3(1.7f, 0.85f, 1f), new Vector3(0, 180f, 0));
            banana.name = "Bananas";
            var bananaBack = Parts.Add(stall, PrimitiveType.Quad, lib.fruitBananas, new Vector3(0, 1.45f, -0.44f), new Vector3(1.7f, 0.85f, 1f));
            bananaBack.name = "Bananas";

            // crates stacked beside the table
            var crateX = Chance(0.5) ? 1.35f : -1.35f;
            var stack = random.Next(2, 4);
            for (var i = 0; i < stack; i++)
            {
                var m = Chance(0.5) ? lib.crateBlue : lib.crateRed;
                Parts.Box(stall, m, new Vector3(crateX + Rand(-0.04f, 0.04f), 0.17f + i * 0.33f, Rand(-0.1f, 0.1f)),
                    new Vector3(0.55f, 0.32f, 0.4f), new Vector3(0, Rand(-6f, 6f), 0));
            }

            // umbrella on a pole
            if (Chance(0.75))
            {
                var pole = new Vector3(Chance(0.5) ? 0.7f : -0.7f, 0, 0.55f);
                Parts.Add(stall, PrimitiveType.Cylinder, lib.chrome, pole + new Vector3(0, 1.2f, 0), new Vector3(0.04f, 1.2f, 0.04f));
                var canopy = Parts.Add(stall, PrimitiveType.Cube, Chance(0.6) ? lib.umbrellaBlue : lib.umbrellaRed, Vector3.zero, Vector3.one);
                canopy.name = "Umbrella";
                canopy.GetComponent<MeshFilter>().sharedMesh = UmbrellaMesh();
                canopy.transform.localPosition = pole + new Vector3(0, 2.15f, 0);
                canopy.transform.localScale = Vector3.one * 1.25f;
            }
        }

        private static Mesh umbrella;

        /// <summary>A shallow eight-panel cone, open underneath (the material is two-sided).</summary>
        private static Mesh UmbrellaMesh()
        {
            if (umbrella != null) return umbrella;
            const int panels = 8;
            var vertices = new Vector3[panels * 3];
            var triangles = new int[panels * 3];
            var uv = new Vector2[panels * 3];
            for (var i = 0; i < panels; i++)
            {
                var a0 = i * Mathf.PI * 2 / panels;
                var a1 = (i + 1) * Mathf.PI * 2 / panels;
                vertices[i * 3] = new Vector3(0, 0.42f, 0);
                vertices[i * 3 + 1] = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                vertices[i * 3 + 2] = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                uv[i * 3] = new Vector2(0.5f, 1);
                uv[i * 3 + 1] = new Vector2(1, 0);
                uv[i * 3 + 2] = new Vector2(0, 0);
                triangles[i * 3] = i * 3;
                triangles[i * 3 + 1] = i * 3 + 1;
                triangles[i * 3 + 2] = i * 3 + 2;
            }

            umbrella = new Mesh { name = "Umbrella", vertices = vertices, triangles = triangles, uv = uv };
            umbrella.RecalculateNormals();
            umbrella.RecalculateBounds();
            return umbrella;
        }
    }
}
