package com.rhasan.riksharace.desktop

import com.badlogic.gdx.backends.lwjgl3.Lwjgl3Application
import com.badlogic.gdx.backends.lwjgl3.Lwjgl3ApplicationConfiguration
import com.rhasan.riksharace.RikshaRaceGame

/** Desktop launcher for quick testing; the window uses a phone-like landscape ratio. */
fun main() {
    val config = Lwjgl3ApplicationConfiguration().apply {
        setTitle("Riksha Race")
        setWindowedMode(1280, 600)
        useVsync(true)
        setForegroundFPS(60)
    }
    Lwjgl3Application(RikshaRaceGame(), config)
}
