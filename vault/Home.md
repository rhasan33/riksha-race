---
tags: [home]
---
# Riksha Race

Working memory for the game: read [[Next]] first, then this, the [[Board]], [[Rules]] and [[Decisions]] before starting a task.

## The game
3D endless runner through Dhaka traffic on Android, landscape, chase camera. The run ends when the rickshaw is fully damaged. Target device: Galaxy S24 Ultra. Look: realistic, Hatirjheel-inspired, "NFS level".

## Where things are
- Logic (pure C#): `Assets/Scripts/Logic`, tests in `Assets/Tests/EditMode`
- Runtime: `Assets/Scripts/Game`; editor setup and build: `Assets/Editor`
- Models and credits: `Assets/Models`; textures: `Assets/Textures`; sounds: `tools/gen_audio.py`
- Unity runs on the MacBook Pro in `~/Projects/riksha-race`; the APK is `Builds/riksha-race.apk`

## How to work a ticket
1. Take the next id after the highest on the [[Board]] for new work.
2. Set `status` (todo, in-progress, review, done) and add a dated line to its Log.
3. List commit hashes under Commits; link related tickets.
