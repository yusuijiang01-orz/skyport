# Native Quartz Beast choreography

## Goal and scope

Keep the original Blender-authored quartz beast, combat state machine,
collision geometry, attack warning time, original damage, armor break
and reward path. Replace generic time-based oscillation and joint angles
with authored whole-body poses and actual four-limb inverse kinematics.

- Three-paw support and mirrored left/right claw slash; separate load,
  drive, contact and follow-through shapes.
- Paired fore-paw lift, torso rear, simultaneous downward slam.
- Actual charge distance drives staggered fore/hind stance and swing;
  charge stop compresses body, armor-break recovery retains its original duration.
- Cave floor support anchors use the actual runtime height grid, clamped to
  preserve visual reach. This is not a proof of zero foot sliding throughout
  a moving stride, or collision-aware skinning against every prop.
- Translucent, terrain-bound original warning shapes reveal the floor.
  Real sampled claw tips drive thin contact streaks, and physical cave debris
  follows only resolved slams and charge stops. No new hit geometry or damage.
- The native pose/telegraph hooks compile out of the headless encounter
  harness; this intentionally retains fallback tests for controller logic.

## Actual controlled WebGL countercheck

Initial actual build revision 678f62f94299 passed the independent native rig
fixture. Revised render build d0e5e5aa0659 included translucent markers and
contact effects. Controlled checks used actual Unity WebGL at 844x390 with
private temporary guest instance, not real player state.

| Motion | Measured original native bone targets / actual damage |
| --- | --- |
| Charge | Real root traveled 1.069m; fore-paw lift 0.580m; player HP 100→82 only once. |
| Support | Actual traveled 2.138m; fore lift 0.594m; HP 100; existing support armor break succeeded. |
| Left sweep | Left paw from (0.93,0.74,-0.46) to (0.04,0.57,-1.00) m local; HP 100→85. |
| Slam | Both fore-paws from y=1.07m to .30/.35m; actual left claw tip y=.10m; HP 100→85. |
| Triple attack | Left→right→slam; moved out of danger, HP 100, then recovery. |

Controlled stance checks compare the desired paw sole height to the actual
height grid at several stationary loading keys (maximum residual < 0.000005m).
These are sampled stationary IK points, not all footsteps, and do not guarantee
visual contact with rail geometry. Separate former FK comparison at the same
warning state retained the same camera and marker. Actual video is the engine
canvas; no generated images or music. The first alternate test camera was
obstructed by a wooden support; screenshots from that run were rejected even
though numeric assertions passed. The camera was corrected, and a blue-crystal
pixel check now guards against this failure.

## Regression and release

Headless encounter 1161 assertions; active skill 176 assertions; mine HUD
draw contract passed. Full actual controlled route, ordinary guest,
production prologue/checkpoint/smoke and publish gate remain required.

Corrected camera actual build 88363a5e2dde passed all native pose, support height, translucent marker, contact effects, crystal visible image checks, and triple attack checks. Two 2-second actual canvas captures accompany this record. The visual improvements are incremental; not a commercial parity claim.

Actual full WebGL regression revision a01ee9c3fca7 passed, including both native bosses, original foot contacts, skill routes, capital assets and sky. Ordinary guest and formal release checks pending integration with the skill polish.
