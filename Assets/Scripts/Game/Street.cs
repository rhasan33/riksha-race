using System.Collections.Generic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The endless street: road, kerbs, footpaths and a row of Dhaka-style buildings on each
    /// side, built as a ring of segments that leapfrog ahead of the camera.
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
        private const float RoadHalfWidth = LaneWidth * 1.5f + 0.6f;
        private const float FootpathWidth = 3.2f;
        private const float BuildingLine = RoadHalfWidth + FootpathWidth;

        private readonly MaterialLibrary lib;
        private readonly ModelLibrary real;
        private readonly Transform root;
        private readonly System.Random random = new System.Random(2024);
        private readonly List<Transform> segments = new List<Transform>();

        public Street(MaterialLibrary lib, Transform parent, ModelLibrary real = null)
        {
            this.lib = lib;
            this.real = real;
            root = Parts.Group("Street", parent).transform;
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

        public void Reset()
        {
            for (var i = 0; i < segments.Count; i++)
                segments[i].localPosition = new Vector3(0, 0, (i - 2) * SegmentLength);
        }

        private Transform BuildSegment(int index)
        {
            var seg = Parts.Group($"Segment{index}", root).transform;
            const float mid = SegmentLength / 2f;

            // asphalt (a quad lying flat) and lane markings
            Parts.Add(seg, PrimitiveType.Quad, lib.asphalt, new Vector3(0, 0, mid),
                new Vector3(RoadHalfWidth * 2, SegmentLength, 1), new Vector3(90, 0, 0), false);
            for (var lane = 1; lane < 3; lane++)
            {
                var x = (lane - 1.5f) * LaneWidth;
                for (var z = 1f; z < SegmentLength; z += 6f)
                    Parts.Box(seg, lib.laneMarking, new Vector3(x, 0.005f, z + 1.5f), new Vector3(0.14f, 0.01f, 3f), default, false);
            }

            RoadWear(seg, index);
            var kind = Pattern[index % Pattern.Length];

            foreach (var side in new[] { -1f, 1f })
            {
                Parts.Box(seg, lib.laneMarking, new Vector3(side * (RoadHalfWidth - 0.35f), 0.005f, mid), new Vector3(0.12f, 0.01f, SegmentLength), default, false);
                Parts.Box(seg, lib.kerb, new Vector3(side * (RoadHalfWidth + 0.1f), 0.1f, mid), new Vector3(0.25f, 0.2f, SegmentLength));
                Parts.Add(seg, PrimitiveType.Quad, lib.sidewalk, new Vector3(side * (RoadHalfWidth + FootpathWidth / 2), 0.2f, mid),
                    new Vector3(FootpathWidth, SegmentLength, 1), new Vector3(90, 0, 0), false);
                if (kind == Kind.Lake && side > 0)
                {
                    Lakeside(seg);
                    continue;
                }

                Buildings(seg, side);
                StreetFurniture(seg, side);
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
            if (index % 4 == 1)
                for (var x = -RoadHalfWidth + 0.8f; x < RoadHalfWidth - 0.6f; x += 0.9f)
                    Parts.Box(seg, lib.laneMarking, new Vector3(x + 0.25f, 0.006f, 4f), new Vector3(0.5f, 0.01f, 3f), default, false);
        }

        /// <summary>A lake with a railing and flowering trees on the right, city across the water.</summary>
        private void Lakeside(Transform seg)
        {
            const float edge = RoadHalfWidth + FootpathWidth;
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

        private void FlameTree(Transform seg, Vector3 at)
        {
            Parts.Add(seg, PrimitiveType.Cylinder, lib.bark, at + new Vector3(0, 1.8f, 0), new Vector3(0.4f, 1.8f, 0.4f));
            for (var c = 0; c < 7; c++)
            {
                var m = c < 5 ? lib.flameFoliage : lib.foliage;
                Parts.Add(seg, PrimitiveType.Sphere, m,
                    at + new Vector3(Rand(-2f, 2f), 4.2f + Rand(-0.3f, 0.9f), Rand(-2f, 2f)),
                    new Vector3(Rand(2.2f, 3.2f), Rand(1.0f, 1.5f), Rand(2.2f, 3.2f)));
            }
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

        private void Buildings(Transform seg, float side)
        {
            var z = 0f;
            while (z < SegmentLength - 0.5f)
            {
                var width = Mathf.Min(Rand(6f, 11f), SegmentLength - z);
                var depth = Rand(10f, 16f);
                var floors = random.Next(3, 10);
                var height = floors * 3.1f + 0.6f;
                var facade = Parts.Pick(lib.facades, random, lib.white);
                var b = Parts.Group("Building", seg).transform;
                b.localPosition = new Vector3(side * (BuildingLine + depth / 2 + Rand(0f, 0.6f)), 0, z + width / 2);

                Parts.Box(b, facade, new Vector3(0, height / 2, 0), new Vector3(depth, height, width - 0.15f));
                Parts.Box(b, lib.roof, new Vector3(0, height + 0.05f, 0), new Vector3(depth - 0.3f, 0.1f, width - 0.45f));
                // parapet
                Parts.Box(b, facade, new Vector3(-side * (depth / 2 - 0.1f), height + 0.45f, 0), new Vector3(0.2f, 0.9f, width - 0.15f));

                // street-facing windows with sunshades, one row per floor
                var faceX = -side * (depth / 2 + 0.02f);
                for (var f = 1; f < floors; f++)
                {
                    var y = f * 3.1f + 1.3f;
                    for (var wz = -width / 2 + 1.2f; wz < width / 2 - 0.8f; wz += 1.9f)
                    {
                        Parts.Box(b, lib.windowGlass, new Vector3(faceX, y, wz + 0.4f), new Vector3(0.04f, 1.3f, 1.1f), default, false);
                        Parts.Box(b, facade, new Vector3(faceX - side * 0.2f, y + 0.8f, wz + 0.4f), new Vector3(0.4f, 0.06f, 1.3f));
                    }

                    if (random.NextDouble() < 0.35)
                        Parts.Box(b, lib.chrome, new Vector3(faceX - side * 0.5f, y - 0.6f, 0), new Vector3(1.0f, 0.08f, width * 0.5f));
                }

                // shop front: rolling shutter and a bright signboard
                Parts.Box(b, lib.shutter, new Vector3(faceX, 1.3f, 0), new Vector3(0.05f, 2.4f, width - 1f), default, false);
                Parts.Box(b, Parts.Pick(lib.signboards, random, lib.white), new Vector3(faceX - side * 0.15f, 3.0f, 0),
                    new Vector3(0.12f, 0.9f, width - 0.8f));

                // rooftop clutter seen from above
                var tanks = random.Next(1, 3);
                for (var t = 0; t < tanks; t++)
                    Parts.Add(b, PrimitiveType.Cylinder, lib.waterTank,
                        new Vector3(Rand(-depth / 3, depth / 3), height + 0.75f, Rand(-width / 3, width / 3)), new Vector3(1.2f, 0.65f, 1.2f));
                if (random.NextDouble() < 0.6)
                    Parts.Box(b, facade, new Vector3(Rand(-depth / 4, depth / 4), height + 1.2f, Rand(-width / 4, width / 4)), new Vector3(2.5f, 2.4f, 2.5f));
                if (random.NextDouble() < 0.4)
                    Parts.Box(b, lib.brick, new Vector3(0, height + 0.6f, -width / 2 + 0.6f), new Vector3(depth * 0.6f, 1.2f, 0.25f));

                z += width;
            }
        }

        private void StreetFurniture(Transform seg, float side)
        {
            var x = side * (RoadHalfWidth + 0.6f);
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

            // people on the footpath
            if (real != null && real.pedestrians.Length > 0)
            {
                var count = random.Next(1, 4);
                for (var p = 0; p < count; p++)
                {
                    var entry = real.pedestrians[random.Next(real.pedestrians.Length)];
                    if (!entry.IsSet) continue;
                    var person = ModelFitting.Instantiate(entry, seg, Rand(1.55f, 1.8f), "Pedestrian", fitHeight: true);
                    person.transform.localPosition = new Vector3(side * (RoadHalfWidth + Rand(0.6f, FootpathWidth - 0.4f)), 0.2f, Rand(1f, SegmentLength - 1f));
                    person.transform.localRotation = Quaternion.Euler(0, Rand(0f, 360f), 0);
                }
            }

            // trees on some footpaths
            if (random.NextDouble() < 0.6)
            {
                var tz = Rand(9f, 20f);
                var tx = side * (RoadHalfWidth + FootpathWidth * 0.55f);
                var treeEntry = real != null && real.trees.Length > 0 ? real.trees[random.Next(real.trees.Length)] : null;
                if (treeEntry != null && treeEntry.IsSet)
                {
                    var tree = ModelFitting.Instantiate(treeEntry, seg, Rand(6f, 8f), "Tree", fitHeight: true);
                    tree.transform.localPosition = new Vector3(tx, 0.2f, tz);
                    tree.transform.localRotation = Quaternion.Euler(0, Rand(0f, 360f), 0);
                    return;
                }

                Parts.Add(seg, PrimitiveType.Cylinder, lib.bark, new Vector3(tx, 1.6f, tz), new Vector3(0.35f, 1.6f, 0.35f));
                for (var c = 0; c < 4; c++)
                    Parts.Add(seg, PrimitiveType.Sphere, lib.foliage,
                        new Vector3(tx + Rand(-1f, 1f), 4f + Rand(0f, 1.2f), tz + Rand(-1f, 1f)), Vector3.one * Rand(2.2f, 3.4f));
            }
        }
    }
}
