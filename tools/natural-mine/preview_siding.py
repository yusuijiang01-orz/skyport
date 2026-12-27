"""Offline Cycles lighting study from the exported runtime meshes."""

from mine_data import R, mesh, np, Path
import bpy, sys
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
s.render.engine = "CYCLES"
s.cycles.device = "CPU"
s.cycles.samples = 5 if "draft" in sys.argv else 8
s.cycles.use_denoising = True
s.cycles.max_bounces = 2
s.render.threads_mode = "FIXED"
s.render.threads = 2
s.render.resolution_x = 1024
s.render.resolution_y = 576
s.render.resolution_percentage = 50 if "draft" in sys.argv else 100
s.world = bpy.data.worlds.new("Dark")
s.world.color = (0.006, 0.011, 0.02)
s.view_settings.view_transform = "AgX"
s.view_settings.look = "AgX - Medium High Contrast"
for file in ["mine-mesh", "siding-prop"]:
    for l, t, c, a, b in mesh(file):
        geo = bpy.data.meshes.new(l)
        geo.from_pydata(a[:, [0, 2, 1]].tolist(), [], b[:, ::-1].tolist())
        if t == "earth":
            _, ids = np.unique(a[:, :3], axis=0, return_inverse=True)
            ids = ids.ravel()
            normals = np.zeros((ids.max() + 1, 3))
            np.add.at(normals, ids, a[:, [3, 5, 4]])
            normals /= np.linalg.norm(normals, axis=1, keepdims=True)
            geo.polygons.foreach_set("use_smooth", np.ones(len(b), dtype=bool))
            geo.normals_split_custom_set_from_vertices(normals[ids].tolist())
        uv = geo.uv_layers.new()
        uv.data.foreach_set("uv", a[b[:, ::-1].flatten(), 6:8].flatten())
        obj = bpy.data.objects.new(l, geo)
        s.collection.objects.link(obj)
        mat = bpy.data.materials.new(l)
        geo.materials.append(mat)
        mat.use_nodes = True
        ns = mat.node_tree.nodes
        link = mat.node_tree.links.new
        bs = ns.get("Principled BSDF").inputs
        bs["Base Color"].default_value = (*c[:3], 1)
        if t:
            img = ns.new("ShaderNodeTexImage")
            relief = t in ("slate", "earth")
            img.image = bpy.data.images.load(
                str((R / (t + ("-detail" if relief else "") + "-base.png")).resolve()),
                check_existing=True,
            )
            mix = ns.new("ShaderNodeMixRGB")
            mix.blend_type = "MULTIPLY"
            mix.inputs[0].default_value = 1
            mix.inputs[2].default_value = (*c[:3], 1)
            link(img.outputs[0], mix.inputs[1])
            link(mix.outputs[0], bs["Base Color"])
            if relief:
                r = ns.new("ShaderNodeTexImage")
                r.image = bpy.data.images.load(
                    str((R / (t + "-relief.png")).resolve()), check_existing=True
                )
                r.image.colorspace_settings.name = "Non-Color"
                n = ns.new("ShaderNodeNormalMap")
                n.inputs["Strength"].default_value = 0.39 if t == "earth" else 0.75
                channels = ns.new("ShaderNodeSeparateXYZ")
                link(r.outputs[0], channels.inputs[0])
                combine = ns.new("ShaderNodeCombineXYZ")
                for i in (0, 1):
                    link(channels.outputs[i], combine.inputs[i])
                combine.inputs[2].default_value = 1
                link(combine.outputs[0], n.inputs["Color"])
                link(n.outputs[0], bs["Normal"])
                rough = ns.new("ShaderNodeMath")
                rough.operation = "MULTIPLY"
                rough.inputs[1].default_value = 0.48 if t == "earth" else 1.07
                link(channels.outputs[2], rough.inputs[0])
                link(rough.outputs[0], bs["Roughness"])
        if "Crystal" in l or "glass" in l or "Lantern" in l:
            bs["Emission Color"].default_value = (
                *([0.01, 0.45, 0.76] if "Crystal" in l else [1, 0.32, 0.045]),
                1,
            )
            bs["Emission Strength"].default_value = 0.64 if "Crystal" in l else 6
            bs["Roughness"].default_value = 0.15
        if "Rail" in l or "Iron" in l or t == "iron":
            bs["Metallic"].default_value = 0.64
            bs["Roughness"].default_value = 0.32


def light(pos, color, power, r):
    bpy.ops.object.light_add(type="POINT", location=pos)
    data = bpy.context.object.data
    data.color = color
    data.energy = power
    data.shadow_soft_size = r


light((-3.23, -9.12, 1.22), (1, 0.39, 0.11), 78, 0.19)
light((0, -11, 3), (0.47, 0.68, 1), 315, 1.3)
light((1.87, -6, 1.55), (0.09, 0.64, 1), 116, 0.6)
light((-2.4, -2, 2.3), (1, 0.45, 0.16), 270, 0.7)
light((0, -15, 2.3), (0.35, 0.56, 1), 130, 1)
light((-3.18, -7.9, 1.65), (0.11, 0.76, 1), 14, 0.25)
bpy.ops.object.camera_add()
cam = s.camera = bpy.context.object
cam.data.sensor_fit = "VERTICAL"
cam.data.angle = np.deg2rad(48)
for name, pos, target in [
    ("route", (0, -15.3, 2.32), (0, -10.5, 0.87)),
    ("wagon", (-1.24, -10.45, 1.65), (-3.65, -8.25, 1.04)),
]:
    cam.location = pos
    cam.rotation_euler = (
        (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
    )
    s.render.filepath = str(
        (Path(__file__).parent / ("offline-" + name + ".png")).resolve()
    )
    bpy.ops.render.render(write_still=True)
