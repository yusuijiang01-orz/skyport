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
## Ordinary mobile-shaped manual input (2026-12-26 03:17 CST)

QA build with read-only `ManualTrace` (all calls compiled out of formal builds), ordinary guest in 844×390 Chromium touch mode, no gameplay QA commands or injected save. Two parcel deliveries paid for the sword before entering the actual mine. `SKYPORT_QA_MANUAL=1` enables the added ordinary touch test in `verify_normal_growth_loop.py`. QA result `542c38ef045b`, full normal guest growth and checkpoint regression passed.

Three separate touchscreen taps 90ms apart, manual mode `auto=0`; touch two observed chain 1 and touch three chain 2. First attack transition timestamp 42.270s; contacts 42.486, 42.910, 43.495s; first two contact windows missed, third really damaged the crawler for 2 at 43.496s. The roll touch 43.518s was accepted at 43.600s after hit-stop, canceling the third attack at authored clip 1.570s. Next attack contact at 44.765s really damaged the other crawler for 1; Tide touch 44.786s buffered into a real `Combo`→`TideSkill` transition at 44.965s (clip 0.370). Tide→Roll at 45.567s after release. Player HP 100 on all these events. Actual Gale cast and post-reload safe checkpoint also passed. These are engine/browser wall-clock logs, not hardware touchscreen-to-display latency. Full operation sample is one successful route, not a repeatability or latency distribution.

The initial attempt without timely post-combo dodge was legitimately interrupted by a crawler at clip 0.319 before the Tide cancel window. Do not remove enemy interruption or grant arbitrary invulnerability to make test pass. The revised test rolls on successful hit and permits bounded retry after natural recovery, verifying it never changes state. This is actionable: design keeps defensiveness and skill timing relevant. Still missing physical-phone latency, aerial pursuit and diverse player testing; no claims of Dragon Nest parity. No release change from this QA-only instrumentation.
## 2026-12-26 03:45 CST - readable perfect-dodge counter
The original 0.8 s gameplay window now gives the existing manual attack button a transient gold rim; it retains the original icon and hit circle. The same eligibility predicate is used by gameplay and HUD: positive window, living target, less than 3.5 m horizontally, vertical reach, neutral movement, and an actionable player state. No damage buff is added and armour remains authoritative.
- Drawing contract: three stages across three canvas sizes, cue on/off, unchanged target; passed.
- Actual Unity QA WebGL revision 57b11f919375, controlled crawler perfect dodge then actual GUI click: player HP 100, 1.211708 m approach through actual travel, first strike dealt 2 exposed damage (crawler HP 3 to 1), rim disappeared on consumption. Range, moving input and expiry rejected in engine. Same QA full capital, crawler, Boss armour, continuous mine and payout regression passed.
- Ordinary guest simulated touch QA revision fbd257df70a1: two parcel deliveries paid for sword; manual three-tap, roll, Tide and Gale, progression and checkpoint passed. No forced gameplay commands in ordinary guest run.
- Screenshot paths: LocalPreviewQA/MobileBrowser-counter-cue-20261226-0344/crawler-dodge.png and crawler-counter-confirm.png. Controlled actual WebGL, not a physical handset or Dragon Nest matched timing measurement.
- Remaining gap: counter approach currently uses the existing quick displacement rather than a separately animated lunge. Real handset input responsiveness and independent comparison to Dragon Nest remain unverified.

## 2026-12-26 04:18 CST - animated counter approach
Replace the original one-frame approach with a separate 0.18 s CounterStep state. A sampled half-stride from the authored Run clip plus a sword-arm preparation pose (actual bones and elbow solve) blends into the original melee strike. Each frame consumes only its eased incremental movement through the existing collision controller. A blocked frame cannot accumulate displacement. Input can buffer further combo taps, while the original damage, exposed window and armor rules stay unchanged. The cue also rejects an obstructed mine approach.
- Unity actual WebGL QA b5929f89a2f1: controlled perfect-dodge, actual GUI attack click. First 25 ms moved 0.0639278 m, after 100 ms 0.7097324 m; approach goal 1.217407 m. No damage during approach. Original melee dealt 2, HP100, final displacement 1.211708 m. Closed gate cue rejection and existing full mine / boss / city regression passed.
- Real ordinary guest browser touch QA bf860af64884: deliveries, sword purchase, three-tap strike, dodge, Tide, Gale and checkpoint passed. Actual intermediate frame crawler-counter-step.png, plus ready/impact screenshots in LocalPreviewQA/MobileBrowser-counter-step-20261226-0416.
- Uses existing Run asset for strides plus new procedural upper-body pose and action state, not a newly authored mocap clip. The moving counter adds up to 0.18 s before melee contact instead of a snap; no extra invulnerability. Physical handset responsiveness / human taste and full airborne combo depth remain unverified.

## 2026-12-26 04:53 CST - manual airborne downslash
Mine only: one manual air strike per original jump, using existing Air clip lower-body pose plus new articulated spine, sword-arm IK and downward blade path. Contact at 0.12 s of the 0.30 s action; no airborne attack hitstop or gravity extension. Original first-hit damage/armor gates apply, shorter 1.95 m reach, actual mine wall check, unchanged jump immunity, no automatic aerial repeat. This is the first aerial attack, not a multi-attack juggle or new motion-capture asset.
- First QA 73643ed89701: controlled click missed because the previous counter start was outside tighter aerial reach; corrected fixture, did not increase damage/reach. Retry 75b62769b26d actual GUI hit and landing passed, but pose had too horizontal a blade. Refined downward contact; actual final QA b997a3561836 passed: damage 1 at lift 1.025699 m and jump time 0.375 s, blade world forward.y -0.7744945, actual hit FX, HP100, landing 0.875 s. Repeated aerial input cannot hit twice, reverse-facing and locked gate miss, armored beast HP unchanged and armor cracks unchanged. Full city and continuous mine regression passed.
- Ordinary guest actual touch test: first retry reached air contact + land but post-landing Gale request was interrupted by crawler, then waiting without defense failed progression. Bounded normal roll/retry after enemy interruption instead. Final QA normal guest 693d662b2137 passed manual combos, air jump/strike/land (864 ms, HP100 at landing, one contact, no actual aerial damage in this particular natural run), earned Gale and checkpoint.
- Actual scene captures LocalPreviewQA/MobileBrowser-air-strike-downcut-20261226-0451/crawler-air-{rise,swing,contact,land}.png. Ceiling beam intrudes into upper camera framing near gate at jump apex; camera and multi-hit aerial follow-up still need polish. No physical phone or matched reference measurements.

## 2026-12-26 05:18 CST - mine airborne camera framing
Natural mine only: separate eye and aim lift from avatar lift, retaining 12% vertical eye travel and 38% aim travel. Ground framing and non-natural mine camera are unchanged; no changes to timber mesh, collision, jump or hit timing.
- Same fixture, 844x390 actual WebGL screenshots: baseline b997a3561836 vs candidate 676c1ace0ce6. In center top 545x70 strip, dark warm pixel share at swing 59.77% -> 0.42%, contact 67.70% -> 0.39%, land 0.40% -> 0.40%. This scene-specific pixel proxy is corroborated by visual inspection: original timber blocks upper view; candidate keeps avatar, enemy and gate visible. It does not measure all mine camera occlusions. Tool verify_mine_camera.py checks both attack phases and ground framing.
- Real full WebGL QA passed, same air damage=1, lift=1.025699, jump time=.375, landing=.875, bladeY=-.7744945 and armor / gate / full city / continuous route regression unchanged. Actual screenshots LocalPreviewQA/MobileBrowser-mine-camera-20261226-0513/crawler-air-{rise,swing,contact,land}.png.
- Ordinary touch guest c31c4df002b5 passed manual combat, air contact and landing 864ms at HP100, no aerial damage in that route, earned Gale and checkpoint. No physical phone test. Other mine camera positions and airborne combo depth remain open.

## 2026-12-26 05:56 CST - earned aerial pursuit
Native surviving crawlers only: an uncommitted second hit marks the existing launch impulse; the exposed first hit of a perfect-dodge counter also launches without increasing damage. During the true launch arc the crawler cannot start a new tell; committed warnings remain unaffected. Landing clears the state, applies a short .18s recovery, and existing armor / collision rules remain authoritative. Air strike against a launched target drives it down rather than re-launching; normal jump duration, damage, ranks and reward unchanged. Crawlers tuck all six articulated legs and tilt during launch. A cyan outline marks the original jump or air-attack circle while a reachable launched target is in view; no automatic target teleport, new touch region, or repeat airborne strike.
- First actual WebGL candidate 281fc26d52fe passed controlled two-tap launch and pursuit; ordinary guest e340469dcd16 manual combat/growth passed. However two normal-player pursuit attempts failed: first made two real hits into a committed tell and took damage, second missed after retreat. Keep this evidence, do not claim the initial design was readily accessible.
- Added exposed counter launch as a second, defensive route. Full actual QA 9bb4ae899226 passed: two actual GUI strikes launched crawler to .3225 m, hero jump .6318635 m with enemy .869375 m, actual air contact enemy .8381249 m and hero 1.025699 m, one damage and defeat, landing .875 s. Gate/range cue rejection, launch expiry on landing and preservation of committed warning passed; counter HP3->1 plus launch, armor and continuous mine/city all passed.
- Ordinary fresh guest real touch 2d57f0e30502: two deliveries fund the sword, directional drag, timed roll on observed crawler tell, actual perfect dodge, attack -> counter launch dealt 2, jump .068 s after launch, manual airborne attack dealt 1, landed in 868 ms with HP100 throughout. First attempt, no QA placement/health change or auto fight. Earned Gale and checkpoint passed. QA observer logs are only instrumentation; all gameplay uses actual input. Controlled screenshots crawler-pursuit-{launch,jump,contact}.png and normal 08f-real-air-pursuit.png. This is a short conditional launch follow-up, not an unlimited juggle, full class system or physical-phone result.
