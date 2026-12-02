using UnityEngine;

// Puts StudyGirl's hands on any keyboard (HAND_L / HAND_R markers) while typing, and lets the head look at a target.
// The Typing clip's small key taps are kept: only the slow part of the hand motion is replaced by the marker.
[RequireComponent(typeof(Animator))]
public class StudyGirlIK : MonoBehaviour
{
    public Transform leftHand, rightHand;   // HAND_L / HAND_R on the keyboard or desk prefab
    public Transform lookTarget;            // optional: screen, window, camera...
    [Range(0, 1)] public float lookWeight = 0.6f;
    public float blendTime = 0.25f;

    static readonly int TypingState = Animator.StringToHash("Base Layer.Typing");
    Animator anim;
    float handW;
    Vector3 avgL, avgR;

    void Awake() => anim = GetComponent<Animator>();

    void OnAnimatorIK(int layer)
    {
        bool typing = leftHand && rightHand && anim.GetCurrentAnimatorStateInfo(0).fullPathHash == TypingState;
        handW = Mathf.MoveTowards(handW, typing ? 1f : 0f, Time.deltaTime / Mathf.Max(blendTime, 0.01f));
        Hand(AvatarIKGoal.LeftHand, leftHand, ref avgL);
        Hand(AvatarIKGoal.RightHand, rightHand, ref avgR);
        if (lookTarget) { anim.SetLookAtWeight(lookWeight, 0.1f, 1f); anim.SetLookAtPosition(lookTarget.position); }
    }

    void Hand(AvatarIKGoal goal, Transform marker, ref Vector3 avg)
    {
        Vector3 animated = anim.GetIKPosition(goal);
        avg = avg == Vector3.zero ? animated : Vector3.Lerp(avg, animated, Time.deltaTime * 2f);   // slow part of the motion
        anim.SetIKPositionWeight(goal, handW);
        if (marker) anim.SetIKPosition(goal, marker.position + (animated - avg));                   // marker + the fast key taps
    }
}
