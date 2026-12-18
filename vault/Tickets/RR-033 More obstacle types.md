---
id: RR-033
title: More obstacle types
status: review
area: code
created: 2026-12-19
updated: 2026-12-19
tags: [ticket, code]
---
# RR-033 More obstacle types

**Status:** In review

## What
Add street obstacles beyond bus, CNG, rickshaw, cow, pothole and puddle: cyclists, handcarts, parked vans, street vendors, fallen crates, speed breakers and open manholes. Each has its own size, speed, damage and whether you can jump it. Tests extend the spawner and fairness suites.

## Commits
- `Goat`, `Dog`, `Handcart`, `RubbishPile` added to ObstacleKind with specs and spawner weights (see git log)

## Related
- [[RR-032 Moving cows and goats]]

## Log
- 2026-12-19: ticket created from the owner's message.
- 2026-12-19: Logic kinds added (goat 12 dmg, dog 6, handcart 20 and 1.5 m/s, rubbish pile 10). 3D models next; Models.Build falls back to the repair-kit model until then. Fairness bot test needs a Mac run.
- 2026-12-19: Goat, dog, handcart and rubbish pile shown in preview 6; 130 tests pass on the Mac.
