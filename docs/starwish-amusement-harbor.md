# Starwish Amusement Harbor (initial playable release)
Enter from the White Sail causeway: walk east from the dock, then north to z=-20 and east through the railing opening. No scene transition. At a ride station press F or the touch ride button; V or the view button switches first/third person, right mouse drag or touch drag looks around, Esc/return button safely returns to the station. Eight original carousel seats can be selected before boarding. Cottage is at the small snowy hill, with a real open west door, windows looking out onto the harbor, tree-light and toy-train controls. A disconnected ride saves at the station.
## Source architecture
HarborAmusementPark.cs: deck, station and shared rider input/camera, path access.
HarborCoasterPath.cs: arc-length spline, fixed 120Hz motion.
HarborParkAttractions.cs / HarborParkRides.cs: other ride states and meshes.
HarborChristmasHouse.cs / HarborCottageFinery.cs / HarborParkGarden.cs: house, ornaments and park landscaping.
ParkFinish / ParkGlass: ride materials, real geometry and transparent glazing. Interior detail is distance culled.
## Verified on Windows Unity D3D11 (not physical phone)
Development player build and -parkQA: 36,771 connected walking cells including all stations and cottage; coaster 253.587m, maximum track elevation 30.75m, 53.34582s simulated motion, peak 72.40066 km/h; first/third camera and seat restore; carousel eight chairs, drop tower 30m, upright 49m wheel and cottage door/wall/exit passed. 63 mesh groups, 254,512 triangles total including nearby detail. UI font coverage 1304 required/1335 available. Actual Unity camera frames and automated 54.87s first-person silent route capture exist separately. This is an initial playable prototype, not final art quality; physical mobile performance/haptics, more polished seat animation, sculpted furniture and lighting still need deeper user playtesting.
