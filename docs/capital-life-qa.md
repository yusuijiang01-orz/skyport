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


## Modular replacement candidate (2026-12-26)
Following the user's explicit asset reuse direction, use the original creator
Quaternius's official downloadable CC0 Standard base, Legacy fantasy outfits
and Universal Animation Library as the shared character source. The two human
models were independently assembled on matching visible head/neck skeleton,
and the original garment skeleton retained. After mobile geometry and texture
optimization, male=9706 triangles and female=11354, 65 bones each, 0
unweighted vertices. The two exact bundled game FBX files use textures no
larger than 512px and each contain three real retargeted skeletal takes
Idle/Walk/Talk. Blender actual FBX re-import verified the triangles, rig,
texture bound and separate takes. The real source walking clip was retargeted
to the exact garment skeleton and showed left-foot excursion .644/.635 meters
in sampled real Blender poses. Artist preview is not Unity gameplay.

The source-only integration uses a generic FBX importer and runtime Playable
mixer for the human residents. Their existing location, service, route and
dialogue remain unchanged. Cat/dwarf models and the village stay untouched.
If imported assets, clips or Avatar are not valid, the previous actor remains
a visible fallback, but actual QA now explicitly rejects fallback as art
acceptance and verifies real native Animator foot-bone movement. Unity
material appearance, actual foot contact/performance and mobile smoke are
required before release. Do not promote a source/Blender-only candidate.

## Commerce continuity gate (2026-12-26, candidate only)
- `server/tests/capital-commerce.test.mjs` runs the actual `economy.save`
  and retail ledger on an isolated SQLite database. The fixture starts with
  the configured 5 gold, earns starting capital from four harbor deliveries,
  changes the city checkpoint, purchases food, pays for a shop and supplies,
  employs a clerk, settles three sales (21 gross / 3 wages / 9 restock), buys
  a permanent weapon and returns harbor → capital. Exact purse, inventory,
  shop ledger and saved snapshot invariants are enforced; an unrelated account
  stays untouched. Premature, overpriced, unstocked, unpaid and stale writes
  are rejected without changes to save version, gold or ledger. This tests the
  real backend with synthetic client transitions, not a Unity playthrough.
- Expanded controlled WebGL suite visits all five distinct commerce types
  (tavern, general store, auction, smith, equipment); the tavern buys real
  food through an ordinary touch button. Read-only guarded snapshots must
  prove exactly one food and its exact price. The controlled QA mode disables
  persistence; its separate ordinary-account checkpoint suite and server test
  are necessary, but not sufficient to establish end-to-end persistence of
  city transactions. Do not count the added client test as passed before a
  native Unity run. Physical phone frame-time checks are still outstanding.
