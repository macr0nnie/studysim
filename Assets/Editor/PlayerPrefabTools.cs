using UnityEditor;
using UnityEngine;

// Builds Resources/Player.prefab: a variant of StudyGirl.prefab (her model, StudyGirl.controller, StudyGirlIK) plus StudyCharacter.
public static class PlayerPrefabTools
{
    const string SourcePath = "Assets/ART/Character/StudyGirl/StudyGirl.prefab";
    const string PrefabPath = "Assets/Resources/Player.prefab";

    [InitializeOnLoadMethod]
    static void CreateIfMissing()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            // Rebuild when missing or still the old character (not a StudyGirl variant).
            if (player == null || PrefabUtility.GetCorrespondingObjectFromSource(player) == null ||
                AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(player)) != SourcePath)
                CreatePlayerPrefab();
        };
    }

    [MenuItem("Study Sim/Create Player Prefab")]
    public static void CreatePlayerPrefab()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
        if (source == null) { Debug.LogWarning("Player prefab: " + SourcePath + " not found; run Study Sim > Character > Set Up StudyGirl"); return; }

        var player = (GameObject)PrefabUtility.InstantiatePrefab(source);
        player.name = "Player";
        player.AddComponent<StudyCharacter>();
        AssetDatabase.DeleteAsset(PrefabPath); // a fresh variant, not a merge into the old model's prefab
        PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
        Object.DestroyImmediate(player);
        AssetDatabase.SaveAssets();
        Debug.Log("Player prefab created at " + PrefabPath + " (StudyGirl variant)");
    }
}
