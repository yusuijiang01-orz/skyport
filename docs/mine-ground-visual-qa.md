# Mine floor visual acceptance — 2026-12-26

The existing route, nav grid, collisions, controls and rock/crystal materials
remain unchanged. The original flat dirt uses a 512px albedo with little
visible variation under blue baked vertex lighting. The original generated
earth-detail-base tile has embedded angular gravel, fine soil and contact
shading; the existing shader uses material-specific reflected light for dirt
only. No added draw calls, lights, real-time shadows or texture samplers. The
original earth texture remains as a fallback and for QA comparison.

Reproduce: `python tools/natural-mine/build_earth_detail.py` (Pillow).
Actual mobile-format Unity WebGL QA candidate `06a2f5930ca3`, 844 x 390
touch-enabled desktop Chromium. `mine-run-ground-original.png` and
`mine-run-ground-refined.png` toggle only the soil material in the same
frozen actual game scene, camera (220.03, 2.35, -15.60), hero local (0,0,-13).

* Floor crop (120,265,370,376): mean luma 30.00 → 42.67; luma standard
  deviation 1.75 → 7.28, rock control RGB absolute mean difference 0.
* Orange crystal-spitter warning remains legible.
* Full actual controller mine route passed: three areas, both new Boss
  rigs, armor transition, HP100 at exit (lowest 92), cash21 and ore8,
  followed by commission/training. No navigation changes.
* Regular isolated guest using touch: two deliveries, sword purchase,
  three manual attacks with real damage, roll/Tide, aerial strike/land
  in 864ms, Gale and checkpoint passed (`dcf5fabb2e45`).
* Still not physical iPhone QA or commercial art parity. Character and
  prop ground contact shadows and rail material need further attention.

QA-only switches are excluded from normal builds.
