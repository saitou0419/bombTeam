using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 2-2の表面にある円1つを担当する。
/// 円の回転や停止を管理し、左クリックされたら表面の管理側に判定を依頼する。
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ModuleNotchCircle : MonoBehaviour, IPointerClickHandler
{
    [Header("くぼみの判定")]
    [Tooltip("くぼみが線と揃うときの、円本体のローカルZ回転。単位は度")]
    [SerializeField] private float targetAngle;

    [Tooltip("180度反対側にもくぼみがある円でオンにする。2-2では中央の円のみ")]
    [SerializeField] private bool hasOppositeNotch;

    private NotchAlignModule owner;
    private RectTransform rectTransform;
    private float angle;
    private float angularSpeed;
    private float pauseRemaining;
    private bool isLocked;

    internal bool CanAttempt => !isLocked && pauseRemaining <= 0f;

    internal void Initialize(NotchAlignModule module, float speed)
    {
        owner = module;
        rectTransform = (RectTransform)transform;
        angularSpeed = speed;
        pauseRemaining = 0f;
        isLocked = false;
        angle = Random.Range(0f, 360f);

        ApplyRotation();
    }

    private void Update()
    {
        if (owner == null || !owner.CanPlay || isLocked) return;

        float deltaTime = Time.deltaTime;
        if (pauseRemaining > 0f)
        {
            float pausedTime = Mathf.Min(pauseRemaining, deltaTime);
            pauseRemaining -= pausedTime;
            deltaTime -= pausedTime;
        }

        angle = Mathf.Repeat(angle + angularSpeed * deltaTime, 360f);
        ApplyRotation();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && owner != null)
            owner.CheckCircle(this);
    }

    internal bool IsAligned(float tolerance)
    {
        float difference = Mathf.Abs(Mathf.DeltaAngle(angle, targetAngle));

        if (hasOppositeNotch)
            difference = Mathf.Min(difference, 180f - difference);

        return difference <= tolerance;
    }

    internal void PauseAfterMiss(float seconds)
    {
        pauseRemaining = seconds;
    }

    internal void LockInPlace()
    {
        isLocked = true;
    }

    private void ApplyRotation()
    {
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}