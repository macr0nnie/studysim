using UnityEditor;

// Import settings for our own Blender packs (Assets/ART/Models/Packs/<pack>/*.fbx). The FBX is re-exported every
// time the .blend in ArtSource/Furniture/<pack> is saved; Unity re-imports it and the prefab variant follows.
public class OwnPackImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        // Any pack: seats and desks keep Read/Write, so CharacterBehaviour can read seat and desk-top heights from the mesh.
        if (System.Text.RegularExpressions.Regex.IsMatch(System.IO.Path.GetFileName(assetPath), "chair|stool|desk|table|bench|sofa|couch|beanbag", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            ((ModelImporter)assetImporter).isReadable = true;
        if (!assetPath.StartsWith(FurnitureStoreTools.OwnPacks + "/")) return;
        var importer = (ModelImporter)assetImporter;
        importer.globalScale = 1f;            // modelled in metres
        importer.useFileScale = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.addCollider = false;          // the store setup adds the collider RoomManager needs
        importer.isReadable = true;            // CharacterBehaviour reads seat heights from the mesh
    }

    public override uint GetVersion() => 3;    // bumped: re-imports models with Read/Write on
}
