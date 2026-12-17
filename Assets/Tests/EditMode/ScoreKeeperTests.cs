using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class ScoreKeeperTests
    {
        private ScoreKeeper score;

        [SetUp]
        public void SetUp() => score = new ScoreKeeper();

        [Test]
        public void DistanceEarnsOnePointPerMetreWithoutACombo()
        {
            score.Travel(42.5f, 1f);
            Assert.AreEqual(42, score.Points);
            Assert.AreEqual(1, score.Multiplier);
        }

        [Test]
        public void RiskyMovesBuildAComboThatRaisesTheMultiplier()
        {
            for (var i = 0; i < ScoreKeeper.MovesPerMultiplier - 1; i++)
                Assert.AreEqual(ScoreKeeper.NearMissPoints, score.Award(ScoreKeeper.NearMissPoints));
            Assert.AreEqual(ScoreKeeper.NearMissPoints * 2, score.Award(ScoreKeeper.NearMissPoints));
            Assert.AreEqual(2, score.Multiplier);
            score.Travel(10f, 0.1f);
            Assert.AreEqual(ScoreKeeper.NearMissPoints * 4 + 20, score.Points);
        }

        [Test]
        public void MultiplierIsCapped()
        {
            for (var i = 0; i < 100; i++) score.Award(1);
            Assert.AreEqual(ScoreKeeper.MaxMultiplier, score.Multiplier);
        }

        [Test]
        public void ComboLapsesAfterTheWindow()
        {
            score.Award(ScoreKeeper.JumpPoints);
            score.Travel(1f, ScoreKeeper.ComboWindow - 0.1f);
            Assert.AreEqual(1, score.Combo);
            Assert.Greater(score.ComboTimeLeft, 0f);
            score.Travel(1f, 0.2f);
            Assert.AreEqual(0, score.Combo);
            Assert.AreEqual(0f, score.ComboTimeLeft);
        }

        [Test]
        public void ACleanStretchEarnsABonus()
        {
            Assert.AreEqual(0, score.Travel(ScoreKeeper.CleanRideDistance - 1f, 1f));
            Assert.AreEqual(ScoreKeeper.CleanRidePoints, score.Travel(2f, 0.1f));
            Assert.AreEqual(1f, score.CleanDistance, 1e-3f);
        }

        [Test]
        public void AHitResetsComboAndCleanStretch()
        {
            for (var i = 0; i < 6; i++) score.Award(1);
            score.Travel(100f, 0.1f);
            var before = score.Points;
            score.Hit();
            Assert.AreEqual(0, score.Combo);
            Assert.AreEqual(1, score.Multiplier);
            Assert.AreEqual(0f, score.CleanDistance);
            Assert.AreEqual(before, score.Points, "points already earned are kept");
        }
    }
}
