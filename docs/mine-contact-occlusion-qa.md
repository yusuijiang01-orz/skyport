# Mine terrain contact occlusion QA

2026-12-26. Scope: continuous natural mine only; no real-time shadow maps, navigation, collision, camera, cooldown, economy or combat changes.

The original Follow() returned before GroundShadows() in the mine, and that old harbor shadow pool would not sample the mine floor anyway. Six bounded projected meshes now cover the hero, two independently fading foot contacts and three active mine enemies. Each mesh uses at most 49 floor samples and 72 triangles. Void cells and large height discontinuities are excluded. Each active patch explicitly recalculates bounds after geometry changes. The original shader/lighting outside the cave is untouched.

Actual mobile WebGL 5f96b2ca85f8 (844x390 desktop Chrome touch emulation):
- Identical player pose, camera, ground material, and game state: 9,190 pixels with >=5 luma change, bounds (324,58,502,370). This is localized contact shading, not a global lighting adjustment.
- Player body shadow opacity 0.51 on ground; raised 1.5 m fades to below 26% while both heel/foot contacts disable; landing restores. All drawn triangle vertices sampled actual floor and offset below 0.055 m.
- Dwarf contact bounds 1.68 x 0.22 x 1.80 m; Quartz Beast 3.28 x 0.22 x 4.16 m, 72 triangles each. Pool hidden after leaving the cave.
- Both native bosses, continuous run 65.95172 s, HP100 final (minimum92), cash21 ore8, commission and trained skill verified. All earlier city, ground, UI and action QA checks passed.
- Ordinary guest be5feca1f474: real touchscreen movement, two deliveries, sword purchase, real Gale hit 3, HP100, relog checkpoint passed; no state injection.
- 435 quarry controller assertions and 176 Tide rules/controller assertions pass on headless fixtures. First full WebGL attempt failed stale boss mesh bounds, corrected with explicit RecalculateBounds; second full route passed.

This does not solve stride foot sliding, root-motion visual contact with rails, or physical iPhone performance. This is a limited improvement, not a reference-game quality claim.
