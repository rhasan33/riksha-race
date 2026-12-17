# Riksha Race

A 3D endless runner for Android, made with Unity. Pedal a cycle
rickshaw up a busy Dhaka street, dodge buses, CNGs, cows, potholes and
puddles, and see how far you get before your rickshaw is wrecked.

<p>
  <img src="docs/screenshots/lakeside.jpg" alt="Racing past the lake with flowering trees and a railing on the right" width="585">
</p>
<table>
  <tr>
    <td><img src="docs/screenshots/flyover.jpg" alt="Passing a bus under a flyover" width="390"></td>
    <td><img src="docs/screenshots/title.jpg" alt="Title screen under a flyover" width="390"></td>
  </tr>
</table>

## How to play

- **Swipe left or right** to change lanes.
- **Tap** (or swipe up) to jump. Jumping clears potholes, puddles and cows, but not buses or CNGs.
- Every hit fills the damage bar. Buses hurt most, puddles least.
- Grab the **orange repair kits** to fix some damage.
- Your speed keeps rising. When the damage bar is full, the run is over.
- Score is the distance you rode, in metres. Your best score is saved.

In the editor, use the arrow keys (or A/D) to change lanes and Space to jump.

## Open and run

1. Install Unity 6000.7.1f1 with **Android Build Support** (OpenJDK, Android SDK & NDK Tools).
2. In Unity Hub, choose **Add > Add project from disk** and pick this folder.
3. Open `Assets/Scenes/Main.unity` and press Play.

## Build the APK

From the menu: **Riksha Race > Build Android APK**, or from a terminal:

```sh
Unity -batchmode -projectPath . -executeMethod RikshaRace.EditorTools.BuildAndroid.Run -quit -logFile -
```

The APK is written to `Builds/riksha-race.apk`. Copy it to an Android phone
(Android 7.0 or newer, arm64) and open it to install.

## Tests

The game rules live in a plain C# assembly with no Unity dependency and are
covered by edit-mode tests, including a bot that must survive three minutes at
top speed to prove every course is clearable:

```sh
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile -
```

## How the scene is made

There are no hand-placed objects. `Assets/Editor/ProjectSetup.cs`
(**Riksha Race > Set Up Project**) generates the URP pipeline, the materials,
the post-processing and the `Main` scene. At runtime the street and buildings
are assembled from primitives with physically based materials. The rickshaw,
bus, CNG, cow, trees and pedestrians use the real 3D models in `Assets/Models`
when present, and fall back to primitive-built ones otherwise.

| Path | What it holds |
| --- | --- |
| `Assets/Scripts/Logic` | Game rules: rickshaw, obstacles, spawner, world, session, gestures. |
| `Assets/Tests/EditMode` | NUnit tests for the rules. |
| `Assets/Scripts/Game` | 3D models, street, camera, effects, HUD and input. |
| `Assets/Editor` | Project setup and Android build. |
| `Assets/Models` | 3D models from Sketchfab (CC BY 4.0); authors and links in [`Assets/Models/CREDITS.md`](Assets/Models/CREDITS.md). |
| `Assets/Textures` | CC0 textures and sky from [Poly Haven](https://polyhaven.com), see `CREDITS.md`. |
| `Assets/Audio` | Sound effects and music, synthesized by `tools/gen_audio.py`. |
| `tools/` | `fetch_textures.py` downloads the textures; `gen_audio.py` makes the sounds. |
