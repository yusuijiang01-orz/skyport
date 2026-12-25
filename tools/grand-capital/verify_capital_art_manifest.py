"""Portable integrity check of exactly the authored candidate and re-opened
geometry evidence. Blender independently reopens/ray-tests in verify_capital_art_pass.py.
Never treats artist scene or native candidate as an actual Unity build.
"""
import json,hashlib,pathlib
root=pathlib.Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
terrain=root/"Terrain";p=terrain/"Grand_Terrain_ArtPass.blend";d=json.loads(p.with_suffix('.json').read_text())
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
assert sha(p)==d["candidate_sha256"] and sha(terrain/"Grand_Terrain.blend")==d["source_sha256"]
assert not d["runtime_connected"] and not d["first_failures"]
assert [d["route_support_pass"],d["route_body_pass"]]==[6216,18369]
m=d["merchant_placement"];assert sha(root/m["source"])==m["source_sha256"] and m["preview_fountain_water"] and not m["runtime_connected"]
assert len(m["source_instance_map"])==15 and len({q["source_name"] for q in m["source_instance_map"]})==15
assert m["source_linked_triangles"]==243133 and m["origin_x_z_h"]==[-59.,14.,8.02]
assert [m["source_route_ground"],m["source_route_body"]]==[1311,3888]
assert m["merged_proof"]=={"merchant_support":1311,"merchant_body":3888,"plaza_connector_support":483,"plaza_connector_body":1431}
v=d["reopened_proof"];assert not v["native_runtime"] and v["merchant_reopened_proof"]==m["merged_proof"]
assert [v["support"],v["body"],v["steps"],v["royal_twin_stair_support"],v["royal_twin_stair_body"]]==[6216,18369,88,366,1080]
assert v["additional_entry_rays"]=={"rune":[423,1260],"sanctuary":[588,1755],"academy":[693,2070]}
c=d["cathedral_placement"];assert sha(root/c["source"])==c["source_sha256"] and not c["runtime_connected"]
cd=json.loads((root/c["source"]).with_suffix(".json").read_text())
assert c["origin"]==[85.,96.,22.01] and c["source_triangles"]==cd["geometry_triangles"] and c["source_objects"]==11
assert c["merged_proof"]==v["cathedral_reopened_proof"]=={"interior_support":942,"interior_body":2799,"approach_support":60,"approach_body":171}
g=d["guild_placement"];assert sha(root/g["source"])==g["source_sha256"] and not g["runtime_connected"]
gd=json.loads((root/g["source"]).with_suffix(".json").read_text())
assert g["origin"]==[104.,-28.,8.02] and g["source_triangles"]==gd["geometry_triangles"]==97354 and g["source_objects"]==9
assert g["merged_proof"]==v["guild_reopened_proof"]=={"interior_support":597,"interior_body":1755,"approach_support":30,"approach_body":81,"side_court_support":183,"side_court_body":531}
print("Capital author candidate: SHA-bound original terrain, merchant, twelve relative libraries and independent reopened route evidence; no Unity runtime claim.")
