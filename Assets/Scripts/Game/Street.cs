using System.Collections.Generic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The endless street, laid out like Shahid Baki Road in Khilgaon: the rickshaw's carriageway
    /// on the left, a planted median with painted kerbs on its right, the oncoming carriageway
    /// beyond, then footpaths, shophouses and tall residential towers on both sides. Built as a
    /// ring of segments that leapfrog ahead of the camera. Like most Dhaka roads it has no lane
    /// lines.
    /// </summary>
    public sealed class Street
    {
        public const float LaneWidth = 3.2f;
        public const float SegmentLength = 24f;
        private const int SegmentCount = 12;

        private enum Kind
        {
            City,
            Flyover,
            Lake,
        }

        /// <summary>
        /// The order segments are built in: mostly city blocks, a stretch of lakeside like
        /// Hatirjheel, and flyovers crossing overhead.
        /// </summary>
        private static readonly Kind[] Pattern =
        {
            Kind.City, Kind.City, Kind.Flyover, Kind.City, Kind.City, Kind.Lake,
            Kind.Lake, Kind.Lake, Kind.City, Kind.Flyover, Kind.City, Kind.City,
        };
        public const float RoadHalfWidth = LaneWidth * 1.5f + 0.6f;
        public const float FootpathWidth = 3.6f;
        public const float MedianWidth = 2.4f;
        public const float FarRoadWidth = 6.6f;

        /// <summary>Distance from the road's centre to the inner edge of the footpath on a side.</summary>
        public static float FootpathInner(float side) =>
            side < 0 ? RoadHalfWidth + 0.2f : RoadHalfWidth + MedianWidth + FarRoadWidth + 0.2f;

        /// <summary>Distance from the road's centre to the shop fronts on a side.</summary>
        public static float BuildingLineFor(float side) => FootpathInner(side) + FootpathWidth;

        private readonly MaterialLibrary lib;
        private readonly ModelLibrary real;
        private readonly Transform root;
        private readonly System.Random random = new System.Random(2024);
        private readonly List<Transform> segments = new List<Transform>();
        private readonly BuildingKit buildings;
        private readonly StreetKit kit;
        private readonly List<float> shopScratch = new List<float>();
        private readonly List<(Transform segment, float side, float z)> shops = new List<(Transform, float, float)>();

        public Street(MaterialLibrary lib, Transform parent, ModelLibrary real = null)
        {
            this.lib = lib;
            this.real = real;
            root = Parts.Group("Street", parent).transform;
            buildings = new BuildingKit(lib, random);
            kit = new StreetKit(lib, random);
            for (var i = 0; i < SegmentCount; i++)
            {
                var seg = BuildSegment(i);
                seg.localPosition = new Vector3(0, 0, (i - 2) * SegmentLength);
                segments.Add(seg);
            }
        }

        /// <summary>World X of the centre of <paramref name="lanePosition"/> (0 = leftmost lane).</summary>
        public static float LaneX(float lanePosition) => (lanePosition - 1f) * LaneWidth;

        /// <summary>Moves segments that fell behind <paramref name="z"/> to the front.</summary>
        public void Follow(float z)
        {
            foreach (var seg in segments)
            {
                if (seg.localPosition.z + SegmentLength < z - 2f * SegmentLength)
                    seg.localPosition += new Vector3(0, 0, SegmentCount * SegmentLength);
            }
        }

        /// <summary>
        /// Adds the shop fronts whose world Z lies between <paramref name="fromZ"/> and
        /// <paramref name="toZ"/> to <paramref name="into"/>, as (side, z) with side -1 = left.
        /// </summary>
        public void ShopsBetween(float fromZ, float toZ, List<Vector2> into)
        {
            foreach (var (segment, side, z) in shops)
            {
                var world = segment.localPosition.z + z;
                if (world >= fromZ && world <= toZ) into.Add(new Vector2(side, world));
            }
        }

        public void Reset()
        {
            for (var i = 0; i < segments.Count; i++)
                segments[i].localPosition = new Vector3(0, 0, (i - 2) * SegmentLength);
        }

        private Transform BuildSegment(int index)
        {
            var seg = Parts.Group($"Segment{index}", root).transform;
            const float mid = SegmentLength / 2f;

            // the rickshaw's carriageway, then the median and the oncoming carriageway on its right
            Parts.Add(seg, PrimitiveType.Quad, lib.asphalt, new Vector3(0, 0, mid),
                new Vector3(RoadHalfWidth * 2, SegmentLength, 1), new Vector3(90, 0, 0), false);
            kit.Median(seg, RoadHalfWidth, RoadHalfWidth + MedianWidth, SegmentLength);
            Parts.Add(seg, PrimitiveType.Quad, lib.asphalt, new Vector3(RoadHalfWidth + MedianWidth + FarRoadWidth / 2, 0, mid),
                new Vector3(FarRoadWidth, SegmentLength, 1), new Vector3(90, 0, 0), false);

            RoadWear(seg, index);
            var kind = Pattern[index % Pattern.Length];

            foreach (var side in new[] { -1f, 1f })
            {
                var inner = FootpathInner(side);
                kit.Kerb(seg, side * (inner - 0.08f), SegmentLength);
                Parts.Add(seg, PrimitiveType.Quad, lib.sidewalk, new Vector3(side * (inner + FootpathWidth / 2), 0.2f, mid),
                    new Vector3(FootpathWidth, SegmentLength, 1), new Vector3(90, 0, 0), false);
                if (kind == Kind.Lake && side > 0)
                {
                    Lakeside(seg);
                    continue;
                }

                shopScratch.Clear();
                buildings.Build(seg, side, BuildingLineFor(side), SegmentLength, shopScratch);
                foreach (var z in shopScratch) shops.Add((seg, side, z));
                // tall residential towers behind the shophouses
                buildings.Towers(seg, side, BuildingLineFor(side) + 16f, SegmentLength);
                StreetFurniture(seg, side);
                if (random.NextDouble() < 0.55)
                    kit.FruitStall(seg, side * (inner + 1.0f), Rand(3f, SegmentLength - 3f), side);
            }

            if (kind == Kind.Flyover) Flyover(seg);

            return seg;
        }

        /// <summary>Patches, tyre grime, manholes and the odd zebra crossing.</summary>
        private void RoadWear(Transform seg, int index)
        {
            // darker grime where wheels run, in each lane
            for (var lane = 0; lane < 3; lane++)
            {
                var x = LaneX(lane);
                foreach (var w in new[] { -0.6f, 0.6f })
                    Parts.Add(seg, PrimitiveType.Quad, lib.asphaltPatch, new Vector3(x + w, 0.002f, SegmentLength / 2),
                        new Vector3(0.45f, SegmentLength, 1), new Vector3(90, 0, 0), false);
            }

            // repaired patches of fresher asphalt
            var patches = random.Next(1, 4);
            for (var i = 0; i < patches; i++)
                Parts.Add(seg, PrimitiveType.Quad, lib.asphaltPatch,
                    new Vector3(Rand(-RoadHalfWidth + 1f, RoadHalfWidth - 1f), 0.003f, Rand(2f, SegmentLength - 2f)),
                    new Vector3(Rand(1f, 3f), Rand(1f, 4f), 1), new Vector3(90, Rand(-10f, 10f), 0), false);

            // manhole cover
            if (random.NextDouble() < 0.6)
                Parts.Add(seg, PrimitiveType.Cylinder, lib.manhole,
                    new Vector3(LaneX(random.Next(3)) + Rand(-0.8f, 0.8f), 0.004f, Rand(2f, SegmentLength - 2f)),
                    new Vector3(0.75f, 0.004f, 0.75f), default, false);

            // zebra crossing every few blocks
            if (index % 6 == 1)
                for (var x = -RoadHalfWidth + 0.8f; x < RoadHalfWidth - 0.6f; x += 0.9f)
                    Parts.Box(seg, lib.laneMarking, new Vector3(x + 0.25f, 0.006f, 4f), new Vector3(0.5f, 0.01f, 3f), default, false);
        }

        /// <summary>A lake with a railing and flowering trees on the right, city across the water.</summary>
        private void Lakeside(Transform seg)
        {
            var edge = FootpathInner(1) + FootpathWidth;
            const float mid = SegmentLength / 2f;
            Parts.Add(seg, PrimitiveType.Quad, lib.lakeWater, new Vector3(edge + 40f, -0.6f, mid),
                new Vector3(80f, SegmentLength, 1), new Vector3(90, 0, 0), false);
            Parts.Box(seg, lib.kerb, new Vector3(edge + 0.2f, -0.2f, mid), new Vector3(0.4f, 0.8f, SegmentLength));
            // railing: top rail and posts
            Parts.Box(seg, lib.railing, new Vector3(edge - 0.1f, 1.0f, mid), new Vector3(0.06f, 0.06f, SegmentLength));
            Parts.Box(seg, lib.railing, new Vector3(edge - 0.1f, 0.6f, mid), new Vector3(0.04f, 0.04f, SegmentLength));
            for (var z = 0.5f; z < SegmentLength; z += 2f)
                Parts.Box(seg, lib.railing, new Vector3(edge - 0.1f, 0.6f, z), new Vector3(0.06f, 0.8f, 0.06f));

            // krishnachura trees along the walkway
            for (var z = 3f; z < SegmentLength; z += Rand(7f, 10f))
                FlameTree(seg, new Vector3(edge - 1.2f, 0.2f, z));

            // tall buildings across the lake, softened by haze
            for (var z = -4f; z < SegmentLength; z += Rand(10f, 16f))
            {
                var h = Rand(25f, 60f);
                var w = Rand(9f, 14f);
                var x = edge + Rand(70f, 90f);
                Parts.Box(seg, Parts.Pick(lib.facades, random, lib.white), new Vector3(x, h / 2 - 0.6f, z), new Vector3(Rand(10f, 16f), h, w));
            }
        }

        /// <summary>
        /// A krishnachura in bloom: a short trunk splitting into spreading limbs under a wide,
        /// flat umbrella of feathery leaves and scarlet flowers, made of alpha-clipped leaf cards.
        /// </summary>
        private void FlameTree(Transform seg, Vector3 at)
        {
            var tree = Parts.Group("FlameTree", seg).transform;
            tree.localPosition = at;
            tree.localRotation = Quaternion.Euler(0, Rand(0f, 360f), 0);
            var trunk = Rand(2.4f, 3.2f);
            Parts.Add(tree, PrimitiveType.Cylinder, lib.bark, new Vector3(0, trunk / 2, 0), new Vector3(0.42f, trunk / 2, 0.42f));
            var limbs = random.Next(3, 6);
            for (var i = 0; i < limbs; i++)
            {
                var yaw = i * 360f / limbs + Rand(-20f, 20f);
                var tilt = Rand(40f, 62f);
                var length = Rand(2.2f, 3.0f);
                var dir = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(tilt, 0, 0) * Vector3.up;
                var start = new Vector3(0, trunk - 0.2f, 0);
                Parts.Add(tree, PrimitiveType.Cylinder, lib.bark, start + dir * length / 2,
                    new Vector3(0.2f, length / 2, 0.2f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }

            var canopy = new MeshBuilder();
            var radius = Rand(3.8f, 4.8f);
            var baseY = trunk + 1.3f;
            for (var i = 0; i < 52; i++)
            {
                var angle = Rand(0f, Mathf.PI * 2f);
                var r = radius * Mathf.Sqrt(Rand(0.03f, 1f));
                var dome = 1f - (r / radius) * (r / radius);
                var center = new Vector3(Mathf.Cos(angle) * r, baseY + dome * 1.5f + Rand(-0.3f, 0.3f), Mathf.Sin(angle) * r);
                var size = Rand(1.9f, 2.7f);
                var q = Quaternion.Euler(Rand(-75f, 75f), Rand(0f, 360f), Rand(-20f, 20f));
                canopy.Face(lib.flameFoliage, center, q * Vector3.right * size, q * Vector3.up * size, 1f, new Rect(0, 0, 1, 1));
            }

            canopy.Build(tree, "Canopy");
        }

        /// <summary>A concrete flyover crossing high over the street on two rows of pillars.</summary>
        private void Flyover(Transform seg)
        {
            const float deckY = 9f;
            const float z = SegmentLength / 2f;
            const float span = 70f;
            Parts.Box(seg, lib.bridge, new Vector3(0, deckY, z), new Vector3(span, 1.4f, 12f), new Vector3(0, 8f, 0));
            Parts.Box(seg, lib.bridge, new Vector3(0, deckY + 1.1f, z - 5.8f), new Vector3(span, 0.9f, 0.4f), new Vector3(0, 8f, 0));
            Parts.Box(seg, lib.bridge, new Vector3(0, deckY + 1.1f, z + 5.8f), new Vector3(span, 0.9f, 0.4f), new Vector3(0, 8f, 0));
            Parts.Box(seg, lib.railing, new Vector3(0, deckY + 0.15f, z), new Vector3(span, 0.3f, 12.2f), new Vector3(0, 8f, 0));
            foreach (var side in new[] { -1f, 1f })
            {
                var px = side * (RoadHalfWidth + 1.6f);
                Parts.Box(seg, lib.bridge, new Vector3(px, deckY / 2, z + side * 0.2f), new Vector3(1.6f, deckY, 2.2f));
                Parts.Box(seg, lib.bridge, new Vector3(px, deckY - 0.9f, z), new Vector3(3.6f, 0.8f, 10f));
            }
        }

        private float Rand(float min, float max) => min + (float)random.NextDouble() * (max - min);

        private void StreetFurniture(Transform seg, float side)
        {
            var x = side * (FootpathInner(side) + 0.5f);
            // electricity pole with a tangle of wires running along the street
            Parts.Add(seg, PrimitiveType.Cylinder, lib.pole, new Vector3(x, 4.5f, 4f), new Vector3(0.22f, 4.5f, 0.22f));
            Parts.Box(seg, lib.pole, new Vector3(x, 8.4f, 4f), new Vector3(1.6f, 0.12f, 0.12f));
            for (var k = 0; k < 4; k++)
            {
                var wire = Parts.Group("Wire", seg).AddComponent<LineRenderer>();
                wire.sharedMaterial = lib.wire;
                wire.widthMultiplier = 0.035f;
                wire.useWorldSpace = false;
                wire.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                const int points = 12;
                wire.positionCount = points;
                var wx = x + (k - 1.5f) * 0.45f;
                for (var p = 0; p < points; p++)
                {
                    var t = p / (points - 1f);
                    var sag = Mathf.Sin(t * Mathf.PI) * (0.8f + k * 0.25f);
                    wire.SetPosition(p, new Vector3(wx, 8.4f - sag, 4f + t * SegmentLength));
                }
            }

            // leafy street trees, and the odd coconut palm
            for (var tz = Rand(2f, 8f); tz < SegmentLength; tz += Rand(9f, 14f))
            {
                var tx = side * (FootpathInner(side) + FootpathWidth * 0.45f);
                var palm = real != null && real.trees.Length > 0 && random.NextDouble() < 0.2 ? real.trees[random.Next(real.trees.Length)] : null;
                if (palm != null && palm.IsSet)
                {
                    var tree = ModelFitting.Instantiate(palm, seg, Rand(6f, 8f), "Tree", fitHeight: true);
                    tree.transform.localPosition = new Vector3(tx, 0.2f, tz);
                    tree.transform.localRotation = Quaternion.Euler(0, Rand(0f, 360f), 0);
                    continue;
                }

                kit.LeafyTree(seg, new Vector3(tx, 0.2f, tz), Rand(7f, 10f));
            }
        }
    }
}
