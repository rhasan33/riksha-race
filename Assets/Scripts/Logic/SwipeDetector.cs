using System;

namespace RikshaRace.Logic
{
    /// <summary>
    /// Turns raw touches into player actions: swipe left or right to change lane, tap or swipe
    /// up to jump. Coordinates are screen pixels with y growing upwards (Unity's convention).
    /// </summary>
    public sealed class SwipeDetector
    {
        private readonly float swipeFraction;
        private readonly float maxGestureSeconds;
        private float startX, startY, startTime;
        private bool down;

        /// <param name="swipeFraction">Minimum travel for a swipe, as a fraction of screen width.</param>
        /// <param name="maxGestureSeconds">A touch longer than this is neither a tap nor a swipe.</param>
        public SwipeDetector(float swipeFraction = 0.08f, float maxGestureSeconds = 0.6f)
        {
            this.swipeFraction = swipeFraction;
            this.maxGestureSeconds = maxGestureSeconds;
        }

        public void TouchDown(float x, float y, float time)
        {
            startX = x;
            startY = y;
            startTime = time;
            down = true;
        }

        public PlayerAction? TouchUp(float x, float y, float time, float screenWidth)
        {
            if (!down) return null;
            down = false;
            if (time - startTime > maxGestureSeconds) return null;

            var dx = x - startX;
            var dy = y - startY;
            var threshold = screenWidth * swipeFraction;
            if (Math.Abs(dx) >= threshold && Math.Abs(dx) >= Math.Abs(dy))
                return dx < 0 ? PlayerAction.SteerLeft : PlayerAction.SteerRight;
            if (dy >= threshold && dy > Math.Abs(dx)) return PlayerAction.Jump;
            if (Math.Abs(dx) < threshold && Math.Abs(dy) < threshold) return PlayerAction.Jump;
            return null;
        }
    }
}
