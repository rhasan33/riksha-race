using System;
using System.Linq;
using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class GameWorldTests
    {
        private static GameWorld NewWorld() => new GameWorld(new Random(5));

        [Test]
        public void TravelsForwardAndScoresByDistance()
        {
            var world = NewWorld();
            world.Update(1f);
            Assert.AreEqual(Tuning.StartSpeed, world.Distance, 1e-3f);
            Assert.AreEqual(10, world.Score);
            Assert.AreEqual(10, world.Metres);
        }

        [Test]
        public void SpeedsUpOverTime()
        {
            var world = NewWorld();
            var start = world.CruiseSpeed;
            for (var i = 0; i < 10; i++) world.Update(0.01f);
            Assert.Greater(world.CruiseSpeed, start);
            Assert.Greater(world.Difficulty, 0f);
        }

        [Test]
        public void SpeedAndDifficultyAreCapped()
        {
            var world = NewWorld();
            // One long step: new obstacles spawn far ahead, so nothing is hit.
            world.Update(Tuning.TimeToMaxDifficulty * 2);
            Assert.IsFalse(world.IsOver);
            Assert.AreEqual(1f, world.Difficulty);
            Assert.LessOrEqual(world.CruiseSpeed, Tuning.MaxSpeed);
        }

        [Test]
        public void PlayerActionsAreReportedAsEvents()
        {
            var world = NewWorld();
            world.Perform(PlayerAction.SteerRight);
            world.Perform(PlayerAction.SteerRight); // already at the edge
            world.Perform(PlayerAction.Jump);
            var events = world.Update(0.01f);
            CollectionAssert.AreEqual(new[] { GameEvent.Steered(2), GameEvent.Jumped }, events);
        }

        [Test]
        public void HittingAnObstacleDamagesAndSlowsTheRickshaw()
        {
            var world = NewWorld();
            world.Place(new Obstacle(ObstacleKind.Cng, 1, 0.5f));
            var events = world.Update(0.01f);
            var damage = ObstacleSpec.Of(ObstacleKind.Cng).Damage;
            CollectionAssert.AreEqual(new[] { GameEvent.Hit(ObstacleKind.Cng, damage) }, events);
            Assert.AreEqual(damage, world.Rickshaw.Damage);
            Assert.AreEqual(world.CruiseSpeed * Tuning.HitSlowdownFactor, world.Speed, 1e-4f);
            world.Update(Tuning.HitSlowdownTime);
            Assert.AreEqual(world.CruiseSpeed, world.Speed);
        }

        [Test]
        public void EachObstacleHitsOnlyOnce()
        {
            var world = NewWorld();
            world.Place(new Obstacle(ObstacleKind.Puddle, 1, 0.5f));
            world.Update(0.01f);
            world.Update(Tuning.InvulnerableAfterHit);
            Assert.IsFalse(world.Run(0.1f).Any(e => e.Type == GameEventType.Hit));
            Assert.AreEqual(ObstacleSpec.Of(ObstacleKind.Puddle).Damage, world.Rickshaw.Damage);
        }

        [Test]
        public void JumpingOverAPotholeAvoidsDamage()
        {
            var world = NewWorld();
            world.Place(new Obstacle(ObstacleKind.Pothole, 1, 3f));
            world.Perform(PlayerAction.Jump);
            world.Run(0.5f);
            Assert.AreEqual(0f, world.Rickshaw.Damage);
        }

        [Test]
        public void ChangingLaneAvoidsAnObstacle()
        {
            var world = NewWorld();
            world.Place(new Obstacle(ObstacleKind.Bus, 1, 4f));
            world.Perform(PlayerAction.SteerLeft);
            world.Run(1f);
            Assert.AreEqual(0f, world.Rickshaw.Damage);
        }

        [Test]
        public void RepairKitsReduceDamage()
        {
            var world = NewWorld();
            world.Place(new Obstacle(ObstacleKind.Bus, 1, 0.5f));
            world.Update(0.01f);
            world.Place(new Obstacle(ObstacleKind.RepairKit, 1, 0.5f));
            var events = world.Update(0.01f);
            CollectionAssert.Contains(events, GameEvent.Repaired);
            Assert.AreEqual(ObstacleSpec.Of(ObstacleKind.Bus).Damage - Tuning.RepairAmount, world.Rickshaw.Damage);
        }

        [Test]
        public void GameEndsWhenTheRickshawIsFullyDamaged()
        {
            var world = NewWorld();
            GameEvent last = default;
            for (var i = 0; i < 3; i++)
            {
                world.Place(new Obstacle(ObstacleKind.Bus, 1, 0.5f));
                var events = world.Update(0.01f);
                if (events.Count > 0) last = events[events.Count - 1];
                world.Update(Tuning.InvulnerableAfterHit);
            }

            Assert.IsTrue(world.IsOver);
            Assert.AreEqual(GameEvent.Wrecked, last);
            var distance = world.Distance;
            world.Perform(PlayerAction.Jump);
            Assert.IsEmpty(world.Update(1f), "nothing happens after the game is over");
            Assert.AreEqual(distance, world.Distance);
        }

        [Test]
        public void AnIdlePlayerIsEventuallyWreckedByTraffic()
        {
            var world = NewWorld();
            var events = world.Run(600f);
            Assert.IsTrue(world.IsOver);
            Assert.IsTrue(events.Any(e => e.Type == GameEventType.Hit));
            Assert.Greater(world.Score, 0);
        }

        [Test]
        public void OldObstaclesAreRemovedOncePassed()
        {
            var world = NewWorld();
            var cow = new Obstacle(ObstacleKind.Cow, 0, 1f);
            world.Place(cow);
            world.Run(3f);
            CollectionAssert.DoesNotContain(world.Obstacles, cow);
        }

        private const float Half = Tuning.RickshawLength / 2f;

        /// <summary>An obstacle whose front is just about to pass the rickshaw's rear.</summary>
        private static Obstacle AboutToPass(ObstacleKind kind, int lane) =>
            new Obstacle(kind, lane, -Half - ObstacleSpec.Of(kind).Length + 0.01f);

        [Test]
        public void PassingTrafficInTheNextLaneIsANearMiss()
        {
            var world = NewWorld();
            world.Place(AboutToPass(ObstacleKind.Bus, 0));
            var events = world.Update(0.01f);
            CollectionAssert.Contains(events, GameEvent.NearMiss(ObstacleKind.Bus, ScoreKeeper.NearMissPoints));
            Assert.AreEqual(1, world.Scoring.Combo);
            Assert.IsEmpty(world.Update(0.01f).Where(e => e.Type == GameEventType.NearMiss), "scored once");
        }

        [Test]
        public void TrafficTwoLanesAwayIsNotANearMiss()
        {
            var world = NewWorld();
            world.Perform(PlayerAction.SteerLeft);
            world.Run(1f);
            world.Place(AboutToPass(ObstacleKind.Bus, 2));
            Assert.IsFalse(world.Update(0.01f).Any(e => e.Type == GameEventType.NearMiss));
        }

        [Test]
        public void JumpingOverAHazardScores()
        {
            var world = NewWorld();
            world.Perform(PlayerAction.Jump);
            world.Place(AboutToPass(ObstacleKind.Pothole, 1));
            var events = world.Update(0.01f);
            CollectionAssert.Contains(events, GameEvent.JumpedOver(ObstacleKind.Pothole, ScoreKeeper.JumpPoints));
            Assert.AreEqual(0f, world.Rickshaw.Damage);
        }

        [Test]
        public void NothingScoresWhileRecoveringFromAHit()
        {
            var world = NewWorld();
            world.Place(new Obstacle(ObstacleKind.Cng, 1, 0.5f));
            world.Update(0.01f);
            Assert.IsTrue(world.Rickshaw.IsInvulnerable);
            world.Place(AboutToPass(ObstacleKind.Bus, 0));
            Assert.IsFalse(world.Update(0.01f).Any(e => e.Type == GameEventType.NearMiss));
            Assert.AreEqual(0, world.Scoring.Combo);
        }

        [Test]
        public void RidingCleanEarnsABonus()
        {
            var world = NewWorld();
            // One long step: new obstacles spawn far ahead, so nothing is hit.
            var events = world.Update(30f);
            Assert.IsTrue(events.Any(e => e.Type == GameEventType.CleanRide));
            Assert.Greater(world.Score, world.Metres);
        }
    }
}
