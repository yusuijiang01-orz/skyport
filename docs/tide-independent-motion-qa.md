# Tide: independent choreography and detached projectile wake — 2026-12-26

User rejected the previous character-attached glows and reuse of attack
animation (07:46). The new 9-key full-body pose is evaluated on the original
hero rig after static Guard sampling: real shoulder/elbow and leg IK,
rightward high sword load, twist through contact, low left follow-through,
recovery. No new imported animation or IP. Retain original ComboTravel
curve only for collision-tested root displacement; no change to damage
clock, cooldown, skill reach or armor.

Gathering accents now follow the actual sword, not torso rings. During
the real wave sweep, a bounded low water wake renders the actual traveled
world coordinates; after the damage window closes, it fades for 0.42s.
No new hit, no screen overlay, no change to terrain.

Actual controlled WebGL candidate e8b48fbfe686 (844x390 desktop touch
Chromium) logs: charge sword vector relative to hero (0.64,0.73,-0.26);
actual release at 0.4333335s sword (-0.91,-0.24,0.33). At the wave frame
the world projectile has advanced 3.250002m while the hero moved only
0.1378793m after release. At recovery the projectile limit is 4.6m and
activeDamage=False, visible trail remaining 0.3366666s. The normal guest
at revision 9a1f65248665 bought the first sword through two deliveries,
used actual Tide touch, rolled, used Gale, and reloaded safe mine location.
Actual canvas capture (silent WebM -> MP4/GIF, 1.816 seconds) visibly
shows real raise, sweep, airborne water crest, hit and dissipating wake.
No synthetic frames or debug state changes in normal guest. Full controlled
mine route passed same 65.95172s, HP100 lowest92, cash21 ore8, both Boss rigs
and armor/commission/training; 176 stub assertions passed.
Still not commercial-quality choreography or physical iPhone QA. Next:
distinct Gale action and greater directional skill readability.
