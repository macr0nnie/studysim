# Character (StudyGirl)

Editable Blender masters for the player character. Unity never reads this folder; it reads
`Assets/ART/Character/StudyGirl/StudyGirl.fbx`.

| File | What it is |
|---|---|
| `StudyGirl_anim.blend` | **The one the game is exported from.** Rig + body + clothes + every animation clip (one Action per clip, faces in `<Clip>_Face`). |
| `StudyGirl_parts.blend` | Swap parts library: hair, tops, shoes and other outfit pieces. Source for the rig file. |
| `StudyGirl_rig.blend` | Rigged, weighted model with no clips. Source for the anim file. |
| `export_character.py` | Writes the game FBX from `StudyGirl_anim.blend`. |

Chain: parts -> rig -> anim -> FBX. Edits to mesh, outfits or clips only reach the game if they are in
`StudyGirl_anim.blend`, so edit that file. The rig/parts files are kept for reference.

Copied from the design files on 2026-12-18 (`parts_v005`, `rig_v008`, `anim_v007`); the current game FBX
is `StudyGirl_v007.fbx` exported from `anim_v007`.

## Export to Unity

The furniture save add-on does **not** handle the character. Run the export script with Blender 4.4+ (tested on 5.x):

```
blender -b --python ArtSource/Character/export_character.py -- ArtSource/Character/StudyGirl_anim.blend Assets/ART/Character/StudyGirl/StudyGirl.fbx
```

It bakes each Action as its own take (face shape keys included), keeps the armature + meshes parented to
`StudyGirl` (skips `Body_WeightSrc`), and overwrites the FBX in place. The `.fbx.meta` keeps its GUID, so the
prefab, controller and Humanoid avatar stay linked. Switch to Unity and it re-imports.

Set `SKIP=ClipA,ClipB` in the environment to leave clips out of the export.

Keep: rig object named `StudyGirl`, head mesh `Body_Head`, metres, character scale 1.8.
New clips also need a state in `StudyGirl.controller` before the game plays them.
