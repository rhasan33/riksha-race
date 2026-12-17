package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test
import kotlin.random.Random

/**
 * Plays the game with a simple bot that looks ahead and dodges. If the bot
 * survives into top speed, the spawner is producing courses a human can clear.
 */
class FairnessTest {
    /** Seconds until something in [lane] reaches the rickshaw; 0 if it is already alongside. */
    private fun GameWorld.timeToThreat(lane: Int, ignoreJumpable: Boolean = false): Float =
        obstacles.filter {
            !it.consumed && !it.kind.isPickup && it.lane == lane &&
                it.front > -Tuning.RICKSHAW_LENGTH / 2 - 0.3f && !(ignoreJumpable && it.kind.jumpable)
        }.minOfOrNull {
            val gap = it.x - Tuning.RICKSHAW_LENGTH / 2
            val closing = speed - it.kind.ownSpeed
            when {
                gap <= 0.3f -> 0f
                closing <= 0f -> Float.MAX_VALUE
                else -> gap / closing
            }
        } ?: Float.MAX_VALUE

    private fun bot(world: GameWorld) {
        val lane = world.rickshaw.lane
        val times = (0 until world.laneCount).map { world.timeToThreat(it) }
        // Head for the lane with the most time to spare, staying put on ties.
        val best = times.indices.maxWith(compareBy<Int> { times[it] }.thenBy { if (it == lane) 1 else 0 })
        if (best != lane && times[best] > times[lane]) {
            val next = lane + if (best > lane) 1 else -1
            if (world.timeToThreat(next) > 0.25f) {
                world.perform(if (next > lane) PlayerAction.STEER_UP else PlayerAction.STEER_DOWN)
                return
            }
        }
        val here = times[lane]
        if (here < 0.2f && world.timeToThreat(lane, ignoreJumpable = true) > here) {
            world.perform(PlayerAction.JUMP)
        }
    }

    @Test
    fun `a careful player survives three minutes`() {
        repeat(30) { seed ->
            val world = GameWorld(Random(seed))
            var t = 0f
            val dt = 1f / 60f
            while (t < 180f && !world.isOver) {
                bot(world)
                world.update(dt)
                t += dt
            }
            assertTrue(!world.isOver, "seed $seed: wrecked after ${t}s at ${world.score} m")
        }
    }
}
