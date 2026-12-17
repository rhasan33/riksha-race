package com.rhasan.riksharace

import com.badlogic.gdx.ApplicationAdapter
import com.badlogic.gdx.utils.ScreenUtils

/** Entry point shared by every platform launcher. */
class RikshaRaceGame : ApplicationAdapter() {
    override fun render() {
        ScreenUtils.clear(0.53f, 0.81f, 0.92f, 1f)
    }
}
