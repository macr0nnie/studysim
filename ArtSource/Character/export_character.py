# Export StudyGirl to FBX for Unity (Humanoid). Run from the repo root:
#   blender -b --python ArtSource/Character/export_character.py -- ArtSource/Character/StudyGirl_anim.blend Assets/ART/Character/StudyGirl/StudyGirl.fbx
import bpy, sys
src, out = sys.argv[-2:]
bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene; rig = sc.objects["StudyGirl"]
# Face: the FBX exporter bakes ONE shape-key action for every take, so move each <clip>_Face curve onto the rig
# as custom props (in the clip's own action) and drive the shape keys from them; the exporter then bakes per take.
head = sc.objects["Body_Head"]; kb = head.data.shape_keys.key_blocks
if head.data.shape_keys.animation_data: head.data.shape_keys.animation_data.action = None
names = [k.name for k in kb][1:]
for n in names:
    rig[f"face_{n}"] = 0.0
    d = kb[n].driver_add("value").driver; d.type = "AVERAGE"
    v = d.variables.new(); v.targets[0].id = rig; v.targets[0].data_path = f'["face_{n}"]'
def curves(a): return [fc for l in a.layers for st in l.strips for cb in st.channelbags for fc in cb.fcurves]
import os
for nm in filter(None, os.environ.get("SKIP", "").split(",")):   # clips cut by ronnie
    for a in [a for a in bpy.data.actions if a.name in (nm, nm + "_Face")]: bpy.data.actions.remove(a)
for a in [a for a in bpy.data.actions if not a.name.endswith("_Face")]:
    rig.animation_data.action = a
    face = bpy.data.actions.get(a.name + "_Face"); src = {fc.data_path.split('"')[1]: fc for fc in curves(face)} if face else {}
    for n in names:
        fc = a.fcurve_ensure_for_datablock(rig, f'["face_{n}"]', group_name="Face")
        if n in src:
            for k in src[n].keyframe_points: fc.keyframe_points.insert(k.co[0], k.co[1], options={"FAST"})
        else:
            fc.keyframe_points.insert(a.frame_range[0], 0.0); fc.keyframe_points.insert(a.frame_range[1], 0.0)
for a in [a for a in bpy.data.actions if a.name.endswith("_Face")]: bpy.data.actions.remove(a)
rig.animation_data.action = bpy.data.actions["Idle"]
keep = [rig] + [o for o in sc.objects if o.type == "MESH" and o.parent == rig and o.name != "Body_WeightSrc"]
bpy.ops.object.select_all(action="DESELECT")
for o in keep: o.hide_set(False); o.hide_viewport = False; o.select_set(True)
bpy.context.view_layer.objects.active = rig
print("EXPORT", len(keep), "objects;", "actions", [a.name for a in bpy.data.actions])
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", apply_unit_scale=True,
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=True,
    mesh_smooth_type="FACE", use_tspace=False, bake_anim=True, bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)
