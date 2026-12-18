using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class StageProgressTests
    {
        private MemoryStageStore store;
        private StageProgress progress;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryStageStore();
            progress = new StageProgress(store, 3);
        }

        [Test]
        public void OnlyTheFirstStageIsOpenAtFirst()
        {
            Assert.AreEqual(1, progress.Unlocked);
            Assert.IsTrue(progress.IsUnlocked(0));
            Assert.IsFalse(progress.IsUnlocked(1));
            Assert.IsFalse(progress.IsUnlocked(-1));
        }

        [Test]
        public void FinishingTheNewestStageOpensTheNext()
        {
            Assert.IsTrue(progress.Submit(0, 2));
            Assert.AreEqual(2, progress.Unlocked);
            Assert.AreEqual(2, store.Unlocked, "the unlock is saved");
            Assert.AreEqual(2, progress.BestStars(0));
        }

        [Test]
        public void ReplayingAnEarlierStageUnlocksNothing()
        {
            progress.Submit(0, 1);
            Assert.IsFalse(progress.Submit(0, 3));
            Assert.AreEqual(2, progress.Unlocked);
            Assert.AreEqual(3, progress.BestStars(0), "a better result is kept");
        }

        [Test]
        public void ABetterResultIsKeptAndAWorseOneIsNot()
        {
            progress.Submit(0, 3);
            progress.Submit(0, 1);
            Assert.AreEqual(3, progress.BestStars(0));
        }

        [Test]
        public void ZeroStarsOrALockedStageChangesNothing()
        {
            Assert.IsFalse(progress.Submit(0, 0));
            Assert.AreEqual(1, progress.Unlocked);
            Assert.IsFalse(progress.Submit(2, 3));
            Assert.AreEqual(0, progress.BestStars(2));
            Assert.AreEqual(0, store.LoadStars(2));
        }

        [Test]
        public void TheLastStageUnlocksNothingFurther()
        {
            progress.Submit(0, 1);
            progress.Submit(1, 1);
            Assert.IsFalse(progress.Submit(2, 3));
            Assert.AreEqual(3, progress.Unlocked);
        }

        [Test]
        public void SavedProgressIsRestored()
        {
            progress.Submit(0, 2);
            var again = new StageProgress(store, 3);
            Assert.AreEqual(2, again.Unlocked);
            Assert.AreEqual(2, again.BestStars(0));
        }

        [Test]
        public void ABadSavedValueIsClamped()
        {
            store.Unlocked = 99;
            Assert.AreEqual(3, new StageProgress(store, 3).Unlocked);
            store.Unlocked = -4;
            Assert.AreEqual(1, new StageProgress(store, 3).Unlocked);
        }
    }
}
