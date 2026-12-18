using System.Collections.Generic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The people of the street. Walkers stroll both ways along the footpaths and now and then
    /// cross the road far ahead of the rickshaw; shoppers stand at the shop counters, browsing
    /// and chatting. Everyone who falls behind the camera is moved up the street again.
    /// </summary>
    public sealed class Crowd
    {
        private const int WalkerCount = 18;
        private const int ShopperCount = 12;
        private const float Behind = 12f;
        private const float AheadMin = 140f;
        private const float AheadMax = 215f;
        private const float FootpathY = 0.2f;

        private enum State
        {
            Walk,
            Cross,
            Shop,
        }

        private sealed class Person
        {
            public Transform transform;
            public PersonAnimator animator;
            public State state;
            public float side;
            public float x;
            public float z;
            public float direction;
            public float speed;
            public float nextCrossCheck;
            public float crossToX;
        }

        private readonly Street street;
        private readonly System.Random random = new System.Random(77);
        private readonly List<Person> walkers = new List<Person>();
        private readonly List<Person> shoppers = new List<Person>();
        private readonly List<Vector2> shopSpots = new List<Vector2>();
        private readonly HashSet<int> takenShops = new HashSet<int>();
        private bool placed;

        public Crowd(ModelLibrary real, Street street, Transform parent)
        {
            this.street = street;
            if (real == null) return;
            var root = Parts.Group("Crowd", parent).transform;
            var walkerModels = new List<ModelEntry>();
            var shopperModels = new List<ModelEntry>();
            foreach (var e in real.pedestrians)
            {
                if (!e.IsSet || e.clips.Length == 0) continue;
                if (e.WalkClip >= 0) walkerModels.Add(e);
                if (e.IdleClips.Length > 0) shopperModels.Add(e);
            }

            for (var i = 0; i < WalkerCount && walkerModels.Count > 0; i++)
                Add(walkers, walkerModels[i % walkerModels.Count], root, State.Walk);
            for (var i = 0; i < ShopperCount && shopperModels.Count > 0; i++)
                Add(shoppers, shopperModels[i % shopperModels.Count], root, State.Shop);
        }

        private float Rand(float min, float max) => min + (float)random.NextDouble() * (max - min);

        private void Add(List<Person> list, ModelEntry entry, Transform root, State state)
        {
            var holder = ModelFitting.Instantiate(entry, root, Rand(1.55f, 1.78f), "Person", fitHeight: true);
            // ModelFitting puts the rear at z = 0; re-centre so the person turns about their middle
            var bounds = ModelFitting.LocalBounds(holder.transform);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root, false);
            holder.transform.SetParent(pivot, false);
            holder.transform.localPosition = new Vector3(0, 0, -bounds.center.z);
            var animator = PersonAnimator.Attach(holder, entry, random);
            if (animator == null)
            {
                Object.Destroy(pivot.gameObject);
                return;
            }

            list.Add(new Person { transform = pivot, animator = animator, state = state });
        }

        /// <summary>Moves everyone along. <paramref name="riderZ"/> is the rickshaw's distance up the street.</summary>
        public void Update(float riderZ, float riderSpeed, float dt)
        {
            if (!placed)
            {
                foreach (var p in walkers) PlaceWalker(p, riderZ, Rand(-Behind * 0.5f, AheadMax));
                foreach (var p in shoppers) PlaceShopper(p, riderZ, riderZ + 8f, riderZ + AheadMax);
                placed = true;
            }

            foreach (var p in walkers) UpdateWalker(p, riderZ, riderSpeed, dt);
            foreach (var p in shoppers)
                if (p.z < riderZ - Behind)
                    PlaceShopper(p, riderZ, riderZ + AheadMin, riderZ + AheadMax);
        }

        /// <summary>Spreads everyone out again around the start of a new run.</summary>
        public void Reset()
        {
            placed = false;
            takenShops.Clear();
        }

        private void PlaceWalker(Person p, float riderZ, float ahead)
        {
            p.state = State.Walk;
            p.side = random.NextDouble() < 0.5 ? -1f : 1f;
            p.x = p.side * (Street.FootpathInner(p.side) + Rand(0.6f, Street.FootpathWidth - 0.6f));
            p.z = riderZ + ahead;
            p.direction = random.NextDouble() < 0.5 ? -1f : 1f;
            p.speed = p.animator.WalkSpeed * Rand(0.85f, 1.1f);
            p.nextCrossCheck = Rand(2f, 6f);
            p.animator.Walk(p.speed);
            Apply(p, p.direction > 0 ? 0f : 180f, true);
        }

        private void UpdateWalker(Person p, float riderZ, float riderSpeed, float dt)
        {
            if (p.z < riderZ - Behind)
            {
                PlaceWalker(p, riderZ, Rand(AheadMin, AheadMax));
                return;
            }

            if (p.state == State.Cross)
            {
                // hurry if the rickshaw is coming and they are still on the road
                var onRoad = Mathf.Abs(p.x) < Street.RoadHalfWidth + 0.3f;
                var hurry = onRoad && p.z - riderZ < riderSpeed * 3f ? 2.2f : 1.25f;
                var step = p.speed * hurry * dt * Mathf.Sign(p.crossToX - p.x);
                p.animator.Walk(p.speed * hurry);
                if (Mathf.Abs(p.crossToX - p.x) <= Mathf.Abs(step))
                {
                    p.x = p.crossToX;
                    p.side = Mathf.Sign(p.x);
                    p.state = State.Walk;
                    p.animator.Walk(p.speed);
                    Apply(p, p.direction > 0 ? 0f : 180f);
                    return;
                }

                p.x += step;
                Apply(p, step > 0 ? 90f : -90f);
                return;
            }

            p.z += p.direction * p.speed * dt;
            p.nextCrossCheck -= dt;
            if (p.nextCrossCheck <= 0f)
            {
                p.nextCrossCheck = Rand(3f, 8f);
                // only start across if they will be over before the rickshaw arrives
                var crossTime = (Street.FootpathInner(-1f) + Street.FootpathInner(1f) + 2f) / (p.speed * 1.25f);
                var arrival = (p.z - riderZ) / Mathf.Max(riderSpeed, 1f);
                if (random.NextDouble() < 0.35 && arrival > crossTime * 1.3f + 1.5f)
                {
                    p.state = State.Cross;
                    p.crossToX = -p.side * (Street.FootpathInner(-p.side) + Rand(0.5f, 1.4f));
                }
            }

            Apply(p, p.direction > 0 ? 0f : 180f);
        }

        private void PlaceShopper(Person p, float riderZ, float from, float to)
        {
            shopSpots.Clear();
            street.ShopsBetween(from, to, shopSpots);
            p.state = State.Shop;
            Vector2 spot;
            if (shopSpots.Count > 0)
            {
                // prefer a counter nobody is standing at
                var start = random.Next(shopSpots.Count);
                spot = shopSpots[start];
                for (var i = 0; i < shopSpots.Count; i++)
                {
                    var s = shopSpots[(start + i) % shopSpots.Count];
                    if (takenShops.Add(Mathf.RoundToInt(s.y * 10f + s.x)))
                    {
                        spot = s;
                        break;
                    }
                }
            }
            else
            {
                spot = new Vector2(random.NextDouble() < 0.5 ? -1f : 1f, Rand(from, to));
            }

            p.side = spot.x;
            p.x = p.side * (Street.BuildingLineFor(p.side) - Rand(0.55f, 1.0f));
            p.z = spot.y + Rand(-1.6f, 1.6f);
            p.animator.Idle(random.Next(8));
            // face the counter, turned a little as if looking over the goods
            Apply(p, p.side * 90f + Rand(-35f, 35f), true);
        }

        private static void Apply(Person p, float yaw, bool instant = false)
        {
            p.transform.localPosition = new Vector3(p.x, FootpathY, p.z);
            var target = Quaternion.Euler(0, yaw, 0);
            p.transform.localRotation = instant
                ? target
                : Quaternion.RotateTowards(p.transform.localRotation, target, 300f * Time.deltaTime);
        }
    }
}
