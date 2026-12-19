---
tags: [ticket]
id: RR-036
status: in progress
---
# RR-036 Accelerator, brake and race feel

Owner (2026-12-19): "There should be something to accelerate and brake. Also it does not feel like a race."

## Done (Logic and HUD)
- `GameWorld.ManualThrottle` (on for every Race) and `SetPedals(accelerate, brake)`. Pedal 6 m/s², coast 1.5 m/s² down to 6 m/s, brake 5 m/s² down to 2 m/s, top speed 24 m/s. Brake wins.
- Slipstream: a second behind a rival in the same lane within 14 m gives top speed x1.1 (`Race.Drafting`). `Race.RivalCloseBehind` for the warning.
- `RaceSession.SetPedals`, `RaceHud.PedalAt(screenPos)` returning `Pedal.Accelerate/Brake/None`; BRAKE bottom-left, PEDAL bottom-right, banners for slipstream and rival behind.
- Rivals start in staggered rows; rubber-band +18% far behind, -10% far ahead; stage paces 0.88/0.94/1.0.

## For the Mac (Game)
- Every frame: loop all touches (any finger id), call `hud.PedalAt`, then `session.SetPedals(gas, brake)`. Keys: W/S.
- A finger that began on a pedal is not a swipe; swipes may come from any other finger.
- Visuals: puller stands/sits, dust and skid on braking, FOV and shake with speed, speed lines.
