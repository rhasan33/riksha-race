package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test
import kotlin.random.Random

class GameWorldTest {
    private fun world() = GameWorld(Random(5))

    /** Runs the world until [predicate] holds or [maxSeconds] pass, collecting events. */
    private fun GameWorld.runUntil(maxSeconds: Float, predicate: () -> Boolean = { false }): List<GameEvent> {
        val events = mutableListOf<GameEvent>()
        var t = 0f
        while (t < maxSeconds && !predicate()) {
            events += update(1f / 60f)
            t += 1f / 60f
        }
        return events
    }

    @Test
    fun `travels forward and scores by distance`() {
        val world = world()
        world.update(1f)
        assertEquals(Tuning.START_SPEED, world.distance, 1e-3f)
        assertEquals(10, world.score)
    }

    @Test
    fun `speeds up over time up to a cap`() {
        val world = world()
        val start = world.cruiseSpeed
        repeat(10) { world.update(0.01f) }
        assertTrue(world.cruiseSpeed > start)
        assertTrue(world.difficulty > 0f)
    }

    @Test
    fun `speed and difficulty are capped`() {
        val world = world()
        // One long step: new obstacles spawn far ahead, so nothing is hit.
        world.update(Tuning.TIME_TO_MAX_DIFFICULTY * 2)
        assertFalse(world.isOver)
        assertEquals(1f, world.difficulty)
        assertTrue(world.cruiseSpeed <= Tuning.MAX_SPEED)
    }

    @Test
    fun `player actions are reported as events`() {
        val world = world()
        world.perform(PlayerAction.STEER_UP)
        world.perform(PlayerAction.STEER_UP) // already at the top lane
        world.perform(PlayerAction.JUMP)
        val events = world.update(0.01f)
        assertEquals(listOf(GameEvent.Steered(2), GameEvent.Jumped), events)
    }

    @Test
    fun `hitting an obstacle damages and slows the rickshaw`() {
        val world = world()
        world.place(Obstacle(ObstacleKind.CNG, lane = 1, x = 0.5f))
        val events = world.update(0.01f)
        assertEquals(listOf(GameEvent.Hit(ObstacleKind.CNG, ObstacleKind.CNG.damage)), events)
        assertEquals(ObstacleKind.CNG.damage, world.rickshaw.damage)
        assertEquals(world.cruiseSpeed * Tuning.HIT_SLOWDOWN_FACTOR, world.speed, 1e-4f)
        world.update(Tuning.HIT_SLOWDOWN_TIME)
        assertEquals(world.cruiseSpeed, world.speed)
    }

    @Test
    fun `each obstacle hits only once`() {
        val world = world()
        world.place(Obstacle(ObstacleKind.PUDDLE, lane = 1, x = 0.5f))
        world.update(0.01f)
        world.update(Tuning.INVULNERABLE_AFTER_HIT)
        val hits = world.runUntil(0.1f).filterIsInstance<GameEvent.Hit>()
        assertTrue(hits.isEmpty())
        assertEquals(ObstacleKind.PUDDLE.damage, world.rickshaw.damage)
    }

    @Test
    fun `jumping over a pothole avoids damage`() {
        val world = world()
        world.place(Obstacle(ObstacleKind.POTHOLE, lane = 1, x = 3f))
        world.perform(PlayerAction.JUMP)
        world.runUntil(0.5f)
        assertEquals(0f, world.rickshaw.damage)
    }

    @Test
    fun `changing lane avoids an obstacle`() {
        val world = world()
        world.place(Obstacle(ObstacleKind.BUS, lane = 1, x = 4f))
        world.perform(PlayerAction.STEER_DOWN)
        world.runUntil(1f)
        assertEquals(0f, world.rickshaw.damage)
    }

    @Test
    fun `repair kits reduce damage`() {
        val world = world()
        world.place(Obstacle(ObstacleKind.BUS, lane = 1, x = 0.5f))
        world.update(0.01f)
        world.place(Obstacle(ObstacleKind.REPAIR_KIT, lane = 1, x = 0.5f))
        val events = world.update(0.01f)
        assertTrue(GameEvent.Repaired in events)
        assertEquals(ObstacleKind.BUS.damage - Tuning.REPAIR_AMOUNT, world.rickshaw.damage)
    }

    @Test
    fun `game ends when the rickshaw is fully damaged`() {
        val world = world()
        val hits = mutableListOf<GameEvent>()
        repeat(3) {
            world.place(Obstacle(ObstacleKind.BUS, lane = 1, x = 0.5f))
            hits += world.update(0.01f)
            world.update(Tuning.INVULNERABLE_AFTER_HIT)
        }
        assertTrue(world.isOver)
        assertEquals(GameEvent.Wrecked, hits.last())
        val distance = world.distance
        world.perform(PlayerAction.JUMP)
        assertTrue(world.update(1f).isEmpty(), "nothing happens after the game is over")
        assertEquals(distance, world.distance)
    }

    @Test
    fun `an idle player is eventually wrecked by traffic`() {
        val world = world()
        val events = world.runUntil(600f) { world.isOver }
        assertTrue(world.isOver)
        assertTrue(events.filterIsInstance<GameEvent.Hit>().isNotEmpty())
        assertFalse(world.score == 0)
    }

    @Test
    fun `old obstacles are removed once passed`() {
        val world = world()
        world.place(Obstacle(ObstacleKind.COW, lane = 0, x = 1f))
        world.runUntil(2f)
        assertTrue(world.obstacles.none { it.kind == ObstacleKind.COW && it.lane == 0 && it.x < Tuning.DESPAWN_BEHIND })
    }
}
