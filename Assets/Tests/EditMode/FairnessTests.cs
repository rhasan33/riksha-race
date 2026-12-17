using System;
using System.Linq;
using NUnit.Framework;
using RikshaRace.Logic;

namespace RikshaRace.Tests
{
    /// <summary>
    /// Plays the game with a simple bot that looks ahead and dodges. If the bot survives into
    /// top speed, the spawner is producing courses a human can clear.
    /// </summary>
    public class FairnessTests
    {
        /// <summary>Seconds until something in <paramref name="lane"/> reaches the rickshaw; 0 if alongside.</summary>
        private static float TimeToThreat(GameWorld world, int lane, bool ignoreJumpable = false)
        {
            const float half = Tuning.RickshawLength / 2f;
            var best = float.MaxValue;
            foreach (var o in world.Obstacles)
            {
                if (o.Consumed || o.Spec.IsPickup || o.Lane != lane || o.Front <= -half - 0.3f) continue;
                if (ignoreJumpable && o.Spec.Jumpable) continue;
                var gap = o.X - half;
                var closing = world.Speed - o.Spec.OwnSpeed;
                var t = gap <= 0.3f ? 0f : closing <= 0f ? float.MaxValue : gap / closing;
                best = Math.Min(best, t);
            }

            return best;
        }

        private static void Bot(GameWorld world)
        {
            var lane = world.Rickshaw.Lane;
            var times = Enumerable.Range(0, world.LaneCount).Select(l => TimeToThreat(world, l)).ToArray();
            // Head for the lane with the most time to spare, staying put on ties.
            var best = Enumerable.Range(0, world.LaneCount)
                .OrderByDescending(l => times[l]).ThenByDescending(l => l == lane ? 1 : 0).First();
            if (best != lane && times[best] > times[lane])
            {
                var next = lane + (best > lane ? 1 : -1);
                if (TimeToThreat(world, next) > 0.25f)
                {
                    world.Perform(next > lane ? PlayerAction.SteerRight : PlayerAction.SteerLeft);
                    return;
                }
            }

            var here = times[lane];
            if (here < 0.2f && TimeToThreat(world, lane, ignoreJumpable: true) > here)
                world.Perform(PlayerAction.Jump);
        }

        [Test]
        public void ACarefulPlayerSurvivesThreeMinutes([Range(0, 29)] int seed)
        {
            var world = new GameWorld(new Random(seed));
            var t = 0f;
            const float dt = 1f / 60f;
            while (t < 180f && !world.IsOver)
            {
                Bot(world);
                world.Update(dt);
                t += dt;
            }

            Assert.IsFalse(world.IsOver, $"wrecked after {t:F1}s at {world.Metres} m");
        }
    }
}
