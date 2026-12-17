using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    public class SwipeDetectorTests
    {
        private const float Width = 1000f;
        private SwipeDetector detector;

        [SetUp]
        public void SetUp() => detector = new SwipeDetector();

        private PlayerAction? Gesture(float dx, float dy, float seconds = 0.15f)
        {
            detector.TouchDown(500f, 500f, 0f);
            return detector.TouchUp(500f + dx, 500f + dy, seconds, Width);
        }

        [Test]
        public void SwipeLeftSteersLeft() => Assert.AreEqual(PlayerAction.SteerLeft, Gesture(-120f, 10f));

        [Test]
        public void SwipeRightSteersRight() => Assert.AreEqual(PlayerAction.SteerRight, Gesture(150f, -20f));

        [Test]
        public void TapJumps() => Assert.AreEqual(PlayerAction.Jump, Gesture(5f, 5f));

        [Test]
        public void SwipeUpJumps() => Assert.AreEqual(PlayerAction.Jump, Gesture(10f, 200f));

        [Test]
        public void SwipeDownDoesNothing() => Assert.IsNull(Gesture(10f, -200f));

        [Test]
        public void SlowPressDoesNothing() => Assert.IsNull(Gesture(200f, 0f, 2f));

        [Test]
        public void ReleaseWithoutPressDoesNothing() => Assert.IsNull(detector.TouchUp(1f, 1f, 0.1f, Width));

        [Test]
        public void AGestureIsOnlyReportedOnce()
        {
            Assert.AreEqual(PlayerAction.Jump, Gesture(0f, 0f));
            Assert.IsNull(detector.TouchUp(500f, 500f, 0.2f, Width));
        }
    }
}
