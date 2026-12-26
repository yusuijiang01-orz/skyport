# Capital population / existing commerce, first playable pass

User report: the authored royal capital is empty. Buildings and material
detail are not enough if the city has no inhabitants or services.

## Source integration
- The starter harbor's original cat resident body, ears, clothes, independent
  feet, daily route and economy are kept. The resident factory is reused in
  the royal capital; the first capital cast uses cat, human and dwarf
  silhouettes, with names/roles and independent feet. The two new silhouette
  variants are first-pass procedural meshes; artistic acceptance requires
  actual game inspection.
- 18 residents, including six functional merchant posts: the five exact
  authored merchant arcade stall types (tavern, general store, auction,
  blacksmith, equipment) and an additional mine-zone blacksmith NPC.
  The former use the authored market positions, not random stalls on the road.
  Their ordinary nearby action opens the original Commerce menu using
  the original Venue ID. Cash, stock, commissions, training, weapon rank,
  cooldowns and save are not duplicated, reset or migrated. Village services
  stay intact. No new real player database or backend endpoint.
- Entry has a port guide, travelers and couriers; routes at the gate, plaza,
  mine and guild use exact native walkable grid and floor heights. NPCs
  are culled outside 40m / between terraces, not destructively rebuilt each
  frame. Meshes release on leave; all hide with capital when in mine.
- Merchant street guide uses four-connected real city grid, shows a directional
  marker without teleporting. Equipment store's mine button now guides to
  the city mine instead of invoking the starter harbor's pathfinder.
- Additional real services available in the existing village (but not yet moved
  in this pass): bakery workshop, restaurant, bank, securities desk, housing,
  agriculture, fishing and yacht. They need appropriate locations and shared
  state acceptance rather than pretend buttons. Further population and
  profession-specific visual models remain needed.

## Verified without Unity
- Actual native ArtGrid.bytes: all 18 placements/path samples, 645 body and
  height samples, 153833 connected cells reached from normal arrival. Each
  merchant can be reached using the same native city walker. Each of six
  merchant service controllers opens the correct existing Venue without
  touching the purse. Capital guide to gear and mine, release lifecycle, and
  legacy harbor/near resource behavior included in 11621 headless checks
  (Unity rendering doubles; not game screenshots or frame-rate proof).
- Chinese native UI coverage passed (1018 required / 1039 glyphs).
- New actual WebGL test scenarios walk native paths to tavern, smith and gear
  from the real capital entry, capture actual game screenshots, and use the
  real touch button to open each original commerce menu. These are *controlled
  runtime* route checks, not a human freeform session; still must be run and
  visually inspected on a real Unity build before claiming completion or
  publishing.
