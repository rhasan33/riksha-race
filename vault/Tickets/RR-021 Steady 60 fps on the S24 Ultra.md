---
id: RR-021
title: Steady 60 fps on the S24 Ultra
status: review
area: performance
created: 2026-12-17
updated: 2026-12-17
tags: [ticket, performance]
---
# RR-021 Steady 60 fps on the S24 Ultra

**Status:** In review

## What
First phone measurement: about 40 fps on average, half the frames at 60 and the rest at 30, worst frame 33 ms. Reach a steady 60 fps without a visible drop in quality: shadows 2K with 2 cascades, ambient occlusion tuned for mobile, merge more of the street into fewer draw calls. Measure again and show the owner before/after shots.

## Commits
- none yet

## Related
- [[RR-012 High-quality settings for the S24 Ultra]]
- [[RR-015 Real buildings, open shops and Bangla signboards]]

## Log
- 2026-12-17: ticket created after the first fps measurement.
- 2026-12-18: Measured 59.9 fps over 15 s on the S24 Ultra (2 of 885 frames slow). Shadows 2K / 2 cascades, half-resolution ambient occlusion. Re-measure after the Khilgaon art.
