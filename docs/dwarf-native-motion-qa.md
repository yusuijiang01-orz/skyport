# Native dwarf body and weapon choreography QA

2026-12-26. Original sixteen-bone armored dwarf, no new damage, attack timers, AI or economy changes. Independent five-key shield thrust, sweeping hammer and overhead slam use pelvis/body shifts, full limb targets, actual shield/hammer mesh markers and planted leg IK. Contact and follow-through remain specific to the actual attack; committed visual facing is held. The original locked telegraph and hit circle remain authoritative. Bounded weapon trail follows actual sampled weapon positions; sparks and grounded slam ring emit only at resolved contact, always independent of actual player damage. No skill body-glow or fullscreen effect added.

Actual Unity WebGL 273f9062ded0 (844x390 desktop touch emulation, controlled native Boss camera):
- Shield face load (0.58,1.57,-0.21) -> (0.46,1.50,-1.00), player HP100 ->92.
- Sweep hammer head load (-1.43,1.33,0.64) -> (0.43,1.10,-0.98), HP100 ->87.
- Overhead hammer load (-0.55,2.48,0.26) -> (-0.35,0.19,-0.83), HP100 ->83.
- Warning had no damage; recovery did not damage twice; actual resolved effect meshes 228/264/480 vertices. Full three-stage shield/sweep/slam chain while outside locked reach, HP100 and separate modes 0->1->2. Actual controlled slam canvas capture 2.5s. First test camera obscured by wall, corrected, visually verified hammer framing; previous test results retained but discarded obscured footage.
- Actual full continuous mine both Bosses 65.95172s, HP100/min92, gold21 ore8, commission and training, actor/skill/foot/terrain/city regression all passed.
- Separate ordinary no-placement guest 1c83b0b3c8e8: two deliveries, bought sword, actual Gale touch damage3 at clip .383, HP100, relog checkpoint verified.
- 435 quarry encounter and 176 Tide stub assertions passed, nonrendering. Three body modes and VFX are original and not commercial-game motion-capture parity. Current game still needs weapon anticipation clarity in normal camera, player reaction animation, further gameplay growth, physical phone testing.
