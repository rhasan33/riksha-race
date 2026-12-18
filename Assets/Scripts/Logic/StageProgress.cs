using System;

namespace RikshaRace.Logic
{
    /// <summary>Where unlocked stages and best stars are kept between runs.</summary>
    public interface IStageStore
    {
        int LoadUnlocked();
        void SaveUnlocked(int count);
        int LoadStars(int stageIndex);
        void SaveStars(int stageIndex, int stars);
    }

    /// <summary>Which stages are open and the best stars earned on each.</summary>
    public sealed class StageProgress
    {
        private readonly IStageStore store;

        public StageProgress(IStageStore store, int stageCount = -1)
        {
            this.store = store;
            StageCount = stageCount < 0 ? Stages.All.Count : stageCount;
            Unlocked = Math.Max(1, Math.Min(StageCount, store.LoadUnlocked()));
        }

        public int StageCount { get; }

        /// <summary>How many stages can be played, counted from the first. Always at least one.</summary>
        public int Unlocked { get; private set; }

        public bool IsUnlocked(int stageIndex) => stageIndex >= 0 && stageIndex < Unlocked;

        public int BestStars(int stageIndex) => IsUnlocked(stageIndex) ? store.LoadStars(stageIndex) : 0;

        /// <summary>Records a finished race. Finishing the newest stage opens the next one.</summary>
        /// <returns>True if this unlocked a new stage.</returns>
        public bool Submit(int stageIndex, int stars)
        {
            if (!IsUnlocked(stageIndex) || stars <= 0) return false;
            if (stars > store.LoadStars(stageIndex)) store.SaveStars(stageIndex, stars);
            if (stageIndex != Unlocked - 1 || Unlocked >= StageCount) return false;
            Unlocked++;
            store.SaveUnlocked(Unlocked);
            return true;
        }
    }
}
