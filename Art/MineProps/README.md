# Mine props: timber support and provision chest

Original geometry authored by `tools/natural-mine/build_props.py` with Blender 5.x. The source project packs timber, slate and hammered iron surfaces. Both props are separate collections, with the chest shifted sideways only in the editable scene for convenient inspection. Export is performed in game-local coordinates before shifting the source model.

Regeneration (Blender headless):
1. `blender -b -t 2 --python tools/natural-mine/build_slate_detail.py`
2. `blender -b -t 2 --python tools/natural-mine/build_props.py`
3. `python tools/natural-mine/verify_props.py`

The support's maximum horizontal vertex radius is 0.699m, inside the existing player collision disk 0.74m. The original mine mesh, navigation grid, encounter anchor, gate rules, break trigger, and interaction remain intact. Its lantern uses a bounded warm contribution in the existing native shader; the same charge that removes the column extinguishes only that column's light. The chest is an optional 20-HP supply, not a new loot system. Native props use independent mesh ownership and safe original visual fallback.

Verification: independent source and packed mesh counts, material/texture validation and headless route/controller assertions; actual isolated Unity editor camera and uninterrupted three-stage controller playthrough. Mobile WebGL and ordinary guest acceptance are separate gates before a release. No claim of commercial-grade or iPhone performance from an editor render.
