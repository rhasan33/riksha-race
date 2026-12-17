using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class HighScoreTests
    {
        [Test]
        public void LoadsTheStoredBest()
        {
            Assert.AreEqual(250, new HighScore(new MemoryStore(250)).Best);
        }

        [Test]
        public void SavesOnlyNewRecords()
        {
            var store = new MemoryStore(100);
            var highScore = new HighScore(store);
            Assert.IsFalse(highScore.Submit(80));
            Assert.IsFalse(highScore.Submit(100));
            Assert.AreEqual(0, store.Saves);
            Assert.IsTrue(highScore.Submit(130));
            Assert.AreEqual(130, highScore.Best);
            Assert.AreEqual(130, store.Value);
            Assert.AreEqual(1, store.Saves);
        }
    }
}
