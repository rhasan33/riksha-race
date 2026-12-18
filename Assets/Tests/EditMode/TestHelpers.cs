using System.Collections.Generic;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    internal sealed class MemoryStore : IScoreStore
    {
        public int Value;
        public int Saves;

        public MemoryStore(int value = 0) => Value = value;

        public int Load() => Value;

        public void Save(int score)
        {
            Value = score;
            Saves++;
        }
    }

    internal sealed class MemoryStageStore : IStageStore
    {
        public int Unlocked = 1;
        public readonly Dictionary<int, int> Stars = new Dictionary<int, int>();

        public int LoadUnlocked() => Unlocked;
        public void SaveUnlocked(int count) => Unlocked = count;
        public int LoadStars(int stageIndex) => Stars.TryGetValue(stageIndex, out var s) ? s : 0;
        public void SaveStars(int stageIndex, int stars) => Stars[stageIndex] = stars;
    }

    internal static class WorldExtensions
    {
        /// <summary>Runs the world at 60 fps for up to <paramref name="seconds"/>, collecting events.</summary>
        public static List<GameEvent> Run(this GameWorld world, float seconds)
        {
            var events = new List<GameEvent>();
            for (var t = 0f; t < seconds && !world.IsOver; t += 1f / 60f) events.AddRange(world.Update(1f / 60f));
            return events;
        }
    }
}
