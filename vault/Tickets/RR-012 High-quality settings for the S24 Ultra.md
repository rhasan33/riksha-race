---
id: RR-012
title: High-quality settings for the S24 Ultra
status: done
area: art
created: 2026-12-17
updated: 2026-12-17
tags: [ticket, art]
---
# RR-012 High-quality settings for the S24 Ultra

**Status:** Done

## What
Render scale 1, MSAA 4x, 2048-4096 shadows, SSAO, HDR, 2K textures; hold 60 fps on the phone.

## Commits
- `959cac6`

## Related
- [[RR-007 NFS-style chase camera and landscape]]

## Log
- 2026-12-17: ticket created.
- 2026-12-17: 4K soft shadows, 3 cascades to 120 m, SSAO, anisotropic x8. In art preview 1; fps on the phone not measured yet.
- 2026-12-17: Look approved on the phone. Measured ~40 fps avg (half the frames at 60, rest at 30, worst 33 ms). Performance follow-up in RR-021.
