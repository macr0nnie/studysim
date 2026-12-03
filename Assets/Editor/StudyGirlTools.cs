using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// StudyGirl character set-up. StudyGirl.fbx = Blender export v007 (Tier 1 + Tier 2 clips); the name stays fixed so the asset GUID does too.
// Study Sim > Character > Set Up StudyGirl: Humanoid import, clip loop flags, Animator Controller, test prefab.
public static class StudyGirlTools
{
    const string Folder = "Assets/ART/Character/StudyGirl/";
    const string ModelPath = Folder + "StudyGirl.fbx";
    const string ControllerPath = Folder + "StudyGirl.controller";
    const string PrefabPath = Folder + "StudyGirl.prefab";

    static readonly string[] OneShots = { "PageTurn", "StretchYawn", "Drinking", "Frustrated" };   // trigger names = clip names
    static readonly HashSet<string> Loops = new HashSet<string> { "Idle", "Walk", "Studying", "Typing", "Sleeping", "Sad", "Writing", "Thinking", "ListenMusic" };
    // Default outfit; every other part starts hidden. Body regions hidden under clothes (same as the Blender "hides" prop).
    static readonly string[] Outfit = { "Hair_01", "Acc_02", "Top_01", "Bottom_01", "Shoes_01", "Phones_01", "Glasses_01" };
    static readonly Dictionary<string, string[]> Hides = new Dictionary<string, string[]>
    {
        { "Top_01", new[] { "Body_Torso", "Body_Arms" } }, { "Top_02", new[] { "Body_Torso", "Body_Arms" } }, { "Top_03", new[] { "Body_Torso", "Body_Arms" } },
        { "Bottom_01", new[] { "Body_Legs" } }, { "Bottom_03", new[] { "Body_Legs" } },
        { "Shoes_01", new[] { "Body_Feet" } }, { "Shoes_02", new[] { "Body_Feet" } }, { "Shoes_03", new[] { "Body_Feet" } },
    };

    [MenuItem("Study Sim/Character/Set Up StudyGirl")]
    public static void SetUp()
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null) { Debug.LogError("StudyGirl: " + ModelPath + " not found"); return; }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importBlendShapes = true;
        importer.importAnimation = true;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.SaveAndReimport();   // builds the avatar and the default clip list first

        var clips = importer.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = Short(c.takeName);
            bool loop = Loops.Contains(c.name);
            c.loopTime = loop; c.loopPose = loop;
            // clips are made in place: keep the body where the clip puts it, no root motion
            c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();

        BuildController();
        BuildPrefab();
        AssetDatabase.SaveAssets();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
        Debug.Log($"StudyGirl: avatar valid={avatar != null && avatar.isValid} human={avatar != null && avatar.isHuman}, clips={clips.Length}");
    }

    static string Short(string take) => take.Contains("|") ? take.Substring(take.LastIndexOf('|') + 1) : take;

    static AnimationClip Clip(string name) =>
        AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);

    static void BuildController()
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Seated", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Activity", AnimatorControllerParameterType.Int);   // 0 studying, 1 typing, 2 asleep, 3 sad, 4 writing, 5 thinking, 6 music
        ac.AddParameter("Cheer", AnimatorControllerParameterType.Trigger);
        foreach (var trig in OneShots) ac.AddParameter(trig, AnimatorControllerParameterType.Trigger);
        var layers = ac.layers; layers[0].iKPass = true; ac.layers = layers;   // StudyGirlIK needs the IK pass
        var sm = ac.layers[0].stateMachine;

        AnimatorState S(string n, Vector2 pos) { var s = sm.AddState(n, pos); s.motion = Clip(n); return s; }
        var idle = S("Idle", new Vector2(0, 0)); var walk = S("Walk", new Vector2(0, -120));
        var sitDown = S("SitDown", new Vector2(250, 0)); var standUp = S("StandUp", new Vector2(250, 120));
        var study = S("Studying", new Vector2(500, 0)); var type = S("Typing", new Vector2(500, -120));
        var fall = S("FallAsleep", new Vector2(750, 0)); var sleep = S("Sleeping", new Vector2(1000, 0)); var wake = S("WakeUp", new Vector2(750, 120));
        var sad = S("Sad", new Vector2(500, 240)); var cheer = S("Cheer", new Vector2(250, -240));
        sm.defaultState = idle;

        const float Blend = 0.15f;
        AnimatorStateTransition T(AnimatorState a, AnimatorState b, float exit = -1f)
        {
            var t = a.AddTransition(b); t.duration = Blend; t.hasFixedDuration = true;
            t.hasExitTime = exit >= 0; if (exit >= 0) t.exitTime = exit;
            return t;
        }
        void Act(AnimatorStateTransition t, int v, bool equals = true) =>
            t.AddCondition(equals ? AnimatorConditionMode.Equals : AnimatorConditionMode.NotEqual, v, "Activity");

        T(idle, walk).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        T(walk, idle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        T(idle, sitDown).AddCondition(AnimatorConditionMode.If, 0, "Seated");
        T(sitDown, study, 0.95f);
        T(standUp, idle, 0.95f);
        // Tier 2 loops: Activity 4..6 from Studying, back when Activity changes
        var loops2 = new[] { "Writing", "Thinking", "ListenMusic" }
            .Select((n, i) => (state: S(n, new Vector2(750, -360 + 90 * i)), act: 4 + i)).ToArray();
        foreach (var (st, act) in loops2) { Act(T(study, st), act); var back = T(st, study); Act(back, act, false); back.duration = 0.5f; }   // Thinking: hand comes down from the chin
        // Tier 2 one-shots: a trigger from Studying, then straight back (each clip starts and ends in the Studying pose)
        foreach (var (n, i) in OneShots.Select((n, i) => (n, i)))
        {
            var st = S(n, new Vector2(1000, -360 + 90 * i));
            T(study, st).AddCondition(AnimatorConditionMode.If, 0, n);
            T(st, study, 0.95f);
        }
        var seatedLoops = new[] { study, type, sad }.Concat(loops2.Select(l => l.state)).ToArray();
        foreach (var s in seatedLoops)
            T(s, standUp).AddCondition(AnimatorConditionMode.IfNot, 0, "Seated");
        Act(T(study, type), 1); Act(T(type, study), 1, false);
        Act(T(study, sad), 3); Act(T(sad, study), 3, false);
        Act(T(study, fall), 2); Act(T(type, fall), 2);
        T(fall, sleep, 0.95f);
        Act(T(sleep, wake), 2, false);
        T(wake, study, 0.95f);
        foreach (var s in seatedLoops)
            T(s, cheer).AddCondition(AnimatorConditionMode.If, 0, "Cheer");
        T(cheer, study, 0.98f).duration = 0.5f;   // arms come down from the V: a short blend reads as a snap
        EditorUtility.SetDirty(ac);
    }

    static void BuildPrefab()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        go.name = "StudyGirl";
        var hidden = new HashSet<string>(Outfit.Where(Hides.ContainsKey).SelectMany(p => Hides[p]));
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string n = r.gameObject.name;
            bool body = n.StartsWith("Body_");
            r.gameObject.SetActive(body ? !hidden.Contains(n) : Outfit.Contains(n));
        }
        if (!go.TryGetComponent(out Animator anim)) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        go.AddComponent<StudyGirlIK>();
        PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
    }
}
