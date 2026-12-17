import org.jetbrains.kotlin.gradle.dsl.JvmTarget

plugins {
    id("com.android.application")
    alias(libs.plugins.kotlin.android)
}

val natives: Configuration by configurations.creating

android {
    namespace = "com.rhasan.riksharace"
    compileSdk = 35

    defaultConfig {
        applicationId = "com.rhasan.riksharace"
        minSdk = 24
        targetSdk = 35
        versionCode = 1
        versionName = "0.1.0"
    }

    sourceSets {
        getByName("main") {
            assets.srcDir(rootProject.file("assets"))
            jniLibs.srcDir(layout.buildDirectory.dir("gdx-natives"))
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    buildTypes {
        getByName("release") {
            isMinifyEnabled = false
            // Signed with the debug key so CI can produce an installable APK
            // without a private keystore.
            signingConfig = signingConfigs.getByName("debug")
        }
    }
}

kotlin {
    compilerOptions {
        jvmTarget.set(JvmTarget.JVM_17)
    }
}

dependencies {
    implementation(project(":core"))
    implementation(libs.gdx.backend.android)
    listOf("armeabi-v7a", "arm64-v8a", "x86", "x86_64").forEach { abi ->
        natives(variantOf(libs.gdx.platform) { classifier("natives-$abi") })
    }
}

// libGDX ships its native libraries inside jars; unpack them where the
// Android build expects JNI libraries.
val copyAndroidNatives by tasks.registering {
    val outDir = layout.buildDirectory.dir("gdx-natives")
    inputs.files(natives)
    outputs.dir(outDir)
    doLast {
        natives.resolvedConfiguration.resolvedArtifacts.forEach { artifact ->
            val abi = artifact.classifier!!.removePrefix("natives-")
            copy {
                from(zipTree(artifact.file))
                into(outDir.get().dir(abi))
                include("*.so")
            }
        }
    }
}

tasks.matching { it.name.startsWith("merge") && it.name.endsWith("JniLibFolders") }
    .configureEach { dependsOn(copyAndroidNatives) }
