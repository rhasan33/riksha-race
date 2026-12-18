using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class ObstacleTests
    {
        [Test]
        public void ParkedObstaclesApproachAtThePlayersSpeed()
        {
            var pothole = new Obstacle(ObstacleKind.Pothole, 1, 20f);
            pothole.Advance(10f, 0.5f);
            Assert.AreEqual(15f, pothole.X);
        }

        [Test]
        public void SlowerTrafficIsOvertakenAtTheSpeedDifference()
        {
            var bus = new Obstacle(ObstacleKind.Bus, 1, 20f);
            bus.Advance(10f, 1f);
            Assert.AreEqual(16f, bus.X);
        }

        [Test]
        public void OverlapUsesTheRickshawAndObstacleLengths()
        {
            const float half = Tuning.RickshawLength / 2f;
            var length = ObstacleSpec.Of(ObstacleKind.Pothole).Length;
            var pothole = new Obstacle(ObstacleKind.Pothole, 1, half + 0.01f);
            Assert.IsFalse(pothole.OverlapsRickshaw());
            pothole.X = half - 0.01f;
            Assert.IsTrue(pothole.OverlapsRickshaw());
            pothole.X = -half - length + 0.01f;
            Assert.IsTrue(pothole.OverlapsRickshaw());
            pothole.X = -half - length - 0.01f;
            Assert.IsFalse(pothole.OverlapsRickshaw());
        }

        [Test]
        public void CollidesOnlyInTheOccupiedLane()
        {
            var rickshaw = new Rickshaw();
            Assert.IsTrue(new Obstacle(ObstacleKind.Cng, 1, 0f).CollidesWith(rickshaw));
            Assert.IsFalse(new Obstacle(ObstacleKind.Cng, 0, 0f).CollidesWith(rickshaw));
        }

        [Test]
        public void JumpingClearsLowObstaclesButNotVehicles()
        {
            var rickshaw = new Rickshaw();
            rickshaw.Jump();
            rickshaw.Update(0.1f);
            Assert.IsFalse(new Obstacle(ObstacleKind.Pothole, 1, 0f).CollidesWith(rickshaw));
            Assert.IsFalse(new Obstacle(ObstacleKind.Cow, 1, 0f).CollidesWith(rickshaw));
            Assert.IsTrue(new Obstacle(ObstacleKind.Bus, 1, 0f).CollidesWith(rickshaw));
        }

        [Test]
        public void ConsumedObstaclesNeverCollide()
        {
            var obstacle = new Obstacle(ObstacleKind.Bus, 1, 0f) { Consumed = true };
            Assert.IsFalse(obstacle.CollidesWith(new Rickshaw()));
        }

        [Test]
        public void HazardsExcludePickups()
        {
            CollectionAssert.DoesNotContain(ObstacleSpec.Hazards, ObstacleKind.RepairKit);
            foreach (var kind in ObstacleSpec.Hazards) Assert.Greater(ObstacleSpec.Of(kind).Damage, 0f);
            Assert.IsTrue(ObstacleSpec.Of(ObstacleKind.Bus).IsVehicle);
            Assert.IsTrue(ObstacleSpec.Of(ObstacleKind.Rickshaw).IsVehicle);
            Assert.IsFalse(ObstacleSpec.Of(ObstacleKind.Rickshaw).Jumpable);
            Assert.IsFalse(ObstacleSpec.Of(ObstacleKind.Pothole).IsVehicle);
        }

        [TestCase(ObstacleKind.Goat, 12f, 1.2f, 0f, true)]
        [TestCase(ObstacleKind.Dog, 6f, 1f, 0f, true)]
        [TestCase(ObstacleKind.Handcart, 20f, 2.4f, 1.5f, false)]
        [TestCase(ObstacleKind.RubbishPile, 10f, 1.6f, 0f, true)]
        public void StreetObstaclesHaveTheirOwnSizeSpeedAndDamage(ObstacleKind kind, float damage, float length, float ownSpeed, bool jumpable)
        {
            var spec = ObstacleSpec.Of(kind);
            Assert.AreEqual(damage, spec.Damage);
            Assert.AreEqual(length, spec.Length);
            Assert.AreEqual(ownSpeed, spec.OwnSpeed);
            Assert.AreEqual(jumpable, spec.Jumpable);
            Assert.IsFalse(spec.IsPickup);
            CollectionAssert.Contains(ObstacleSpec.Hazards, kind);
        }

        [Test]
        public void OnlyTheHandcartAmongTheNewStreetObstaclesIsAVehicle()
        {
            Assert.IsTrue(ObstacleSpec.Of(ObstacleKind.Handcart).IsVehicle);
            Assert.IsFalse(ObstacleSpec.Of(ObstacleKind.Goat).IsVehicle);
            Assert.IsFalse(ObstacleSpec.Of(ObstacleKind.Dog).IsVehicle);
            Assert.IsFalse(ObstacleSpec.Of(ObstacleKind.RubbishPile).IsVehicle);
        }

        [Test]
        public void AJumpedGoatDoesNoDamageButAHandcartDoes()
        {
            var rickshaw = new Rickshaw();
            rickshaw.Jump();
            rickshaw.Update(0.1f);
            Assert.IsFalse(new Obstacle(ObstacleKind.Goat, 1, 0f).CollidesWith(rickshaw));
            Assert.IsTrue(new Obstacle(ObstacleKind.Handcart, 1, 0f).CollidesWith(rickshaw));
        }
    }
}
