using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>Keeps the best score in PlayerPrefs.</summary>
    public sealed class PlayerPrefsScoreStore : IScoreStore
    {
        private const string Key = "best";

        public int Load() => PlayerPrefs.GetInt(Key, 0);

        public void Save(int score)
        {
            PlayerPrefs.SetInt(Key, score);
            PlayerPrefs.Save();
        }
    }
}
