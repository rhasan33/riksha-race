using System.Collections.Generic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The animals of a Dhaka street that are not in the rickshaw's way: goats nibbling along
    /// the footpaths and the median, the odd cow, and street dogs trotting about. Now and then
    /// one wanders across the road, but only when it will be over before the rickshaw arrives.
    /// They leapfrog ahead like the pedestrians do.
    /// </summary>
    public sealed class Herd
    {
        private const float Behind = 12f;
        private const float AheadMin = 120f;
        private const float AheadMax = 200f;

        private enum State { Walk, Graze, Cross }

        private sealed class Beast
        {
            public Animal animal;
            public bool grazes;
            public State state;
            public float x, z, heading, speed, timer, crossToX;
        }

        private readonly List<Beast> beasts = new List<Beast>();
        private readonly System.Random random = new System.Random(77);
        private bool placed;

        public Herd(ModelLibrary real, Transform parent)
        {
            if (real == null) return;
            var root = Parts.Group("Herd", parent).transform;
            Add(real.goat, root, 1.15f, 7, true);
            Add(real.cow, root, 2.3f, 2, false);
            Add(real.dog, root, 0.95f, 3, false);
        }

        private float Rand(float min, float max) => min + (float)random.NextDouble() * (max - min);

        private void Add(ModelEntry entry, Transform root, float length, int count, bool grazes)
        {
            if (entry == null || !entry.IsSet) return;
            for (var i = 0; i < count; i++)
            {
                var animal = Animal.Spawn(entry, root, length * Rand(0.9f, 1.1f), entry.prefab.name, random);
                if (animal == null || animal.animator == null || !animal.animator.CanWalk) return;
                beasts.Add(new Beast { animal = animal, grazes = grazes });
            }
        }

        public void Reset() => placed = false;

        public void Update(float riderZ, float riderSpeed, float dt)
        {
            if (!placed)
            {
                placed = true;
                foreach (var b in beasts) Place(b, riderZ + Rand(10f, AheadMax));
            }

            foreach (var b in beasts)
            {
                if (b.z < riderZ - Behind) Place(b, riderZ + Rand(AheadMin, AheadMax));
                Step(b, riderZ, riderSpeed, dt);
                b.animal.transform.localPosition = new Vector3(b.x, Ground(b.x), b.z);
                b.animal.transform.localRotation = Quaternion.Slerp(b.animal.transform.localRotation,
                    Quaternion.Euler(0, b.heading, 0), 1f - Mathf.Exp(-dt * 4f));
            }
        }

        /// <summary>Footpaths and the median are kerb-high; the roads are at zero.</summary>
        private static float Ground(float x)
        {
            var onLeftPath = x < -Street.FootpathInner(-1f);
            var onMedian = x > Street.RoadHalfWidth && x < Street.RoadHalfWidth + Street.MedianWidth;
            var onRightPath = x > Street.FootpathInner(1f);
            return onLeftPath || onRightPath ? 0.2f : onMedian ? 0.24f : 0f;
        }

        private void Place(Beast b, float z)
        {
            // goats like the median's shrubs; everyone else keeps to the footpaths
            var spot = random.Next(3);
            b.x = spot == 0 ? -(Street.FootpathInner(-1f) + Rand(0.6f, Street.FootpathWidth - 0.8f))
                : spot == 1 && b.grazes ? Street.RoadHalfWidth + Street.MedianWidth / 2f + Rand(-0.4f, 0.4f)
                : Street.FootpathInner(1f) + Rand(0.6f, Street.FootpathWidth - 0.8f);
            b.z = z;
            Wander(b);
        }

        private void Wander(Beast b)
        {
            if (b.grazes && random.NextDouble() < 0.5)
            {
                b.state = State.Graze;
                b.timer = Rand(3f, 8f);
                b.heading = Rand(0f, 360f);
                b.animal.animator.Idle(0);
                return;
            }

            b.state = State.Walk;
            b.timer = Rand(4f, 10f);
            b.heading = random.NextDouble() < 0.5 ? Rand(-20f, 20f) : 180f + Rand(-20f, 20f);
            b.speed = b.animal.animator.WalkSpeed * Rand(0.7f, 1f);
            b.animal.animator.Walk(b.speed);
        }

        private void Step(Beast b, float riderZ, float riderSpeed, float dt)
        {
            if (b.state == State.Cross)
            {
                var step = b.speed * dt * Mathf.Sign(b.crossToX - b.x);
                if (Mathf.Abs(b.crossToX - b.x) <= Mathf.Abs(step))
                {
                    b.x = b.crossToX;
                    Wander(b);
                    return;
                }

                b.x += step;
                return;
            }

            b.timer -= dt;
            if (b.state == State.Walk)
            {
                var dir = Quaternion.Euler(0, b.heading, 0) * Vector3.forward;
                b.z += dir.z * b.speed * dt;
                b.x += dir.x * b.speed * dt * 0.3f;
            }

            if (b.timer > 0f) return;

            // the road between where it is and the far side, crossed only with time to spare
            var target = b.x < 0f ? Street.FootpathInner(1f) + Rand(0.5f, 1.5f) : -(Street.FootpathInner(-1f) + Rand(0.5f, 1.5f));
            var crossSpeed = b.animal.animator.WalkSpeed;
            var crossTime = Mathf.Abs(target - b.x) / crossSpeed;
            var arrival = (b.z - riderZ) / Mathf.Max(riderSpeed, 1f);
            if (random.NextDouble() < 0.3 && arrival > crossTime * 1.2f + 2f)
            {
                b.state = State.Cross;
                b.crossToX = target;
                b.speed = crossSpeed;
                b.heading = target > b.x ? 90f : -90f;
                b.animal.animator.Walk(crossSpeed);
                return;
            }

            Wander(b);
        }
    }
}
