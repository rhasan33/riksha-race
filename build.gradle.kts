buildscript {
    // The Android Gradle Plugin is only put on the classpath when the Android
    // module is part of the build (see settings.gradle.kts).
    if (findProject(":android") != null) {
        repositories {
            google()
            mavenCentral()
        }
        dependencies {
            classpath(libs.android.gradle.plugin)
        }
    }
}

plugins {
    alias(libs.plugins.kotlin.jvm) apply false
    alias(libs.plugins.kotlin.android) apply false
}
