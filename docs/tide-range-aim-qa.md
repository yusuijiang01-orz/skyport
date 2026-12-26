# Tide blade: real ranged contact and ordinary mobile aiming

User report (2026-12-26): a sword wave disappeared before reaching a monster.

## Reproduction and reason

The authored mine entry is (0,-13); first crawler's authored anchor is
(-1.2,-7). The original navigation height grid places that anchor unchanged.
The horizontal distance is 6.119 m, forward projection 6 m, lateral 1.2 m.
The direct ray in the real navigation grid is open for 6.119 m. The original
wave had only 4.6 m reach, .92 m half-width, and its 15 m/s front completed the
full range in .307 seconds. Its ordinary guest test only checked activation;
the controlled damage fixture explicitly repositioned the hero at 2.65 m, so
it could not validate normal entrance range or neutral aiming. The enemy can
move after entry, so these are actual authored anchor distances, not a claim
that every player cast has the same starting distance or cause.

## Change

- Increase base travel 4.6 -> 6.4m; rank 1/2 retain +.6m increments, now
  7.0m / 7.6m. Velocity 13m/s, keeping the leading crest visible for the
  entire actual damage sweep, about .492s at base range.
- A neutral button press chooses a reachable target within a 45-degree
  forward cone, biased toward the facing direction and nearer target.
  A deliberate joystick direction remains authoritative. No tracking,
  behind-caster hit, wall/gate bypass, cooldown or damage increase.
- Use a small original-rig body-contact allowance (.30m for crawlers,
  .40m armored humanoid, .55m large beast); still check line of sight to
  each victim. Preserve armor, once-per-cast hits and windup interruption.
- .18s terminal crest fades after the authoritative sweep stops; no added
  hit window; the ground wake retains its original duration.
- QA-only traces record release/end distance and actual damage. Ordinary
  touch test must now prove actual damage at the normal mine entrance,
  not just button activation. The trained-only range fixture measures
  an actual lane at the revised rank interval rather than asserting old
  4.6/5.2m values. No production save, economy, or backend changes.

## Verification

Real nav grid calculation established open 6.119m entrance line, and
trained-only open lanes around 6.89m at multiple root-motion offsets.
Headless .NET controller tests cover neutral aim, intentional misses, wall
blocking, body edge, terminal visual no extra damage, training and armor.
Actual ordinary WebGL touch hit and full regression remain required.
