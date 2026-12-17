package com.rhasan.riksharace

import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.Texture
import com.badlogic.gdx.graphics.g2d.GlyphLayout
import com.badlogic.gdx.graphics.g2d.SpriteBatch
import com.badlogic.gdx.utils.Align
import com.rhasan.riksharace.logic.GameSession
import com.rhasan.riksharace.logic.Obstacle
import com.rhasan.riksharace.logic.Phase
import com.rhasan.riksharace.view.Layout
import com.rhasan.riksharace.view.Particles

/** Draws a [GameSession] with the generated art. */
class GameRenderer(private val assets: Assets, private val batch: SpriteBatch) {
    private val layout = GlyphLayout()
    private val scale = Layout.SPRITE_SCALE

    fun draw(session: GameSession, particles: Particles, viewWidth: Float, animTime: Float) {
        val world = session.world
        drawBackground(world.distance, viewWidth)
        drawEntities(session, animTime)
        drawParticles(particles)
        drawHud(session, viewWidth)
    }

    private fun drawBackground(distance: Float, width: Float) {
        batch.setColor(Color.WHITE)
        batch.draw(assets.sky, -50f, Layout.ROAD_TOP, width + 100f, Layout.HEIGHT - Layout.ROAD_TOP + 50f)
        tile(assets.skyline, Layout.SKYLINE_BOTTOM, distance, Layout.SKYLINE_PARALLAX, width, Layout.SKYLINE_SCALE)
        tile(assets.shops, Layout.SHOPS_BOTTOM, distance, Layout.SHOPS_PARALLAX, width)
        batch.setColor(0.55f, 0.47f, 0.38f, 1f)
        batch.draw(assets.pixel, -50f, -50f, width + 100f, Layout.ROAD_BOTTOM + 50f)
        batch.setColor(Color.WHITE)
        tile(assets.road, Layout.ROAD_BOTTOM, distance, 1f, width)
    }

    /** Draws a horizontally repeating texture scrolled by the distance travelled. */
    private fun tile(
        texture: Texture, bottom: Float, distance: Float, parallax: Float, width: Float, scale: Float = 1f,
    ) {
        val w = texture.width * scale
        val offset = Layout.tileOffset(distance, parallax, w)
        val drawWidth = width + 100f
        batch.draw(
            texture, -50f, bottom, drawWidth, texture.height * scale,
            (offset / w), 1f, (offset + drawWidth) / w, 0f,
        )
    }

    private fun drawEntities(session: GameSession, animTime: Float) {
        val world = session.world
        val rickshaw = world.rickshaw
        // Far lanes first so nearer things overlap them; flat hazards under everything.
        val obstacles = world.obstacles
        obstacles.filter { Layout.isFlat(it.kind) }.forEach(::drawObstacle)

        val solid = obstacles.filter { !Layout.isFlat(it.kind) }.sortedByDescending { it.lane }
        var rickshawDrawn = false
        for (obstacle in solid) {
            if (!rickshawDrawn && obstacle.lane < rickshaw.lanePosition) {
                drawRickshaw(session, animTime)
                rickshawDrawn = true
            }
            drawObstacle(obstacle)
        }
        if (!rickshawDrawn) drawRickshaw(session, animTime)
    }

    private fun drawObstacle(obstacle: Obstacle) {
        if (obstacle.consumed && obstacle.kind.isPickup) return
        val tex = assets.texture(Layout.spriteName(obstacle.kind))
        val x = Layout.screenXForRear(obstacle.x)
        val flat = Layout.isFlat(obstacle.kind)
        val y = Layout.laneBaseY(obstacle.lane.toFloat()) + if (flat) 6f else -4f
        if (obstacle.consumed) batch.setColor(0.6f, 0.6f, 0.6f, 1f)
        batch.draw(tex, x, y, tex.width * scale, tex.height * scale)
        batch.setColor(Color.WHITE)
    }

    private fun drawRickshaw(session: GameSession, animTime: Float) {
        val rickshaw = session.world.rickshaw
        val baseY = Layout.laneBaseY(rickshaw.lanePosition) - 4f
        val lift = Layout.metresToPixels(rickshaw.height)
        val tex = assets.rickshawFrames[
            if (session.phase == Phase.PLAYING) (animTime * 12f).toInt() % assets.rickshawFrames.size else 0
        ]
        val w = tex.width * scale
        val h = tex.height * scale
        val x = Layout.RICKSHAW_X - w / 2

        // shadow on the road
        val shadow = 1f - rickshaw.height / 3f
        batch.setColor(0f, 0f, 0f, 0.3f * shadow)
        batch.draw(assets.pixel, x + 8f, baseY + 2f, (w - 16f) * shadow, 6f)
        batch.setColor(Color.WHITE)

        val blink = rickshaw.isInvulnerable && !rickshaw.isWrecked && (rickshaw.invulnerableFor * 14f).toInt() % 2 == 1
        if (blink) return
        if (rickshaw.isWrecked) {
            batch.setColor(0.75f, 0.7f, 0.7f, 1f)
            batch.draw(tex, x, baseY, w / 2, 0f, w, h, 1f, 1f, -14f, 0, 0, tex.width, tex.height, false, false)
        } else {
            val tint = 1f - rickshaw.damageFraction * 0.35f
            batch.setColor(1f, tint, tint, 1f)
            batch.draw(tex, x, baseY + lift, w, h)
        }
        batch.setColor(Color.WHITE)
    }

    private fun drawParticles(particles: Particles) {
        for (p in particles.items) {
            batch.setColor(p.r, p.g, p.b, p.alpha)
            batch.draw(assets.pixel, p.x - p.size / 2, p.y - p.size / 2, p.size, p.size)
        }
        batch.setColor(Color.WHITE)
    }

    private fun drawHud(session: GameSession, width: Float) {
        val world = session.world
        val top = Layout.HEIGHT - 16f
        if (session.phase != Phase.READY) {
            // damage bar
            val barW = 180f
            val barH = 14f
            label("DAMAGE", 16f, top, 1.1f)
            batch.setColor(0f, 0f, 0f, 0.6f)
            batch.draw(assets.pixel, 14f, top - 38f, barW + 4f, barH + 4f)
            val f = world.rickshaw.damageFraction
            batch.setColor(0.2f + 0.8f * f, 0.85f - 0.65f * f, 0.25f, 1f)
            batch.draw(assets.pixel, 16f, top - 36f, barW * f, barH)
            batch.setColor(Color.WHITE)
            label("${world.score} m", width - 16f, top, 1.4f, Align.right)
            label("BEST ${maxOf(session.best, world.score)}", width - 16f, top - 26f, 1f, Align.right)
        }
        when (session.phase) {
            Phase.READY -> {
                panel(width)
                label("RIKSHA RACE", width / 2, 300f, 3f, Align.center, Color.YELLOW)
                label("Swipe up or down to change lanes", width / 2, 245f, 1.3f, Align.center)
                label("Tap to jump potholes, puddles and cows", width / 2, 220f, 1.3f, Align.center)
                label("Grab the orange kits to repair", width / 2, 195f, 1.3f, Align.center)
                label("Tap to start", width / 2, 150f, 1.7f, Align.center, Color.YELLOW)
                if (session.best > 0) label("Best: ${session.best} m", width / 2, 115f, 1.2f, Align.center)
            }
            Phase.OVER -> {
                panel(width)
                label("WRECKED!", width / 2, 290f, 3f, Align.center, Color.ORANGE)
                label("You rode ${world.score} m", width / 2, 230f, 1.7f, Align.center)
                val best = if (session.isNewRecord) "New best!" else "Best: ${session.best} m"
                label(best, width / 2, 195f, 1.4f, Align.center, if (session.isNewRecord) Color.YELLOW else Color.WHITE)
                if (session.timeOver >= GameSession.RESTART_DELAY) {
                    label("Tap to ride again", width / 2, 140f, 1.5f, Align.center, Color.YELLOW)
                }
            }
            Phase.PLAYING -> Unit
        }
    }

    private fun panel(width: Float) {
        batch.setColor(0f, 0f, 0f, 0.55f)
        batch.draw(assets.pixel, width / 2 - 260f, 90f, 520f, 240f)
        batch.setColor(Color.WHITE)
    }

    private fun label(
        text: String, x: Float, y: Float, size: Float,
        align: Int = Align.left, color: Color = Color.WHITE,
    ) {
        val font = assets.font
        font.data.setScale(size)
        font.color = Color.BLACK
        layout.setText(font, text, Color.BLACK, 0f, align, false)
        font.draw(batch, layout, x + 2f, y - 2f)
        layout.setText(font, text, color, 0f, align, false)
        font.draw(batch, layout, x, y)
    }
}
