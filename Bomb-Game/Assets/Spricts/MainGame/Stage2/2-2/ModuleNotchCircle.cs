using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 2-2の表面にある円1つを担当する。
/// 左ボタンを押しながら円の中心の周りをなぞると、
/// ポインターと同じ向きに円を回す。ボタンを離したときに
/// NotchAlignModuleへ判定を依頼し、正解した円はその位置で固定する。
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ModuleNotchCircle : MonoBehaviour,
    IPointerDownHandler, IInitializePotentialDragHandler,
    IDragHandler, IPointerUpHandler
{
    [Header("くぼみの判定")]
    [Tooltip("くぼみが線と揃うときの、円本体のローカルZ回転。単位は度。")]
    [SerializeField] private float targetAngle;

    [Tooltip("180度反対側にもくぼみがある場合にオンにする。中央の円のみ。")]
    [SerializeField] private bool hasOppositeNotch;

    [Header("回転操作")]
    [Tooltip("ポインターが中心からこの距離以内にある間は回転を止める。単位は画面ピクセル。")]
    [SerializeField, Min(1f)] private float centerDeadZone = 12f;

    private NotchAlignModule owner;
    private RectTransform rectTransform;
    private float angle;
    private int? activePointerId;
    private Vector2 previousDirection;
    private bool hasPreviousDirection;
    private bool hasRotated;
    private bool isLocked;

    internal bool CanAttempt => !isLocked;

    internal void Initialize(NotchAlignModule module)
    {
        owner = module;
        rectTransform = (RectTransform)transform;
        isLocked = false;
        CancelDrag();
        SetAngle(Random.Range(0f, 360f));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            activePointerId.HasValue || isLocked ||
            owner == null || !owner.CanPlay)
        {
            return;
        }

        activePointerId = eventData.pointerId;
        hasPreviousDirection = TryGetPointerDirection(eventData, out previousDirection);
        hasRotated = false;
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (activePointerId != eventData.pointerId || isLocked ||
            owner == null || !owner.CanPlay)
        {
            return;
        }

        if (!TryGetPointerDirection(eventData, out Vector2 currentDirection))
        {
            hasPreviousDirection = false;
            return;
        }

        if (hasPreviousDirection)
        {
            float rotation = Vector2.SignedAngle(previousDirection, currentDirection);
            if (!Mathf.Approximately(rotation, 0f))
            {
                SetAngle(angle + rotation);
                hasRotated = true;
            }
        }

        previousDirection = currentDirection;
        hasPreviousDirection = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            activePointerId != eventData.pointerId)
        {
            return;
        }

        bool shouldJudge = hasRotated && owner != null && owner.CanPlay;
        CancelDrag();

        if (shouldJudge)
            owner.CheckCircle(this);
    }

    internal bool IsAligned(float tolerance)
    {
        float difference = Mathf.Abs(Mathf.DeltaAngle(angle, targetAngle));

        if (hasOppositeNotch)
            difference = Mathf.Min(difference, 180f - difference);

        return difference <= tolerance;
    }

    internal void LockInPlace()
    {
        isLocked = true;
    }

    private bool TryGetPointerDirection(
        PointerEventData eventData, out Vector2 direction)
    {
        Vector2 center = RectTransformUtility.WorldToScreenPoint(
            eventData.pressEventCamera, rectTransform.position);

        direction = eventData.position - center;
        return direction.sqrMagnitude >= centerDeadZone * centerDeadZone;
    }

    private void OnDisable()
    {
        CancelDrag();
    }

    private void CancelDrag()
    {
        activePointerId = null;
        hasPreviousDirection = false;
        hasRotated = false;
    }

    private void SetAngle(float value)
    {
        angle = Mathf.Repeat(value, 360f);
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}