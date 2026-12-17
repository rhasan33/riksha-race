using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class ObstacleSpawnerTests
    {
        private static readonly IReadOnlyList<Obstacle> None = Array.Empty<Obstacle>();

        [Test]
        public void SpawnsTheFirstRowSoonAfterTheStart()
        {
            var spawner = new ObstacleSpawner(new Random(1));
            Assert.IsEmpty(spawner.Update(Tuning.FirstSpawnDistance - 0.1f, 0f, None));
            Assert.IsNotEmpty(spawner.Update(Tuning.FirstSpawnDistance, 0f, None));
        }

        [Test]
        public void SpawnsARowAheadOfTheRickshawAndSchedulesTheNext()
        {
            var spawner = new ObstacleSpawner(new Random(1));
            var row = spawner.Update(Tuning.FirstSpawnDistance, 0f, None);
            Assert.IsNotEmpty(row);
            Assert.IsTrue(row.All(o => o.X == Tuning.SpawnAhead));
            Assert.GreaterOrEqual(spawner.NextSpawnDistance, Tuning.FirstSpawnDistance + Tuning.MaxGap);
        }

        [Test]
        public void GapsShrinkAsDifficultyRises()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var easy = new ObstacleSpawner(new Random(seed)).GapFor(0f);
                var hard = new ObstacleSpawner(new Random(seed)).GapFor(1f);
                Assert.Less(hard, easy);
                Assert.GreaterOrEqual(hard, Tuning.MinGap);
                Assert.LessOrEqual(easy, Tuning.MaxGap + Tuning.GapJitter);
            }
        }

        [Test]
        public void ARowNeverFillsEveryLane()
        {
            var spawner = new ObstacleSpawner(new Random(7));
            var distance = 0f;
            for (var i = 0; i < 2000; i++)
            {
                distance += 5f;
                var row = spawner.Update(distance, 1f, None);
                Assert.Less(row.Count, Tuning.LaneCount);
                Assert.AreEqual(row.Count, row.Select(o => o.Lane).Distinct().Count(), "one obstacle per lane");
            }
        }

        [Test]
        public void LanesHoldingAVehicleStayBlockedAndOneLaneStaysFree()
        {
            var bus = new Obstacle(ObstacleKind.Bus, 0, 30f);
            var spawner = new ObstacleSpawner(new Random(3));
            var distance = 0f;
            for (var i = 0; i < 500; i++)
            {
                distance += 5f;
                var row = spawner.Update(distance, 1f, new[] { bus });
                Assert.IsFalse(row.Any(o => o.Lane == 0));
                Assert.LessOrEqual(row.Count, 1);
            }
        }

        [Test]
        public void SpawnsNothingWhenVehiclesBlockAllButOneLane()
        {
            var existing = new[]
            {
                new Obstacle(ObstacleKind.Bus, 0, 30f),
                new Obstacle(ObstacleKind.Cng, 2, 10f),
            };
            var spawner = new ObstacleSpawner(new Random(3));
            Assert.IsEmpty(spawner.Update(Tuning.MaxGap, 1f, existing));
        }

        [Test]
        public void VehiclesAlreadyPassedDoNotBlock()
        {
            var passed = new Obstacle(ObstacleKind.Bus, 0, -20f);
            var spawner = new ObstacleSpawner(new Random(11));
            var distance = 0f;
            var lanes = new HashSet<int>();
            for (var i = 0; i < 300; i++)
            {
                distance += 5f;
                foreach (var o in spawner.Update(distance, 0.5f, new[] { passed })) lanes.Add(o.Lane);
            }

            CollectionAssert.Contains(lanes, 0);
        }

        [Test]
        public void ProducesAMixOfHazardsAndOccasionalRepairKits()
        {
            var spawner = new ObstacleSpawner(new Random(42));
            var distance = 0f;
            var kinds = new Dictionary<ObstacleKind, int>();
            for (var i = 0; i < 3000; i++)
            {
                distance += 30f;
                foreach (var o in spawner.Update(distance, 0.5f, None))
                    kinds[o.Kind] = kinds.TryGetValue(o.Kind, out var n) ? n + 1 : 1;
            }

            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(ObstacleKind)), kinds.Keys);
            var share = (float)kinds[ObstacleKind.RepairKit] / kinds.Values.Sum();
            Assert.That(share, Is.InRange(0.03f, 0.10f));
        }
    }
}
