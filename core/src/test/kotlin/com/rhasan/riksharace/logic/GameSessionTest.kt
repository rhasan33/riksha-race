package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertNotSame
import org.junit.jupiter.api.Assertions.assertSame
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test
import kotlin.random.Random

class GameSessionTest {
    private class MemoryStore(var value: Int = 0) : ScoreStore {
        override fun load() = value
        override fun save(score: Int) {
            value = score
        }
    }

    private val store = MemoryStore()
    private var seed = 0
    private val session = GameSession(HighScore(store)) { GameWorld(Random(seed++)) }

    private fun wreck() {
        repeat(3) {
            session.world.place(Obstacle(ObstacleKind.BUS, lane = session.world.rickshaw.occupiedLane, x = 0.5f))
            session.update(0.01f)
            if (session.phase == Phase.PLAYING) session.update(Tuning.INVULNERABLE_AFTER_HIT)
        }
    }

    @Test
    fun `waits on the title screen until the first touch`() {
        assertEquals(Phase.READY, session.phase)
        session.update(1f)
        assertEquals(0f, session.world.distance)
        session.input(PlayerAction.JUMP)
        assertEquals(Phase.PLAYING, session.phase)
        assertFalse(session.world.rickshaw.isAirborne, "the starting tap does not jump")
    }

    @Test
    fun `maps events to sounds`() {
        session.input(PlayerAction.JUMP)
        session.input(PlayerAction.STEER_UP)
        session.input(PlayerAction.JUMP)
        val frame = session.update(0.01f)
        assertEquals(listOf(Sfx.BELL, Sfx.JUMP), frame.sounds)
        assertEquals(Sfx.CRASH, GameSession.soundFor(GameEvent.Hit(ObstacleKind.COW, 10f)))
        assertEquals(Sfx.REPAIR, GameSession.soundFor(GameEvent.Repaired))
        assertEquals(Sfx.GAME_OVER, GameSession.soundFor(GameEvent.Wrecked))
    }

    @Test
    fun `a vehicle ahead in the same lane honks once`() {
        session.input(PlayerAction.JUMP)
        session.world.place(Obstacle(ObstacleKind.BUS, lane = 1, x = 10f))
        assertTrue(Sfx.HORN in session.update(0.01f).sounds)
        assertFalse(Sfx.HORN in session.update(0.01f).sounds)
    }

    @Test
    fun `vehicles in other lanes or far away do not honk`() {
        session.input(PlayerAction.JUMP)
        session.world.place(Obstacle(ObstacleKind.CNG, lane = 0, x = 10f))
        session.world.place(Obstacle(ObstacleKind.CNG, lane = 1, x = 30f))
        assertFalse(Sfx.HORN in session.update(0.01f).sounds)
    }

    @Test
    fun `game over records a new best score`() {
        session.input(PlayerAction.JUMP)
        session.update(5f)
        wreck()
        assertEquals(Phase.OVER, session.phase)
        assertTrue(session.isNewRecord)
        assertEquals(session.world.score, store.value)
        assertEquals(store.value, session.best)
    }

    @Test
    fun `restart is ignored briefly, then starts a fresh run`() {
        session.input(PlayerAction.JUMP)
        wreck()
        val old = session.world
        session.input(PlayerAction.JUMP)
        assertEquals(Phase.OVER, session.phase)
        assertSame(old, session.world)

        session.update(GameSession.RESTART_DELAY)
        session.input(PlayerAction.JUMP)
        assertEquals(Phase.PLAYING, session.phase)
        assertNotSame(old, session.world)
        assertEquals(0f, session.world.rickshaw.damage)
        assertFalse(session.isNewRecord)
    }

    @Test
    fun `a worse score is not a new record`() {
        store.value = 1_000_000
        val session = GameSession(HighScore(store)) { GameWorld(Random(1)) }
        session.input(PlayerAction.JUMP)
        repeat(3) {
            session.world.place(Obstacle(ObstacleKind.BUS, lane = 1, x = 0.5f))
            session.update(0.01f)
            session.update(Tuning.INVULNERABLE_AFTER_HIT)
        }
        assertEquals(Phase.OVER, session.phase)
        assertFalse(session.isNewRecord)
        assertEquals(1_000_000, session.best)
    }
}
