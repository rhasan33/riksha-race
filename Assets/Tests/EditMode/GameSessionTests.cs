using System;
using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class GameSessionTests
    {
        private MemoryStore store;
        private GameSession session;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryStore();
            var seed = 0;
            session = new GameSession(new HighScore(store), () => new GameWorld(new Random(seed++)));
        }

        private void Wreck()
        {
            for (var i = 0; i < 3; i++)
            {
                session.World.Place(new Obstacle(ObstacleKind.Bus, session.World.Rickshaw.OccupiedLane, 0.5f));
                session.Update(0.01f);
                if (session.Phase == Phase.Playing) session.Update(Tuning.InvulnerableAfterHit);
            }
        }

        [Test]
        public void WaitsOnTheTitleScreenUntilTheFirstTouch()
        {
            Assert.AreEqual(Phase.Ready, session.Phase);
            session.Update(1f);
            Assert.AreEqual(0f, session.World.Distance);
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(Phase.Playing, session.Phase);
            Assert.IsFalse(session.World.Rickshaw.IsAirborne, "the starting tap does not jump");
        }

        [Test]
        public void MapsEventsToSounds()
        {
            session.Input(PlayerAction.Jump);
            session.Input(PlayerAction.SteerRight);
            session.Input(PlayerAction.Jump);
            var frame = session.Update(0.01f);
            CollectionAssert.AreEqual(new[] { Sfx.Bell, Sfx.Jump }, frame.Sounds);
            Assert.AreEqual(Sfx.Crash, GameSession.SoundFor(GameEvent.Hit(ObstacleKind.Cow, 10f)));
            Assert.AreEqual(Sfx.Repair, GameSession.SoundFor(GameEvent.Repaired));
            Assert.AreEqual(Sfx.GameOver, GameSession.SoundFor(GameEvent.Wrecked));
            Assert.AreEqual(Sfx.Bonus, GameSession.SoundFor(GameEvent.NearMiss(ObstacleKind.Bus, 50)));
            Assert.AreEqual(Sfx.Bonus, GameSession.SoundFor(GameEvent.JumpedOver(ObstacleKind.Cow, 75)));
            Assert.AreEqual(Sfx.Bonus, GameSession.SoundFor(GameEvent.CleanRide(200)));
        }

        [Test]
        public void AVehicleAheadInTheSameLaneHonksOnce()
        {
            session.Input(PlayerAction.Jump);
            session.World.Place(new Obstacle(ObstacleKind.Bus, 1, 12f));
            CollectionAssert.Contains(session.Update(0.01f).Sounds, Sfx.Horn);
            CollectionAssert.DoesNotContain(session.Update(0.01f).Sounds, Sfx.Horn);
        }

        [Test]
        public void VehiclesInOtherLanesOrFarAwayDoNotHonk()
        {
            session.Input(PlayerAction.Jump);
            session.World.Place(new Obstacle(ObstacleKind.Cng, 0, 12f));
            session.World.Place(new Obstacle(ObstacleKind.Cng, 1, 40f));
            CollectionAssert.DoesNotContain(session.Update(0.01f).Sounds, Sfx.Horn);
        }

        [Test]
        public void GameOverRecordsANewBestScore()
        {
            session.Input(PlayerAction.Jump);
            session.Update(5f);
            Wreck();
            Assert.AreEqual(Phase.Over, session.Phase);
            Assert.IsTrue(session.IsNewRecord);
            Assert.AreEqual(session.World.Score, store.Value);
            Assert.AreEqual(store.Value, session.Best);
        }

        [Test]
        public void RestartIsIgnoredBrieflyThenStartsAFreshRun()
        {
            session.Input(PlayerAction.Jump);
            Wreck();
            var old = session.World;
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(Phase.Over, session.Phase);
            Assert.AreSame(old, session.World);

            session.Update(GameSession.RestartDelay);
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(Phase.Playing, session.Phase);
            Assert.AreNotSame(old, session.World);
            Assert.AreEqual(0f, session.World.Rickshaw.Damage);
            Assert.IsFalse(session.IsNewRecord);
        }

        [Test]
        public void AWorseScoreIsNotANewRecord()
        {
            store.Value = 1_000_000;
            var s = new GameSession(new HighScore(store), () => new GameWorld(new Random(1)));
            s.Input(PlayerAction.Jump);
            for (var i = 0; i < 3; i++)
            {
                s.World.Place(new Obstacle(ObstacleKind.Bus, 1, 0.5f));
                s.Update(0.01f);
                s.Update(Tuning.InvulnerableAfterHit);
            }

            Assert.AreEqual(Phase.Over, s.Phase);
            Assert.IsFalse(s.IsNewRecord);
            Assert.AreEqual(1_000_000, s.Best);
        }

        [Test]
        public void PausingFreezesTheRunUntilTheNextTouch()
        {
            session.Input(PlayerAction.Jump);
            session.Update(0.5f);
            session.Pause();
            Assert.AreEqual(Phase.Paused, session.Phase);
            var distance = session.World.Distance;
            Assert.IsEmpty(session.Update(1f).Events);
            Assert.AreEqual(distance, session.World.Distance);

            session.Input(PlayerAction.Jump);
            Assert.AreEqual(Phase.Playing, session.Phase);
            Assert.IsFalse(session.World.Rickshaw.IsAirborne, "the resuming tap does not jump");
        }

        [Test]
        public void TogglePauseSwitchesBackAndForthOnlyWhilePlaying()
        {
            session.TogglePause();
            Assert.AreEqual(Phase.Ready, session.Phase, "nothing to pause on the title screen");
            session.Input(PlayerAction.Jump);
            session.TogglePause();
            Assert.AreEqual(Phase.Paused, session.Phase);
            session.TogglePause();
            Assert.AreEqual(Phase.Playing, session.Phase);
            Wreck();
            session.Pause();
            Assert.AreEqual(Phase.Over, session.Phase, "a finished run cannot be paused");
        }
    }
}
