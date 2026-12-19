using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>Keeps which stages are open, and the best stars on each, in PlayerPrefs.</summary>
    public sealed class PlayerPrefsStageStore : IStageStore
    {
        private const string UnlockedKey = "stages_unlocked";

        public int LoadUnlocked() => PlayerPrefs.GetInt(UnlockedKey, 1);

        public void SaveUnlocked(int count)
        {
            PlayerPrefs.SetInt(UnlockedKey, count);
            PlayerPrefs.Save();
        }

        public int LoadStars(int stageIndex) => PlayerPrefs.GetInt($"stage_{stageIndex}_stars", 0);

        public void SaveStars(int stageIndex, int stars)
        {
            PlayerPrefs.SetInt($"stage_{stageIndex}_stars", stars);
            PlayerPrefs.Save();
        }
    }
}
