# ArtSource

Editable Blender files for our own furniture. Unity never reads this folder; it reads the FBX the add-on writes.

1. Install `lofilife_blender_export.py` once: Blender > Edit > Preferences > Add-ons > Install from Disk, then tick it.
2. Open any `Furniture/<PACK>/<NAME>.blend`, edit, Ctrl+S.
3. The add-on writes `Assets/ART/Models/Packs/<PACK>/<NAME>.fbx`. Switch to Unity: it re-imports and the placed pieces update.
4. New piece: save a new .blend in the pack folder, then in Unity run Study Sim > Run Furniture Setup (or reopen the project) to add it to the store.

Rules: metres, origin at the floor centre, front faces Blender -Y, one material per `PART_<name>` object,
anchors are empties (`LIE_Spot`, `SIT_Edge`, ...), keep under 6,000 tris. A `REFERENCE` collection is never exported.

## Other folders (not auto-exported)

Ctrl+S only exports files inside `Furniture/<PACK>/`. These folders are safe to edit without touching the game:

- `Concepts/BED_Concept_v3/` (`BEDC_*`) and `Concepts/Cozy_Concept_v1/` (`CZY_*`): concept pieces from the design sheets
  (beds, desks, chairs, shelves, lamps, rugs, plants, windows, small props). Parts are still plain names with live bevel
  modifiers, not `PART_` objects and no anchors. To ship one: rename parts to `PART_<name>`, add anchors, then
  Save As into `Furniture/<PACK>/` (e.g. `Furniture/BED_Cozy/BED_Shelf_01.blend`) and run Run Furniture Setup in Unity.
- `Windows/window_cozy.blend`, `Windows/window_curtains.blend`: imported from `Assets/ART/Models/*.fbx`.
  To update the game, File > Export > FBX over the same file in `Assets/ART/Models/` (keep object names: the store tool looks for Sill, Frame_Top, Glass).
