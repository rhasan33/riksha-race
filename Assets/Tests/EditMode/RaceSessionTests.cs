using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class RaceSessionTests
    {
        private static readonly StageDef Short = new StageDef("Short", RoadTheme.Khilgaon, 60f, 0, 0.8f);
        private static readonly StageDef Long = new StageDef("Long", RoadTheme.Khilgaon, 100000f, 0, 0.8f);

        private MemoryStageStore store;

        [SetUp]
        public void SetUp() => store = new MemoryStageStore();

        private RaceSession Make(params StageDef[] stages)
        {
            var progress = new StageProgress(store, stages.Length);
            return new RaceSession(progress, stage => new Race(stage, new Random(5)), stages);
        }

        private static void Go(RaceSession session)
        {
            Assert.IsTrue(session.Start());
            session.Update(Race.CountdownSeconds + 0.1f);
            Assert.AreEqual(RaceFlow.Racing, session.Flow);
        }

        private static List<Sfx> Wreck(RaceSession session)
        {
            var sounds = new List<Sfx>();
            for (var i = 0; i < 3; i++)
            {
                session.Race.World.Place(new Obstacle(ObstacleKind.Bus, session.Race.World.Rickshaw.OccupiedLane, 0.5f));
                sounds.AddRange(session.Update(0.01f).Sounds);
                sounds.AddRange(session.Update(Tuning.InvulnerableAfterHit).Sounds);
            }

            return sounds;
        }

        [Test]
        public void StartsInTheStageMenuWithOnlyTheFirstStageOpen()
        {
            var session = Make(Short, Short, Short);
            Assert.AreEqual(RaceFlow.StageSelect, session.Flow);
            Assert.AreEqual(1, session.Unlocked);
            Assert.IsFalse(session.SelectStage(1), "locked");
            Assert.IsFalse(session.SelectStage(-1));
            Assert.IsFalse(session.SelectStage(3));
            Assert.IsTrue(session.SelectStage(0));
            Assert.IsNull(session.Race);
            Assert.IsTrue(session.Start());
            Assert.AreEqual(RaceFlow.Countdown, session.Flow);
            Assert.AreSame(Short, session.Race.Stage);
        }

        [Test]
        public void TheCountdownLeadsIntoTheRaceWithSounds()
        {
            var session = Make(Short);
            session.Start();
            var first = session.Update(0.1f);
            Assert.AreEqual(RaceFlow.Countdown, session.Flow);
            CollectionAssert.Contains(first.Sounds, Sfx.Tick);
            var go = session.Update(3f);
            Assert.AreEqual(RaceFlow.Racing, session.Flow);
            CollectionAssert.Contains(go.Sounds, Sfx.Go);
        }

        [Test]
        public void SteeringWaitsForTheGoSignal()
        {
            var session = Make(Long);
            session.Start();
            session.Input(PlayerAction.SteerLeft);
            Assert.AreEqual(1, session.Race.World.Rickshaw.Lane);
            session.Update(Race.CountdownSeconds + 0.1f);
            session.Input(PlayerAction.SteerLeft);
            Assert.AreEqual(0, session.Race.World.Rickshaw.Lane);
        }

        [Test]
        public void PausingFreezesTheRaceUntilTheNextTouch()
        {
            var session = Make(Long);
            session.Start();
            session.Pause();
            Assert.AreEqual(RaceFlow.Countdown, session.Flow, "nothing to pause in the countdown");
            session.Update(Race.CountdownSeconds + 0.1f);
            session.Update(1f);
            session.Pause();
            Assert.AreEqual(RaceFlow.Paused, session.Flow);
            var distance = session.Race.World.Distance;
            Assert.IsEmpty(session.Update(2f).Sounds);
            Assert.AreEqual(distance, session.Race.World.Distance);
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(RaceFlow.Racing, session.Flow);
            Assert.IsFalse(session.Race.World.Rickshaw.IsAirborne, "the resuming tap does not jump");
            session.TogglePause();
            Assert.AreEqual(RaceFlow.Paused, session.Flow);
            session.TogglePause();
            Assert.AreEqual(RaceFlow.Racing, session.Flow);
        }

        [Test]
        public void FinishingRecordsStarsAndOpensTheNextStage()
        {
            var session = Make(Short, Short);
            Go(session);
            var frame = session.Update(10f);
            Assert.AreEqual(RaceFlow.Results, session.Flow);
            Assert.IsTrue(session.Won);
            CollectionAssert.Contains(frame.Sounds, Sfx.Finish);
            Assert.GreaterOrEqual(session.BestStars(0), 1);
            Assert.IsTrue(session.UnlockedNextStage);
            Assert.AreEqual(2, session.Unlocked);
            Assert.IsTrue(session.HasNextStage);
        }

        [Test]
        public void AWreckUnlocksNothingAndPlaysTheGameOverSound()
        {
            var session = Make(Long, Short);
            Go(session);
            var sounds = Wreck(session);
            Assert.AreEqual(RaceFlow.Results, session.Flow);
            Assert.IsFalse(session.Won);
            Assert.IsFalse(session.UnlockedNextStage);
            Assert.AreEqual(1, session.Unlocked);
            Assert.AreEqual(0, session.BestStars(0));
            CollectionAssert.Contains(sounds, Sfx.GameOver);
        }

        [Test]
        public void ATapAfterAWinGoesToTheNextStageOnceTheDelayHasPassed()
        {
            var session = Make(Short, Long);
            Go(session);
            session.Update(10f);
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(RaceFlow.Results, session.Flow, "too soon");
            session.Update(RaceSession.ResultsDelay + 0.1f);
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(RaceFlow.Countdown, session.Flow);
            Assert.AreEqual(1, session.SelectedStage);
            Assert.AreSame(Long, session.Race.Stage);
        }

        [Test]
        public void ATapAfterAWreckRunsTheSameStageAgain()
        {
            var session = Make(Long, Short);
            Go(session);
            var first = session.Race;
            Wreck(session);
            session.Update(RaceSession.ResultsDelay + 0.1f);
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(RaceFlow.Countdown, session.Flow);
            Assert.AreEqual(0, session.SelectedStage);
            Assert.AreNotSame(first, session.Race);
        }

        [Test]
        public void WinningTheLastStageRunsItAgain()
        {
            var session = Make(Short);
            Go(session);
            session.Update(10f);
            Assert.IsFalse(session.HasNextStage);
            Assert.IsFalse(session.NextStage());
            session.Update(RaceSession.ResultsDelay + 0.1f);
            session.Input(PlayerAction.Jump);
            Assert.AreEqual(RaceFlow.Countdown, session.Flow);
            Assert.AreEqual(0, session.SelectedStage);
        }

        [Test]
        public void TheMenuOffersNewlyOpenedStagesAndCannotBeEnteredMidRace()
        {
            var session = Make(Short, Short);
            Go(session);
            Assert.IsFalse(session.Start(), "already racing");
            session.BackToMenu();
            Assert.AreEqual(RaceFlow.Racing, session.Flow, "no leaving mid-race");
            session.Update(10f);
            session.BackToMenu();
            Assert.AreEqual(RaceFlow.StageSelect, session.Flow);
            Assert.IsTrue(session.SelectStage(1));
        }

        [Test]
        public void RaceEventsMapToSounds()
        {
            Assert.AreEqual(Sfx.Tick, RaceSession.SoundFor(new RaceEvent(RaceEventType.CountdownTick, 3)));
            Assert.AreEqual(Sfx.Go, RaceSession.SoundFor(new RaceEvent(RaceEventType.Go)));
            Assert.AreEqual(Sfx.Finish, RaceSession.SoundFor(new RaceEvent(RaceEventType.PlayerFinished, 1)));
            Assert.AreEqual(Sfx.Bonus, RaceSession.SoundFor(new RaceEvent(RaceEventType.Overtook, 1)));
            Assert.IsNull(RaceSession.SoundFor(new RaceEvent(RaceEventType.RivalFinished, 0)));
            Assert.IsNull(RaceSession.SoundFor(new RaceEvent(RaceEventType.Overtaken, 2)));
        }
    }
}
