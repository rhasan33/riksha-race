using System;
using System.Collections.Generic;
using System.Linq;

namespace RikshaRace.Logic
{
    /// <summary>
    /// Places new obstacles ahead of the rickshaw as it travels.
    /// Fairness rule: there is always at least one lane the player can use. Slow vehicles stay
    /// ahead for a while, so a lane holding a vehicle is treated as blocked and new rows never
    /// fill every remaining lane.
    /// </summary>
    public sealed class ObstacleSpawner
    {
        private static readonly (ObstacleKind kind, int weight)[] Weights =
        {
            (ObstacleKind.Bus, 2),
            (ObstacleKind.Cng, 3),
            (ObstacleKind.Rickshaw, 3),
            (ObstacleKind.Cow, 2),
            (ObstacleKind.Pothole, 3),
            (ObstacleKind.Puddle, 2),
            (ObstacleKind.Goat, 2),
            (ObstacleKind.Dog, 1),
            (ObstacleKind.Handcart, 2),
            (ObstacleKind.RubbishPile, 2),
        };

        private static readonly ObstacleKind[] Weighted =
            Weights.SelectMany(w => Enumerable.Repeat(w.kind, w.weight)).ToArray();

        private readonly Random random;
        private readonly int laneCount;

        public ObstacleSpawner(Random random, int laneCount = Tuning.LaneCount)
        {
            this.random = random;
            this.laneCount = laneCount;
        }

        /// <summary>
        /// Distance travelled at which the next row of obstacles appears. The first row comes
        /// almost straight away so there is traffic on screen from the start.
        /// </summary>
        public float NextSpawnDistance { get; private set; } = Tuning.FirstSpawnDistance;

        public IReadOnlyList<Obstacle> Update(float distance, float difficulty, IReadOnlyList<Obstacle> existing)
        {
            if (distance < NextSpawnDistance) return Array.Empty<Obstacle>();
            var d = Math.Max(0f, Math.Min(1f, difficulty));
            NextSpawnDistance = distance + GapFor(d);
            return SpawnRow(d, existing);
        }

        public float GapFor(float difficulty) =>
            Tuning.MaxGap + (Tuning.MinGap - Tuning.MaxGap) * difficulty + NextFloat() * Tuning.GapJitter;

        private IReadOnlyList<Obstacle> SpawnRow(float difficulty, IReadOnlyList<Obstacle> existing)
        {
            var blocked = new HashSet<int>(existing
                .Where(o => o.Spec.IsVehicle && !o.Consumed && o.Front > 0f)
                .Select(o => o.Lane));
            var open = Enumerable.Range(0, laneCount).Where(l => !blocked.Contains(l)).ToList();
            Shuffle(open);

            // Leave at least one lane free across vehicles and this row.
            var maxInRow = open.Count - 1;
            if (maxInRow <= 0) return Array.Empty<Obstacle>();

            var wantTwo = NextFloat() < 0.25f + 0.45f * difficulty;
            var count = wantTwo ? Math.Min(2, maxInRow) : 1;
            return open.Take(count).Select(lane => new Obstacle(PickKind(), lane, Tuning.SpawnAhead)).ToList();
        }

        private ObstacleKind PickKind()
        {
            if (NextFloat() < Tuning.RepairChance) return ObstacleKind.RepairKit;
            return Weighted[random.Next(Weighted.Length)];
        }

        private float NextFloat() => (float)random.NextDouble();

        private void Shuffle(List<int> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
