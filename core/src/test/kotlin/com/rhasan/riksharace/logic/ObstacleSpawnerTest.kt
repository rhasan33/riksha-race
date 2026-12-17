package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test
import kotlin.random.Random

class ObstacleSpawnerTest {
    @Test
    fun `spawns nothing before the first gap`() {
        val spawner = ObstacleSpawner(Random(1))
        assertTrue(spawner.update(distance = Tuning.MAX_GAP - 1f, difficulty = 0f, existing = emptyList()).isEmpty())
    }

    @Test
    fun `spawns a row ahead of the rickshaw and schedules the next`() {
        val spawner = ObstacleSpawner(Random(1))
        val row = spawner.update(distance = Tuning.MAX_GAP, difficulty = 0f, existing = emptyList())
        assertTrue(row.isNotEmpty())
        assertTrue(row.all { it.x == Tuning.SPAWN_AHEAD })
        assertTrue(spawner.nextSpawnDistance > Tuning.MAX_GAP)
    }

    @Test
    fun `gaps shrink as difficulty rises`() {
        repeat(50) { seed ->
            val easy = ObstacleSpawner(Random(seed)).gapFor(0f)
            val hard = ObstacleSpawner(Random(seed)).gapFor(1f)
            assertTrue(hard < easy)
            assertTrue(hard >= Tuning.MIN_GAP)
            assertTrue(easy <= Tuning.MAX_GAP + Tuning.GAP_JITTER)
        }
    }

    @Test
    fun `a row never fills every lane`() {
        val spawner = ObstacleSpawner(Random(7))
        var distance = 0f
        repeat(2000) {
            distance += 5f
            val row = spawner.update(distance, difficulty = 1f, existing = emptyList())
            assertTrue(row.size < Tuning.LANE_COUNT)
            assertEquals(row.size, row.map { it.lane }.toSet().size, "one obstacle per lane")
        }
    }

    @Test
    fun `lanes holding a vehicle stay blocked and one lane stays free`() {
        val bus = Obstacle(ObstacleKind.BUS, lane = 0, x = 30f)
        val spawner = ObstacleSpawner(Random(3))
        var distance = 0f
        repeat(500) {
            distance += 5f
            val row = spawner.update(distance, difficulty = 1f, existing = listOf(bus))
            assertTrue(row.none { it.lane == 0 })
            assertTrue(row.size <= 1)
        }
    }

    @Test
    fun `spawns nothing when vehicles block all but one lane`() {
        val existing = listOf(
            Obstacle(ObstacleKind.BUS, lane = 0, x = 30f),
            Obstacle(ObstacleKind.CNG, lane = 2, x = 10f),
        )
        val spawner = ObstacleSpawner(Random(3))
        assertTrue(spawner.update(Tuning.MAX_GAP, difficulty = 1f, existing = existing).isEmpty())
    }

    @Test
    fun `vehicles already passed do not block`() {
        val passed = Obstacle(ObstacleKind.BUS, lane = 0, x = -20f)
        val spawner = ObstacleSpawner(Random(11))
        var distance = 0f
        val lanes = mutableSetOf<Int>()
        repeat(300) {
            distance += 5f
            spawner.update(distance, difficulty = 0.5f, existing = listOf(passed)).forEach { lanes += it.lane }
        }
        assertTrue(0 in lanes)
    }

    @Test
    fun `produces a mix of hazards and occasional repair kits`() {
        val spawner = ObstacleSpawner(Random(42))
        var distance = 0f
        val kinds = mutableMapOf<ObstacleKind, Int>()
        repeat(3000) {
            distance += 30f
            spawner.update(distance, difficulty = 0.5f, existing = emptyList()).forEach {
                kinds[it.kind] = (kinds[it.kind] ?: 0) + 1
            }
        }
        assertEquals(ObstacleKind.entries.toSet(), kinds.keys)
        val total = kinds.values.sum()
        val repairShare = kinds.getValue(ObstacleKind.REPAIR_KIT).toFloat() / total
        assertTrue(repairShare in 0.03f..0.10f, "repair share was $repairShare")
    }
}
