# ArtSource

Editable Blender files for our own furniture. Unity never reads this folder; it reads the FBX the add-on writes.

1. Install `lofilife_blender_export.py` once: Blender > Edit > Preferences > Add-ons > Install from Disk, then tick it.
2. Open any `Furniture/<PACK>/<NAME>.blend`, edit, Ctrl+S.
3. The add-on writes `Assets/ART/Models/Packs/<PACK>/<NAME>.fbx`. Switch to Unity: it re-imports and the placed pieces update.
4. New piece: save a new .blend in the pack folder, then in Unity run Study Sim > Run Furniture Setup (or reopen the project) to add it to the store.

Rules: metres, origin at the floor centre, front faces Blender -Y, one material per `PART_<name>` object,
anchors are empties (`LIE_Spot`, `SIT_Edge`, ...), keep under 6,000 tris. A `REFERENCE` collection is never exported.
