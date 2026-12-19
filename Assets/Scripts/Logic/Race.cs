using System;
using System.Collections.Generic;
using System.Linq;

namespace RikshaRace.Logic
{
    public enum RacePhase
    {
        Countdown,
        Racing,
        Finished,
        Wrecked,
    }

    public enum RaceEventType
    {
        /// <summary>Countdown reached <see cref="RaceEvent.Value"/> (3, 2, 1).</summary>
        CountdownTick,
        Go,

        /// <summary>The player gained a place; <see cref="RaceEvent.Value"/> is the new position.</summary>
        Overtook,

        /// <summary>The player lost a place; <see cref="RaceEvent.Value"/> is the new position.</summary>
        Overtaken,

        /// <summary>A rival crossed the line first; <see cref="RaceEvent.Value"/> is its index.</summary>
        RivalFinished,

        /// <summary>The player crossed the line; <see cref="RaceEvent.Value"/> is the finishing position.</summary>
        PlayerFinished,
    }

    public readonly struct RaceEvent : IEquatable<RaceEvent>
    {
        public RaceEvent(RaceEventType type, int value = 0)
        {
            Type = type;
            Value = value;
        }

        public RaceEventType Type { get; }
        public int Value { get; }

        public bool Equals(RaceEvent other) => Type == other.Type && Value == other.Value;
        public override bool Equals(object obj) => obj is RaceEvent other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Type, Value);
        public override string ToString() => $"{Type}({Value})";
    }

    /// <summary>
    /// A rival rickshaw. It drives straight down the course at a pace tied to how long the race
    /// has run, with its own skill and an occasional lane change. Its distance shares the
    /// player's coordinate: the road position in metres from the start line.
    /// </summary>
    public sealed class Rival
    {
        private readonly Random random;
        private readonly float pace;
        private readonly float skill;
        private float nextLaneChange;

        public Rival(int index, int lane, float pace, float skill, Random random, float startDistance = 0f)
        {
            Distance = startDistance;
            Index = index;
            Lane = lane;
            this.pace = pace;
            this.skill = skill;
            this.random = random;
            nextLaneChange = 2f + (float)random.NextDouble() * 3f;
        }

        public int Index { get; }
        public int Lane { get; private set; }
        public float Distance { get; private set; }
        public bool Finished { get; private set; }
        public float FinishTime { get; private set; } = -1f;

        public float Speed(float elapsed) =>
            pace * skill * Math.Min(Tuning.MaxSpeed, Tuning.StartSpeed + Tuning.PedalAcceleration * elapsed);

        /// <summary>
        /// Keeps the pack in the race: a rival far behind the player speeds up by up to 18 percent,
        /// one far ahead eases off by up to 10 percent, both reached at <see cref="BandRange"/> metres.
        /// </summary>
        public const float BandRange = 150f;

        public static float RubberBand(float rivalDistance, float playerDistance)
        {
            var gap = (rivalDistance - playerDistance) / BandRange;
            gap = Math.Max(-1f, Math.Min(1f, gap));
            return gap < 0f ? 1f - gap * 0.18f : 1f - gap * 0.10f;
        }

        /// <summary>True if this rival is a few metres ahead in the player's lane, so the player can slipstream.</summary>
        public bool IsInTowOf(int playerLane, float playerDistance) =>
            !Finished && Lane == playerLane && Distance - playerDistance > 0f && Distance - playerDistance < Tuning.DraftRange;

        /// <summary>True if this rival is close behind the player, in its lane or the next.</summary>
        public bool IsCloseBehind(int playerLane, float playerDistance) =>
            !Finished && Math.Abs(Lane - playerLane) <= 1 && playerDistance - Distance > 0f && playerDistance - Distance < 8f;

        public void Update(float dt, float elapsed, float courseLength, int laneCount, float playerDistance = float.NaN)
        {
            if (Finished) return;
            var band = float.IsNaN(playerDistance) ? 1f : RubberBand(Distance, playerDistance);
            Distance += Speed(elapsed) * band * dt;
            nextLaneChange -= dt;
            if (nextLaneChange <= 0f)
            {
                var step = random.Next(2) == 0 ? -1 : 1;
                Lane = Math.Max(0, Math.Min(laneCount - 1, Lane + step));
                nextLaneChange = 3f + (float)random.NextDouble() * 4f;
            }

            if (Distance >= courseLength)
            {
                Distance = courseLength;
                Finished = true;
                FinishTime = elapsed;
            }
        }
    }

    /// <summary>
    /// A race over one stage: a countdown, then the player's world against a pack of rivals
    /// until the player crosses the finish line or is wrecked. Wraps a <see cref="GameWorld"/>.
    /// </summary>
    public sealed class Race
    {
        public const float CountdownSeconds = 3f;

        private readonly List<Rival> rivals = new List<Rival>();
        private float countdownLeft = CountdownSeconds;
        private int announced = int.MaxValue;
        private int lastPosition;

        public Race(StageDef stage, Random random = null, GameWorld world = null)
        {
            random = random ?? new Random();
            Stage = stage;
            World = world ?? new GameWorld(random);
            World.ManualThrottle = true;
            for (var i = 0; i < stage.RivalCount; i++)
            {
                var skill = 0.94f + (float)random.NextDouble() * 0.12f;
                var lane = i % World.LaneCount;
                rivals.Add(new Rival(i, lane, stage.RivalPace, skill, random, GridDistance(i, lane)));
            }

            lastPosition = Position;
        }

        /// <summary>Metres between grid rows behind the start line.</summary>
        public const float GridRowGap = 4f;

        // The player starts in lane 1 at the line. Rivals line up in rows behind it, and a rival
        // in the player's own lane starts one row further back so nobody overlaps.
        private int GridDistanceRow(int index, int lane) => index / World.LaneCount + (lane == 1 ? 1 : 0);

        private float GridDistance(int index, int lane) => -GridRowGap * GridDistanceRow(index, lane);

        public StageDef Stage { get; }
        public GameWorld World { get; }
        public IReadOnlyList<Rival> Rivals => rivals;
        public RacePhase Phase { get; private set; } = RacePhase.Countdown;

        /// <summary>Seconds of racing since "Go".</summary>
        public float Elapsed { get; private set; }

        /// <summary>Seconds left in the countdown; 0 once racing.</summary>
        public float CountdownLeft => Phase == RacePhase.Countdown ? Math.Max(0f, countdownLeft) : 0f;

        /// <summary>The events <see cref="World"/> produced in the last <see cref="Update"/>.</summary>
        public IReadOnlyList<GameEvent> WorldEvents { get; private set; } = Array.Empty<GameEvent>();

        public int RivalCountTotal => rivals.Count;

        /// <summary>True while tucked in right behind a rival in the same lane, after a second of it.</summary>
        public bool Drafting { get; private set; }

        /// <summary>True when a rival is just behind the player, close enough to overtake soon.</summary>
        public bool RivalCloseBehind { get; private set; }

        private float draftTimer;

        /// <summary>Holds the pedals; ignored (released) unless the race is on.</summary>
        public void SetPedals(bool accelerate, bool brake)
        {
            if (Phase == RacePhase.Racing) World.SetPedals(accelerate, brake);
            else World.SetPedals(false, false);
        }

        /// <summary>The player's metres from the start line, clamped to the course.</summary>
        public float PlayerDistance => Math.Min(World.Distance, Stage.Length);

        /// <summary>0 at the start line, 1 at the finish.</summary>
        public float Progress => Stage.Length <= 0f ? 1f : PlayerDistance / Stage.Length;

        /// <summary>Set once the player finishes; 1 is first place.</summary>
        public int FinishPosition { get; private set; }

        public bool IsOver => Phase == RacePhase.Finished || Phase == RacePhase.Wrecked;

        /// <summary>Current place, 1 is first. Fixed once the player finishes.</summary>
        public int Position => FinishPosition > 0
            ? FinishPosition
            : 1 + rivals.Count(r => r.Finished || r.Distance > World.Distance);

        /// <summary>Stars for the stage: 1 for finishing, 2 for top three, 3 for first with a sound rickshaw.</summary>
        public int Stars
        {
            get
            {
                if (Phase != RacePhase.Finished) return 0;
                var stars = 1;
                if (FinishPosition <= 3) stars++;
                if (FinishPosition == 1 && World.Rickshaw.DamageFraction < 0.5f) stars++;
                return stars;
            }
        }

        public void Perform(PlayerAction action)
        {
            if (Phase == RacePhase.Racing) World.Perform(action);
        }

        public IReadOnlyList<RaceEvent> Update(float dt)
        {
            var events = new List<RaceEvent>();
            WorldEvents = Array.Empty<GameEvent>();
            switch (Phase)
            {
                case RacePhase.Countdown:
                    UpdateCountdown(dt, events);
                    break;
                case RacePhase.Racing:
                    UpdateRacing(dt, events);
                    break;
            }

            return events;
        }

        private void UpdateCountdown(float dt, List<RaceEvent> events)
        {
            countdownLeft -= dt;
            if (countdownLeft <= 0f)
            {
                Phase = RacePhase.Racing;
                events.Add(new RaceEvent(RaceEventType.Go));
                return;
            }

            var tick = (int)Math.Ceiling(countdownLeft);
            if (tick == announced) return;
            announced = tick;
            events.Add(new RaceEvent(RaceEventType.CountdownTick, tick));
        }

        private void UpdateTraffic(float dt)
        {
            var lane = World.Rickshaw.Lane;
            var player = World.Distance;
            var inTow = rivals.Any(r => r.IsInTowOf(lane, player));
            draftTimer = inTow ? draftTimer + dt : 0f;
            Drafting = draftTimer >= Tuning.DraftTime;
            World.Drafting = Drafting;
            RivalCloseBehind = rivals.Any(r => r.IsCloseBehind(lane, player));
        }

        private void UpdateRacing(float dt, List<RaceEvent> events)
        {
            Elapsed += dt;
            WorldEvents = World.Update(dt);

            if (World.IsOver)
            {
                Phase = RacePhase.Wrecked;
                return;
            }

            if (World.Distance >= Stage.Length)
            {
                // Rivals that crossed in an earlier frame are ahead; a tie this frame goes to the player.
                FinishPosition = 1 + rivals.Count(r => r.Finished);
                Phase = RacePhase.Finished;
                events.Add(new RaceEvent(RaceEventType.PlayerFinished, FinishPosition));
                return;
            }

            foreach (var rival in rivals)
            {
                var wasFinished = rival.Finished;
                rival.Update(dt, Elapsed, Stage.Length, World.LaneCount, World.Distance);
                if (!wasFinished && rival.Finished)
                    events.Add(new RaceEvent(RaceEventType.RivalFinished, rival.Index));
            }

            UpdateTraffic(dt);

            var position = Position;
            if (position < lastPosition) events.Add(new RaceEvent(RaceEventType.Overtook, position));
            else if (position > lastPosition) events.Add(new RaceEvent(RaceEventType.Overtaken, position));
            lastPosition = position;
        }
    }
}
