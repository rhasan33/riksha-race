package com.rhasan.riksharace.view

import kotlin.random.Random

/** A small particle on screen: sparks from crashes, smoke from a damaged rickshaw. */
class Particle(
    var x: Float,
    var y: Float,
    var vx: Float,
    var vy: Float,
    val life: Float,
    val gravity: Float,
    val r: Float,
    val g: Float,
    val b: Float,
    val size: Float,
) {
    var age = 0f
    val alive: Boolean get() = age < life
    val alpha: Float get() = (1f - age / life).coerceIn(0f, 1f)
}

class Particles(private val random: Random = Random.Default) {
    private val _items = mutableListOf<Particle>()
    val items: List<Particle> get() = _items

    fun sparks(x: Float, y: Float, count: Int = 18) {
        repeat(count) {
            val hot = random.nextFloat()
            _items += Particle(
                x, y,
                vx = random.nextFloat() * 360f - 120f,
                vy = random.nextFloat() * 300f + 60f,
                life = 0.4f + random.nextFloat() * 0.4f,
                gravity = -900f,
                r = 1f, g = 0.6f + 0.4f * hot, b = 0.2f * hot,
                size = 3f + random.nextFloat() * 3f,
            )
        }
    }

    fun smoke(x: Float, y: Float) {
        val shade = 0.25f + random.nextFloat() * 0.2f
        _items += Particle(
            x, y,
            vx = -60f - random.nextFloat() * 40f,
            vy = 30f + random.nextFloat() * 30f,
            life = 0.8f + random.nextFloat() * 0.5f,
            gravity = 0f,
            r = shade, g = shade, b = shade,
            size = 6f + random.nextFloat() * 6f,
        )
    }

    fun update(dt: Float) {
        for (p in _items) {
            p.age += dt
            p.vy += p.gravity * dt
            p.x += p.vx * dt
            p.y += p.vy * dt
        }
        _items.removeAll { !it.alive }
    }

    fun clear() = _items.clear()
}
