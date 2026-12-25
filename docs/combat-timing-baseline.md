# Combat timing baseline (2026-12-26 02:16 CST)

Actual Unity WebGL QA build `ca7e93f3cfb4` from production source `2d21996332195d123ddafca8867da7bdd11cb2bc` plus QA-only trace. The test drives the actual controller with deterministic 25 ms simulated intervals in an isolated offline guest, not physical phone input, rendering latency or a human playtest. Full mobile WebGL QA passed, including the three-stage continuous mine, armor transition, real payout, art and merchant regression. No changes to combat parameters or production deployment.

| Measure | Result | Samples |
|---|---:|---:|
| Attack start to first damage | 0.200 s | 13 |
| Attack start to second damage | 0.675 s | 6 |
| Attack start to third damage | 1.525 s | 3 |
| Full combo exit without dodge cancellation | 1.85–2.20 s | 4 |
| Hit-stop (first and second) | 0.050 s | 19 |
| Hit-stop (third) | 0.100 s | 3 |
| Dodge window on/off after roll start | 0.025 / 0.300 s | 24 |
| Roll exit | 0.750–0.775 s | 24 |

292 trace events, 19 combo starts including same-frame restarts. The scripted route cleared in 75.327 s simulation time, 81 HP, 8 ore and 12 gold payout; this is not a human completion time. First-to-second damage difference 0.475 s; second-to-third 0.850 s. Consider a shorter second-to-third bridge and more intentional recovery/cancel choices, retaining a meaningful heavy finisher and actual hit-confirm feedback. Run the same trace again before and after tuning, then verify ordinary mobile touch inputs and live play.

Dragon Nest's official [March 2023 patch notes](https://us.dragonnest.com/News/Notice/all/1069) establish examples of dodge/dash/skill follow-ups, launches and connected skills, but not comparable measured frame times. Our fixed-step measurement does not establish Dragon Nest's timing or a quality equivalence. Until appropriate matched reference footage and real-device testing are available, use the official design reference qualitatively, not a fabricated numeric comparison.

Reproduce with `SKYPORT_QA_TAG` set to the tagged QA build and `python tools/playtest/verify_combat_timing.py`. Run only against the isolated QA build; the trace is excluded from release builds. Detailed JSON is saved in the corresponding MobileBrowser QA folder.

## First controlled improvement (2026-12-26 02:45 CST)

Candidate QA `b75f605ac6a7`: shortened only committed triple-combo frames 26–44, easing speed from 1.14 to a peak 2.08 and back before the third contact. Kept the authored root curve, contact frames, active hit windows, hit-stop, skill and dodge rules. Same full WebGL QA passed; 269 trace events, 20 combo starts, 23 measured dodges.

| Measure | Baseline | Candidate |
|---|---:|---:|
| First hit | 0.200 s | 0.200 s (13) |
| Second hit | 0.675 s | 0.675 s (8) |
| Third hit | 1.525 s | 1.325 s (3) |
| Second → third, median | 0.850 s | 0.650 s (-23.5%) |
| Full combo exit, median | 2.20 s | 2.00 s (5) |
| Hit-stop (light/heavy) | 0.050/0.100 s | 0.050/0.100 s |
| Dodge window on / off | 0.025/0.300 s | 0.025/0.300 s |

The scripted mine route reached payout with full HP in 71.752 simulated seconds and the same 8 ore + 12 gold. This is one deterministic fixture; the health/time difference does not establish a human difficulty or retention improvement. Input feel and visible animation quality still need ordinary device play. Also corrected the separate headless mine HUD contract's stale fixture to link TideSkillRules and WeaponProgression, and verified all rank-pip positions at ranks 0/1/2/3/-1. This addresses the real prior CI compile failure, not a production HUD change.