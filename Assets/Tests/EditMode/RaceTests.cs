using System;
using System.Linq;
using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class RaceTests
    {
        private static StageDef Stage(float length, int rivals, float pace) =>
            new StageDef("Test", RoadTheme.Khilgaon, length, rivals, pace);

        private static Race Started(StageDef stage, int seed = 3)
        {
            var race = new Race(stage, new Random(seed));
            race.Update(Race.CountdownSeconds + 0.1f);
            Assert.AreEqual(RacePhase.Racing, race.Phase);
            return race;
        }

        [Test]
        public void CountsDownThreeTwoOneThenGo()
        {
            var race = new Race(Stage(500f, 2, 0.8f), new Random(1));
            Assert.AreEqual(new[] { new RaceEvent(RaceEventType.CountdownTick, 3) }, race.Update(0.1f).ToArray());
            Assert.IsEmpty(race.Update(0.1f), "the same number is announced once");
            Assert.AreEqual(new RaceEvent(RaceEventType.CountdownTick, 2), race.Update(1f).Single());
            Assert.AreEqual(new RaceEvent(RaceEventType.CountdownTick, 1), race.Update(1f).Single());
            Assert.AreEqual(new RaceEvent(RaceEventType.Go), race.Update(1f).Single());
            Assert.AreEqual(RacePhase.Racing, race.Phase);
            Assert.AreEqual(0f, race.CountdownLeft);
        }

        [Test]
        public void NobodyMovesDuringTheCountdown()
        {
            var race = new Race(Stage(500f, 3, 0.9f), new Random(1));
            race.Perform(PlayerAction.SteerLeft);
            race.Update(2f);
            Assert.AreEqual(0f, race.World.Distance);
            Assert.IsTrue(race.Rivals.All(r => r.Distance <= 0f), "rivals start on or behind the line");
            Assert.AreEqual(1, race.World.Rickshaw.Lane, "steering waits for the start");
            Assert.AreEqual(1, race.Position);
        }

        [Test]
        public void RivalsAreSetUpInTheStagesLanes()
        {
            var race = new Race(Stage(500f, 5, 0.9f), new Random(1));
            Assert.AreEqual(5, race.Rivals.Count);
            Assert.IsTrue(race.Rivals.All(r => r.Lane >= 0 && r.Lane < race.World.LaneCount));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, race.Rivals.Select(r => r.Index).ToArray());
        }

        [Test]
        public void NoRivalStartsOnThePlayerOrAnotherRival()
        {
            var race = new Race(Stage(500f, 6, 0.9f), new Random(1));
            var spots = race.Rivals.Select(r => (r.Lane, r.Distance)).ToList();
            Assert.AreEqual(spots.Count, spots.Distinct().Count());
            Assert.IsFalse(race.Rivals.Any(r => r.Lane == race.World.Rickshaw.Lane && r.Distance > -1f));
        }

        [Test]
        public void RivalsFarBehindSpeedUpAndRivalsFarAheadEaseOff()
        {
            Assert.AreEqual(1f, Rival.RubberBand(100f, 100f), 1e-4f);
            Assert.AreEqual(1.18f, Rival.RubberBand(0f, 500f), 1e-4f);
            Assert.AreEqual(0.90f, Rival.RubberBand(500f, 0f), 1e-4f);
            Assert.Greater(Rival.RubberBand(0f, 50f), 1f);
            Assert.Less(Rival.RubberBand(50f, 0f), 1f);
        }

        [Test]
        public void RivalsStayInTheirLanesAndMoveForward()
        {
            var race = Started(Stage(100000f, 4, 0.9f));
            var before = race.Rivals.Select(r => r.Distance).ToArray();
            for (var i = 0; i < 600; i++)
            {
                race.Update(1f / 60f);
                Assert.IsTrue(race.Rivals.All(r => r.Lane >= 0 && r.Lane < race.World.LaneCount));
                if (race.IsOver) break;
            }

            for (var i = 0; i < before.Length; i++) Assert.Greater(race.Rivals[i].Distance, before[i]);
        }

        [Test]
        public void ARapidRivalOvertakesThePlayerAtOnce()
        {
            var race = Started(Stage(100000f, 1, 3f));
            var events = race.Update(1f);
            CollectionAssert.Contains(events, new RaceEvent(RaceEventType.Overtaken, 2));
            Assert.AreEqual(2, race.Position);
        }

        [Test]
        public void ASlowRivalIsLeftBehind()
        {
            var race = Started(Stage(100000f, 1, 0.3f));
            race.Update(2f);
            Assert.AreEqual(1, race.Position);
        }

        [Test]
        public void FinishingFirstWithNoRivalsEarnsStars()
        {
            var race = Started(Stage(60f, 0, 0.8f));
            race.SetPedals(true, false);
            var events = race.Update(10f);
            Assert.AreEqual(RacePhase.Finished, race.Phase);
            Assert.IsTrue(race.IsOver);
            Assert.AreEqual(new RaceEvent(RaceEventType.PlayerFinished, 1), events.Single());
            Assert.AreEqual(1, race.FinishPosition);
            var expected = race.World.Rickshaw.DamageFraction < 0.5f ? 3 : 2;
            Assert.AreEqual(expected, race.Stars);
            Assert.AreEqual(1f, race.Progress);
        }

        [Test]
        public void ARivalCrossingFirstTakesFirstPlace()
        {
            var race = Started(Stage(200f, 1, 3f));
            race.SetPedals(true, false);
            var events = race.Update(7.5f);
            CollectionAssert.Contains(events, new RaceEvent(RaceEventType.RivalFinished, 0));
            Assert.IsFalse(race.IsOver, "the race runs until the player finishes");

            events = race.Update(20f);
            Assert.AreEqual(new RaceEvent(RaceEventType.PlayerFinished, 2), events.Last());
            Assert.AreEqual(2, race.FinishPosition);
            Assert.AreEqual(2, race.Position);
            Assert.GreaterOrEqual(race.Stars, 1);
            Assert.LessOrEqual(race.Stars, 2);
        }

        [Test]
        public void PositionIsFixedOnceTheRaceIsOver()
        {
            var race = Started(Stage(60f, 1, 3f));
            race.SetPedals(true, false);
            race.Update(10f);
            var position = race.Position;
            race.Update(30f);
            Assert.AreEqual(position, race.Position);
            Assert.IsEmpty(race.Update(1f), "a finished race does nothing more");
        }

        [Test]
        public void LastPlaceStillEarnsOneStar()
        {
            var race = Started(Stage(300f, 4, 3f));
            race.SetPedals(true, false);
            race.Update(11f);
            race.Update(40f);
            Assert.AreEqual(RacePhase.Finished, race.Phase);
            Assert.AreEqual(5, race.FinishPosition);
            Assert.AreEqual(1, race.Stars);
        }

        [Test]
        public void AWreckedRickshawEndsTheRaceWithNoStars()
        {
            var race = Started(Stage(100000f, 2, 0.8f));
            for (var i = 0; i < 3; i++)
            {
                race.World.Place(new Obstacle(ObstacleKind.Bus, race.World.Rickshaw.OccupiedLane, 0.5f));
                race.Update(0.01f);
                race.Update(Tuning.InvulnerableAfterHit);
            }

            Assert.AreEqual(RacePhase.Wrecked, race.Phase);
            Assert.IsTrue(race.IsOver);
            Assert.AreEqual(0, race.Stars);
            Assert.AreEqual(0, race.FinishPosition);
            var distance = race.World.Distance;
            race.Update(5f);
            Assert.AreEqual(distance, race.World.Distance);
        }

        [Test]
        public void PlayerInputReachesTheWorldWhileRacing()
        {
            var race = Started(Stage(100000f, 1, 0.8f));
            race.Perform(PlayerAction.SteerLeft);
            var events = race.Update(0.01f);
            Assert.AreEqual(0, race.World.Rickshaw.Lane);
            CollectionAssert.Contains(race.WorldEvents, GameEvent.Steered(0));
            Assert.IsEmpty(events.Where(e => e.Type == RaceEventType.PlayerFinished));
        }

        [Test]
        public void ProgressRunsFromZeroToOne()
        {
            var race = Started(Stage(1000f, 0, 0.8f));
            Assert.AreEqual(0f, race.Progress, 1e-3f);
            race.Update(5f);
            Assert.That(race.Progress, Is.InRange(0.02f, 0.08f));
        }

        [Test]
        public void HoldingTheAcceleratorBuildsSpeedAndLettingGoCoastsDown()
        {
            var race = Started(Stage(100000f, 0, 0.8f));
            race.SetPedals(true, false);
            race.Update(2f);
            var fast = race.World.Speed;
            Assert.Greater(fast, Tuning.StartSpeed);
            race.Update(10f);
            Assert.AreEqual(Tuning.MaxSpeed, race.World.Speed, 1e-3f);

            race.SetPedals(false, false);
            race.Update(1f);
            Assert.Less(race.World.Speed, Tuning.MaxSpeed);
            race.Update(60f);
            Assert.AreEqual(Tuning.CoastFloorSpeed, race.World.Speed, 1e-3f, "coasting settles at a walking pace");
        }

        [Test]
        public void TheBrakeSlowsFasterThanCoastingAndBeatsTheAccelerator()
        {
            var coast = Started(Stage(100000f, 0, 0.8f));
            coast.SetPedals(true, false);
            coast.Update(8f);
            var braked = Started(Stage(100000f, 0, 0.8f));
            braked.SetPedals(true, false);
            braked.Update(8f);

            coast.SetPedals(false, false);
            coast.Update(2f);
            braked.SetPedals(true, true);
            braked.Update(2f);
            Assert.Less(braked.World.Speed, coast.World.Speed);
            braked.Update(20f);
            Assert.AreEqual(Tuning.BrakeFloorSpeed, braked.World.Speed, 1e-3f);
        }

        [Test]
        public void PedalsDoNothingBeforeTheStartOrAfterTheFinish()
        {
            var race = new Race(Stage(60f, 0, 0.8f), new Random(1));
            race.SetPedals(true, false);
            Assert.IsFalse(race.World.Accelerating);

            race = Started(Stage(60f, 0, 0.8f));
            race.SetPedals(true, false);
            race.Update(10f);
            Assert.AreEqual(RacePhase.Finished, race.Phase);
            race.SetPedals(true, false);
            Assert.IsFalse(race.World.Accelerating);
        }

        [Test]
        public void ARivalJustAheadInTheSameLaneIsInTowAndOneJustBehindIsClose()
        {
            var ahead = new Rival(0, 1, 0.9f, 1f, new Random(1), 8f);
            Assert.IsTrue(ahead.IsInTowOf(1, 0f));
            Assert.IsFalse(ahead.IsInTowOf(0, 0f), "another lane");
            Assert.IsFalse(ahead.IsInTowOf(1, 9f), "already past it");
            Assert.IsFalse(new Rival(0, 1, 0.9f, 1f, new Random(1), 40f).IsInTowOf(1, 0f), "too far");

            var behind = new Rival(1, 2, 0.9f, 1f, new Random(1), -5f);
            Assert.IsTrue(behind.IsCloseBehind(1, 0f), "next lane counts");
            Assert.IsFalse(behind.IsCloseBehind(0, 0f), "two lanes away");
            Assert.IsFalse(new Rival(1, 1, 0.9f, 1f, new Random(1), -30f).IsCloseBehind(1, 0f), "too far");
        }

        [Test]
        public void ASlipstreamRaisesTheTopSpeed()
        {
            var world = new GameWorld(new Random(5)) { ManualThrottle = true, Drafting = true };
            world.SetPedals(true, false);
            // One long step: new obstacles spawn far ahead, so nothing is hit.
            world.Update(20f);
            Assert.IsFalse(world.IsOver);
            Assert.AreEqual(Tuning.MaxSpeed * Tuning.DraftBoost, world.BaseSpeed, 1e-3f);
            world.Drafting = false;
            world.Update(1f);
            Assert.Less(world.BaseSpeed, Tuning.MaxSpeed * Tuning.DraftBoost);
        }

        [Test]
        public void StagesGetLongerAndHarder()
        {
            Assert.GreaterOrEqual(Stages.All.Count, 3);
            for (var i = 1; i < Stages.All.Count; i++)
            {
                Assert.Greater(Stages.All[i].Length, Stages.All[i - 1].Length);
                Assert.Greater(Stages.All[i].RivalPace, Stages.All[i - 1].RivalPace);
                Assert.GreaterOrEqual(Stages.All[i].RivalCount, Stages.All[i - 1].RivalCount);
            }

            Assert.AreEqual(Stages.All.Count, Stages.All.Select(s => s.Name).Distinct().Count());
            Assert.AreEqual(RoadTheme.Khilgaon, Stages.All[0].Theme);
        }
    }
}
