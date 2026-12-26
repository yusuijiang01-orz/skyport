# Gale independent motion and world-space wake QA

2026-12-26, mobile WebGL QA (844x390).

- Reuses the authored pose player, with a separate nine-key full-body thrust sequence: compression, blade drawn back, forward lunge, braking and recovery. Both arms and legs follow authored IK targets.
- Directional amber ground and air tracks follow measured dash displacement, not the character's body. Charge runs along the sword; hit particles require actual damage. Collision limits, cooldown and damage remain unchanged.
- Controlled mobile QA 10d2449bb72c: weapon direction (0.47,-0.20,-0.86) at load to (0.02,0.07,1.00) at strike; actual travel 1.91724 m; damage 3. World wake at t=0.5333, travel 2.02 m, damage window already closed. Armor stopped dash at 0.67 m without armor damage.
- Full city/mine route passed with both bosses, exit, training and commission; minimum HP 92, final HP 100, elapsed 65.95 s.
- Ordinary guest QA 74063916c4ad: two deliveries, bought sword, actual touchscreen joystick and Gale tap, damage 3 at clip time 0.364 s, HP 100, checkpoint restore passed. Canvas clip 20261226-gale-actual-motion captures that normal guest action, not a concept render.
- Tide controlled release direction/timing retained. The quarry-duel and tide-skill console suites passed.
- Visual gap: independent motion and world-space travel now visible, but the angular character, ground contact and animation smoothness still fall short of the commercial reference. This is not an equivalence claim to Dragon Nest or Genshin Impact.
