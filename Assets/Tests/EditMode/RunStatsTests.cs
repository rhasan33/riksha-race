using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class RunStatsTests
    {
        [Test]
        public void StartsEmpty()
        {
            var stats = new RunStats();
            Assert.AreEqual(0, stats.NearMisses + stats.Jumps + stats.CleanRides + stats.Hits + stats.Repairs);
            Assert.AreEqual(1, stats.BestMultiplier);
        }

        [Test]
        public void CountsEachKindOfEvent()
        {
            var stats = new RunStats();
            stats.Record(GameEvent.NearMiss(ObstacleKind.Bus, 50), 1);
            stats.Record(GameEvent.NearMiss(ObstacleKind.Cng, 50), 1);
            stats.Record(GameEvent.JumpedOver(ObstacleKind.Cow, 75), 2);
            stats.Record(GameEvent.CleanRide(200), 2);
            stats.Record(GameEvent.Hit(ObstacleKind.Bus, 45f), 1);
            stats.Record(GameEvent.Repaired, 1);
            stats.Record(GameEvent.Jumped, 1);
            Assert.AreEqual(2, stats.NearMisses);
            Assert.AreEqual(1, stats.Jumps);
            Assert.AreEqual(1, stats.CleanRides);
            Assert.AreEqual(1, stats.Hits);
            Assert.AreEqual(1, stats.Repairs);
        }

        [Test]
        public void KeepsTheBestMultiplierReached()
        {
            var stats = new RunStats();
            stats.Record(GameEvent.NearMiss(ObstacleKind.Bus, 150), 3);
            stats.Record(GameEvent.Hit(ObstacleKind.Bus, 45f), 1);
            Assert.AreEqual(3, stats.BestMultiplier);
        }
    }
}
