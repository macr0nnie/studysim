using UnityEditor;

// Import settings for our own Blender packs (Assets/ART/Models/Packs/<pack>/*.fbx). The FBX is re-exported every
// time the .blend in ArtSource/Furniture/<pack> is saved; Unity re-imports it and the prefab variant follows.
public class OwnPackImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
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

    public override uint GetVersion() => 2;    // bumped: re-imports the packs with Read/Write on
}
