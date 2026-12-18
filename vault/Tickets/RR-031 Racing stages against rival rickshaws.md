---
id: RR-031
title: Racing stages against rival rickshaws
status: in-progress
area: code
created: 2026-12-19
updated: 2026-12-19
tags: [ticket, code]
---
# RR-031 Racing stages against rival rickshaws

**Status:** In progress

## What
Turn the endless run into a race with several stages. Each stage is a set course with a start, a finish line and AI rival rickshaws; you race to finish ahead of them. Show position (1st of 5), a countdown start, a stage-complete screen with stars, and unlock the next stage. Stage 1 is Khilgaon, later stages use the other road types. The wreck rule stays: a fully damaged rickshaw ends the race. Rivals drive the same lanes and obey the same fairness rule (one free lane). Logic in the pure-C# assembly with tests.

## Commits
- `36cb4f7` stages
- `a2b0ca4` race, rivals, positions, stars
- `f7fc4e7` stage progress
- `26bc888` race session (stage menu, countdown, pause, results, unlocking); sounds tick, go, finish

## Interface for the street and rival art (Assets/Scripts/Logic)
- `Stages.All`: `StageDef` with `Name`, `Theme` (`RoadTheme.Khilgaon/Lakeside/ShopStreet`), `Length` (m), `RivalCount`, `RivalPace`.
- `new Race(stage, random)`; call `race.Perform(action)` and `race.Update(dt)` each frame (it steps the player's `World` itself once the countdown ends). `Update` returns `RaceEvent`s (CountdownTick 3/2/1, Go, Overtook, Overtaken, RivalFinished, PlayerFinished); `WorldEvents` holds the usual `GameEvent`s for sounds and effects.
- Read `race.Phase` (Countdown, Racing, Finished, Wrecked), `CountdownLeft`, `Position` (1 is first), `Progress` (0 to 1), `PlayerDistance`, `Stars`, `FinishPosition`.
- Rivals: `race.Rivals` each with `Index`, `Lane`, `Distance` (same road coordinate as `World.Distance`), `Finished`. Draw each rival at its `Distance` with lane smoothing like the player; the finish line is at `Stage.Length`.
- `StageProgress(IStageStore)` keeps unlocked stages and best stars. Next up on the code side: GameSession and HUD wiring, and a PlayerPrefs store.

## Session for the game and HUD
`RaceSession(StageProgress, Func<StageDef, Race>)` replaces `GameSession` for the racing game. `Flow` is StageSelect, Countdown, Racing, Paused or Results. Call `SelectStage`, `Start`, `Pause`/`TogglePause`, `Input(action)` and `Update(dt)`, which returns a `RaceFrame` with `RaceEvents`, `WorldEvents` and `Sounds`. After a race: `Won`, `Race.Stars`, `Race.FinishPosition`, `UnlockedNextStage`, `HasNextStage`, `NextStage()`, `BackToMenu()`. Sounds `Tick`, `Go`, `Finish` are the last three in the `Sfx` list (ProjectSetup loads tick.wav, go.wav, finish.wav).
Still to do: GameBootstrap and Hud switch from `GameSession` to `RaceSession` (position badge, countdown, finish line, stage menu, results with stars), and a PlayerPrefs stage store.

## Related
- [[RR-025 Several road types in one run]]
- [[RR-026 HUD and controls from the reference]]

## Log
- 2026-12-19: ticket created from the owner's message.
- 2026-12-19: Logic for stages, the race and progress is done and tested (pending a Mac run). Session and HUD wiring next.
- 2026-12-19: RaceSession and sounds written and tested; waiting for a Mac compile and test run.
