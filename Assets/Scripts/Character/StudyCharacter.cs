using UnityEngine;
using UnityEngine.SceneManagement;

public class StudyCharacter : MonoBehaviour
{
    [Header("Character Settings")]
    [SerializeField] private Animator animator;
    
    [Header("Study State")]
    [SerializeField] private float studyAnimationSpeed = 1f;
    
    private static readonly int CheerParam = Animator.StringToHash("Cheer");
    private TimerManager timer;

    // Rooms without a placed character get the Player prefab (Resources/Player, built by Study Sim > Create Player Prefab).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AddToRoomScenes()
    {
        SceneManager.sceneLoaded += (scene, mode) => EnsurePlayer();
        EnsurePlayer();
    }

    public static void EnsurePlayer()
    {
        // Protoype_2 has a leftover StudyCharacter on GameManager with no model, so only a rigged one counts as placed.
        if (FindAnyObjectByType<RoomManager>() == null) return;
        foreach (StudyCharacter c in FindObjectsByType<StudyCharacter>())
            if (c.GetComponent<Animator>() != null) return;
        GameObject prefab = Resources.Load<GameObject>("Player");
        if (prefab == null) { Debug.LogWarning("No Resources/Player prefab: run Study Sim > Create Player Prefab"); return; }
        // Spawn standing mid-floor, sized to the room; CharacterBehaviour then moves it onto a chair or bed (anchored to their bounds).
        Bounds floor = default; bool any = false;
        foreach (Renderer r in FindAnyObjectByType<RoomManager>().FloorRenderers) if (r != null) { if (!any) { floor = r.bounds; any = true; } else floor.Encapsulate(r.bounds); }
        if (!any) return; // the sceneLoaded call comes before the floor is built; RoomManager.Start calls again once it is
        Vector3 spot = new Vector3(floor.center.x, floor.max.y, floor.center.z);
        Vector3 toCam = Camera.main ? Vector3.ProjectOnPlane(Camera.main.transform.position - spot, Vector3.up) : Vector3.back;
        GameObject player = Instantiate(prefab, spot, Quaternion.LookRotation(toCam.sqrMagnitude > 0.0001f ? toCam : Vector3.back));
        player.name = "Player";
        // A rough size until CharacterBehaviour finds a desk and fits her to it (saved furniture loads after this).
        float height = Mathf.Min(floor.size.x, floor.size.z) * 0.4f;
        if (TryBounds(player, out Bounds body) && body.size.y > 0.0001f)
            player.transform.localScale *= height / body.size.y;
    }

    private static bool TryBounds(GameObject go, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    private void Start()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogError("Animator component not found!");
                enabled = false;
                return;
            }
        }

        if (GetComponent<CharacterOutfit>() == null) gameObject.AddComponent<CharacterOutfit>(); // before CharacterBehaviour measures her
        if (GetComponent<CharacterBehaviour>() == null) gameObject.AddComponent<CharacterBehaviour>();

        animator.speed = studyAnimationSpeed;
        timer = FindAnyObjectByType<TimerManager>();
        if (timer != null) timer.OnTimerComplete += OnTimerComplete;
    }

    private void OnDestroy()
    {
        if (timer != null) timer.OnTimerComplete -= OnTimerComplete;
    }

    // A cheer when a study session finishes (the timer has already flipped to the break).
    private void OnTimerComplete()
    {
        if (!timer.IsStudySession && enabled) animator.SetTrigger(CheerParam);
    }
}
