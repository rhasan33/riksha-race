using System;
using System.Collections.Generic;
using System.Linq;

namespace RikshaRace.Logic
{
    public enum Phase
    {
        Ready,
        Playing,
        Paused,
        Over,
    }

    public enum Sfx
    {
        Bell,
        Horn,
        Crash,
        Jump,
        Repair,
        GameOver,
        Bonus,
        Tick,
        Go,
        Finish,
    }

    /// <summary>
    /// Ties a run together: the title screen, playing, the game-over screen and restarting,
    /// plus which sounds to play for what happened.
    /// </summary>
    public sealed class GameSession
    {
        public const float RestartDelay = 0.8f;
        public const float HonkNear = 6f;
        public const float HonkFar = 20f;

        private readonly HighScore highScore;
        private readonly Func<GameWorld> newWorld;
        private readonly HashSet<Obstacle> honked = new HashSet<Obstacle>();

        public GameSession(HighScore highScore, Func<GameWorld> newWorld)
        {
            this.highScore = highScore;
            this.newWorld = newWorld;
            World = newWorld();
        }

        public Phase Phase { get; private set; } = Phase.Ready;
        public GameWorld World { get; private set; }

        /// <summary>Seconds since the game ended; restart is ignored briefly so a panicked tap does not skip the score.</summary>
        public float TimeOver { get; private set; }

        public bool IsNewRecord { get; private set; }
        public int Best => highScore.Best;

        public void Input(PlayerAction action)
        {
            switch (Phase)
            {
                case Phase.Ready:
                    Phase = Phase.Playing;
                    break;
                case Phase.Playing:
                    World.Perform(action);
                    break;
                case Phase.Paused:
                    Phase = Phase.Playing;
                    break;
                case Phase.Over:
                    if (TimeOver >= RestartDelay) Restart();
                    break;
            }
        }

        /// <summary>Freezes a run in progress. The next touch, or <see cref="TogglePause"/>, resumes it.</summary>
        public void Pause()
        {
            if (Phase == Phase.Playing) Phase = Phase.Paused;
        }

        public void TogglePause()
        {
            if (Phase == Phase.Paused) Phase = Phase.Playing;
            else Pause();
        }

        private void Restart()
        {
            World = newWorld();
            honked.Clear();
            IsNewRecord = false;
            TimeOver = 0f;
            Phase = Phase.Playing;
        }

        /// <summary>Advances the game and returns the events and the sounds they call for.</summary>
        public Frame Update(float dt)
        {
            if (Phase == Phase.Over) TimeOver += dt;
            if (Phase != Phase.Playing) return Frame.Empty;

            var events = World.Update(dt);
            var sounds = events.Select(SoundFor).ToList();
            if (HonkDue()) sounds.Add(Sfx.Horn);
            if (World.IsOver)
            {
                Phase = Phase.Over;
                IsNewRecord = highScore.Submit(World.Score);
            }

            return new Frame(events, sounds);
        }

        /// <summary>A vehicle closing in ahead in the rickshaw's lane honks once.</summary>
        private bool HonkDue()
        {
            honked.IntersectWith(World.Obstacles);
            var lane = World.Rickshaw.OccupiedLane;
            var vehicle = World.Obstacles.FirstOrDefault(o =>
                o.Spec.IsVehicle && o.Lane == lane && o.X >= HonkNear && o.X <= HonkFar && !honked.Contains(o));
            if (vehicle == null) return false;
            honked.Add(vehicle);
            return true;
        }

        public static Sfx SoundFor(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.Steered: return Sfx.Bell;
                case GameEventType.Jumped: return Sfx.Jump;
                case GameEventType.Hit: return Sfx.Crash;
                case GameEventType.Repaired: return Sfx.Repair;
                case GameEventType.Wrecked: return Sfx.GameOver;
                case GameEventType.NearMiss:
                case GameEventType.JumpedOver:
                case GameEventType.CleanRide:
                    return Sfx.Bonus;
                default: throw new ArgumentOutOfRangeException(nameof(e));
            }
        }

        public readonly struct Frame
        {
            public static readonly Frame Empty = new Frame(Array.Empty<GameEvent>(), Array.Empty<Sfx>());

            public Frame(IReadOnlyList<GameEvent> events, IReadOnlyList<Sfx> sounds)
            {
                Events = events;
                Sounds = sounds;
            }

            public IReadOnlyList<GameEvent> Events { get; }
            public IReadOnlyList<Sfx> Sounds { get; }
        }
    }
}
