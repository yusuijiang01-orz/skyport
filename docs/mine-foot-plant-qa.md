# Natural mine foot planting QA

2026-12-26. Original Mio rig/animation, no new character or commercial animation claim.

The original movement controller already scaled the clip by nominal speed, but acceleration, blocked movement, turns and uneven cave ground can make animated support feet slide or float. In the natural mine only, locomotion clip advancement now follows actual controller distance. No movement collision, speed, root height, damage, cooldown, or authored skill/roll/jump timing is changed.

MioRig.bytes calibration: the 30fps source Walk has 41 samples (1.252 m travel), Run 29 (4.815 m), each with alternating real support and swing. Run support is approximately frames 1–5 and 15–19; the genuine airborne interval is retained. Three low heel/middle/toe marker offsets were extracted from original vertices weighted >0.65 to Foot.L/R. The runtime locks one actual sole point during support, using the existing two-bone limb solver, releases on swing/turn/teleport or excessive reach, and applies bounded terrain adjustment plus a small pelvis correction. Skills, hurt, falling, jump and roll do not apply the locomotion solver.

Actual WebGL 373e41724ff5, mobile touch desktop Chrome:
- Actual controlled walk and run along slope and corners: 4.712 / 7.241 m traversed. 198 high-weight contact samples, 189 anchored samples. Summed horizontal residual to each acquired world anchor 12.0766 -> 0.5350 m (mean 6.39 -> 0.28 cm). Summed absolute marker height error against desired 6 mm floor clearance 3.6519 -> 0.0252 m. These are within the same sampled frames before/after IK, not whole-game foot-slide or performance claims.
- Identical guard pose and camera on slope at (224, .15, 6.20): left marker penetration -3.28 cm, right float +4.09 cm -> both +0.60 cm. Screenshots mine-feet-preview-off/on.png.
- Both native bosses and complete route passed unchanged, HP100/min92, 65.95172 s, gold21, ore8, commission/training; previous visual and skill QA passed.
- Ordinary guest WebGL 58c9b053d882, run ordinary-walk: actual touchscreen Walk/Run, normal live crawler hit (HP93 at Run), Gale cast, relog checkpoint; original 5.233 s actual canvas MP4 is archived. Separate ordinary-gale run same revision: real damage3 at clip .349, HP100 and relog checkpoint.
- 435 quarry + 176 skill controller stub assertions passed separately.

Remaining: exact physical rail/prop placement, full-body turn and skill animation quality, general scene coverage and physical iPhone performance. Local improvement, not a claim of motion-capture/commercial parity.
