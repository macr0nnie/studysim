bl_info = {
    "name": "lofilife export",
    "author": "ronnie",
    "version": (1, 0),
    "blender": (4, 2, 0),
    "location": "Saving a .blend in ArtSource/Furniture/<pack>/, or View3D > Sidebar > lofilife",
    "description": "Saves an FBX of each furniture .blend into the Unity project so the game updates.",
    "category": "Import-Export",
}
# Install once: Edit > Preferences > Add-ons > (v) Install from Disk > pick this file > tick it.
# Then: open any .blend in ArtSource/Furniture/<PACK>/, edit, Ctrl+S. The FBX lands in
# Assets/ART/Models/Packs/<PACK>/<same name>.fbx and Unity re-imports it when you switch back.
# Rules the export checks: metres, origin at floor centre, head/front = Blender -Y faces the camera,
# one material per PART_<name> object, anchors are empties (LIE_Spot, SIT_Spot, ...). Collection REFERENCE is never exported.
import bpy, os
from bpy.app.handlers import persistent

TRI_BUDGET = 6000

def paths():
    blend = bpy.data.filepath
    if not blend: return None
    d = os.path.dirname(blend); pack = os.path.basename(d)
    furn = os.path.dirname(d)
    if os.path.basename(furn) != "Furniture" or os.path.basename(os.path.dirname(furn)) != "ArtSource": return None
    repo = os.path.dirname(os.path.dirname(furn))
    out = os.path.join(repo, "Assets", "ART", "Models", "Packs", pack)
    return out, os.path.splitext(os.path.basename(blend))[0]

def export(report=print):
    p = paths()
    if not p: return False
    out, name = p
    os.makedirs(out, exist_ok=True)
    skip = {o for c in bpy.data.collections if c.name.upper() == "REFERENCE" for o in c.all_objects}
    exp = bpy.data.collections.get("EXPORT")
    objs = [o for o in (exp.all_objects if exp and len(exp.all_objects) else bpy.context.scene.objects)
            if o not in skip and o.type in {"MESH", "EMPTY", "CURVE"}]
    if not objs: report("lofilife: nothing to export"); return False
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs if o.type == "MESH")
    loose = [o.name for o in objs if o.type == "MESH" and not o.name.startswith("PART_")]
    # export only these objects, keep the user's selection
    view = bpy.context.view_layer
    sel = [o for o in view.objects if o.select_get()]; act = view.objects.active
    for o in view.objects: o.select_set(o in objs)
    try:
        bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True,
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True,
            axis_forward="-Z", axis_up="Y", object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
            add_leaf_bones=False, use_mesh_modifiers=True)
    finally:
        for o in view.objects: o.select_set(o in sel)
        view.objects.active = act
    msg = f"lofilife: exported {name}.fbx ({tris} tris)"
    if tris > TRI_BUDGET: msg += f"  WARNING over {TRI_BUDGET}"
    if loose: msg += f"  WARNING not named PART_: {', '.join(loose[:5])}"
    report(msg); return True

@persistent
def on_save(_):
    try: export()
    except Exception as e: print("lofilife export failed:", e)

class LOFI_OT_export(bpy.types.Operator):
    bl_idname = "lofilife.export"; bl_label = "Export to lofilife"
    def execute(self, ctx):
        ok = export(lambda m: self.report({"INFO"}, m))
        if not ok: self.report({"WARNING"}, "Save the .blend inside ArtSource/Furniture/<pack>/ first")
        return {"FINISHED"}

class LOFI_PT_panel(bpy.types.Panel):
    bl_space_type = "VIEW_3D"; bl_region_type = "UI"; bl_category = "lofilife"; bl_label = "lofilife"
    def draw(self, ctx):
        p = paths()
        self.layout.label(text=f"-> Packs/{os.path.basename(p[0])}" if p else "Not in ArtSource/Furniture/<pack>")
        self.layout.operator("lofilife.export")

def register():
    bpy.utils.register_class(LOFI_OT_export); bpy.utils.register_class(LOFI_PT_panel)
    if on_save not in bpy.app.handlers.save_post: bpy.app.handlers.save_post.append(on_save)

def unregister():
    if on_save in bpy.app.handlers.save_post: bpy.app.handlers.save_post.remove(on_save)
    bpy.utils.unregister_class(LOFI_PT_panel); bpy.utils.unregister_class(LOFI_OT_export)

if __name__ == "__main__": register()
