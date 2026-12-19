using System;
using System.Collections.Generic;
using System.Linq;

namespace RikshaRace.Logic
{
    public enum RaceFlow
    {
        /// <summary>The stage menu: pick an unlocked stage and start.</summary>
        StageSelect,
        Countdown,
        Racing,
        Paused,

        /// <summary>The race is over; stars, position and the next step are on screen.</summary>
        Results,
    }

    /// <summary>
    /// Ties the racing game together: the stage menu, the countdown, the race, pause, results,
    /// stars and unlocking the next stage, plus the sounds each moment calls for.
    /// </summary>
    public sealed class RaceSession
    {
        public const float ResultsDelay = 0.8f;

        private readonly StageProgress progress;
        private readonly Func<StageDef, Race> newRace;

        public RaceSession(StageProgress progress, Func<StageDef, Race> newRace = null, IReadOnlyList<StageDef> stages = null)
        {
            this.progress = progress;
            this.newRace = newRace ?? (stage => new Race(stage));
            Stages = stages ?? RikshaRace.Logic.Stages.All;
        }

        public IReadOnlyList<StageDef> Stages { get; }
        public RaceFlow Flow { get; private set; } = RaceFlow.StageSelect;
        public int SelectedStage { get; private set; }
        public StageDef Stage => Stages[SelectedStage];

        /// <summary>The current race; null while in the stage menu for the first time.</summary>
        public Race Race { get; private set; }

        public int Unlocked => progress.Unlocked;
        public int BestStars(int stageIndex) => progress.BestStars(stageIndex);
        public bool IsUnlocked(int stageIndex) => progress.IsUnlocked(stageIndex);

        /// <summary>Seconds since the results screen opened.</summary>
        public float TimeOver { get; private set; }

        /// <summary>True if finishing this race opened the next stage.</summary>
        public bool UnlockedNextStage { get; private set; }

        public bool Won => Race != null && Race.Phase == RacePhase.Finished;

        /// <summary>Whether there is a next stage to go to, and it is open.</summary>
        public bool HasNextStage => SelectedStage + 1 < Stages.Count && progress.IsUnlocked(SelectedStage + 1);

        public bool SelectStage(int index)
        {
            if (Flow != RaceFlow.StageSelect || index < 0 || index >= Stages.Count || !progress.IsUnlocked(index)) return false;
            SelectedStage = index;
            return true;
        }

        /// <summary>Starts the selected stage from the menu, or runs it again from the results.</summary>
        public bool Start()
        {
            if (Flow != RaceFlow.StageSelect && Flow != RaceFlow.Results) return false;
            Race = newRace(Stage);
            TimeOver = 0f;
            UnlockedNextStage = false;
            Flow = RaceFlow.Countdown;
            return true;
        }

        /// <summary>Goes on to the next stage after winning one, if it is open.</summary>
        public bool NextStage()
        {
            if (Flow != RaceFlow.Results || !Won || !HasNextStage) return false;
            SelectedStage++;
            return Start();
        }

        public void BackToMenu()
        {
            if (Flow == RaceFlow.Racing || Flow == RaceFlow.Countdown) return;
            Flow = RaceFlow.StageSelect;
        }

        public void Pause()
        {
            if (Flow == RaceFlow.Racing) Flow = RaceFlow.Paused;
        }

        public void TogglePause()
        {
            if (Flow == RaceFlow.Paused) Flow = RaceFlow.Racing;
            else Pause();
        }

        /// <summary>A touch or swipe. Steers while racing; resumes from pause; continues from the results.</summary>
        public void Input(PlayerAction action)
        {
            switch (Flow)
            {
                case RaceFlow.Racing:
                    Race.Perform(action);
                    break;
                case RaceFlow.Paused:
                    Flow = RaceFlow.Racing;
                    break;
                case RaceFlow.Results:
                    if (TimeOver < ResultsDelay) break;
                    if (!NextStage()) Start();
                    break;
            }
        }

        /// <summary>Holds the pedals this frame; call it every frame. Only counts while racing.</summary>
        public void SetPedals(bool accelerate, bool brake)
        {
            if (Race == null) return;
            if (Flow == RaceFlow.Racing) Race.SetPedals(accelerate, brake);
            else Race.SetPedals(false, false);
        }

        public RaceFrame Update(float dt)
        {
            if (Flow == RaceFlow.Results) TimeOver += dt;
            if (Flow != RaceFlow.Countdown && Flow != RaceFlow.Racing) return RaceFrame.Empty;

            var raceEvents = Race.Update(dt);
            var worldEvents = Race.WorldEvents;
            var sounds = new List<Sfx>();
            foreach (var e in worldEvents) sounds.Add(GameSession.SoundFor(e));
            foreach (var e in raceEvents)
            {
                var sound = SoundFor(e);
                if (sound.HasValue) sounds.Add(sound.Value);
            }

            if (Flow == RaceFlow.Countdown && Race.Phase == RacePhase.Racing) Flow = RaceFlow.Racing;
            if (Race.IsOver) Finish();
            return new RaceFrame(raceEvents, worldEvents, sounds);
        }

        private void Finish()
        {
            Flow = RaceFlow.Results;
            TimeOver = 0f;
            if (Race.Phase == RacePhase.Finished) UnlockedNextStage = progress.Submit(SelectedStage, Race.Stars);
        }

        public static Sfx? SoundFor(RaceEvent e)
        {
            switch (e.Type)
            {
                case RaceEventType.CountdownTick: return Sfx.Tick;
                case RaceEventType.Go: return Sfx.Go;
                case RaceEventType.PlayerFinished: return Sfx.Finish;
                case RaceEventType.Overtook: return Sfx.Bonus;
                default: return null;
            }
        }

        public readonly struct RaceFrame
        {
            public static readonly RaceFrame Empty = new RaceFrame(
                Array.Empty<RaceEvent>(), Array.Empty<GameEvent>(), Array.Empty<Sfx>());

            public RaceFrame(IReadOnlyList<RaceEvent> raceEvents, IReadOnlyList<GameEvent> worldEvents, IReadOnlyList<Sfx> sounds)
            {
                RaceEvents = raceEvents;
                WorldEvents = worldEvents;
                Sounds = sounds;
            }

            public IReadOnlyList<RaceEvent> RaceEvents { get; }
            public IReadOnlyList<GameEvent> WorldEvents { get; }
            public IReadOnlyList<Sfx> Sounds { get; }
        }
    }
}
