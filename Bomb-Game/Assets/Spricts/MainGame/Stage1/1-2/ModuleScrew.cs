using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// ネジとドライバーの種類。
/// </summary>
public enum ScrewType
{
    Plus,
    Minus
}

/// <summary>
/// ネジ1個の種類、表示、回転操作、取り外し状態を担当
/// 左ボタンを押したまま中心の周りをなぞるとネジが回る
/// ドライバーの種類や取り外し順の判定はScrewModuleに問い合わせる
/// </summary>
public class ModuleScrew : MonoBehaviour,
    IPointerDownHandler, IInitializePotentialDragHandler,
    IDragHandler, IPointerUpHandler
{
    [Header("初期状態")]
    [Tooltip("ScrewModuleのランダム配置がオフのときに使うネジの種類")]
    [SerializeField] private ScrewType initialType = ScrewType.Plus;

    [Header("表示")]
    [Tooltip("ネジの色を変え、取り外したときに非表示にするImageなどを設定する")]
    [SerializeField] private Graphic targetGraphic;

    [Tooltip("外す順番を表示する任意のラベル。未設定なら子のTextMeshProを探す")]
    [SerializeField] private TMP_Text orderLabel;

    [Header("回転操作")]
    [Tooltip("ネジの中心からこの距離以内では回転を止める。単位は画面ピクセル")]
    [SerializeField, Min(1f)] private float centerDeadZone = 12f;

    [Header("ネジの画像")]
    [SerializeField] private Sprite plusScrewSprite;
    [SerializeField] private Sprite minusScrewSprite;

    private ScrewModule owner;
    private int? activePointerId;
    private Vector2 previousDirection;
    private bool hasPreviousDirection;
    private float turnProgress;

    public ScrewType Type { get; private set; }
    public bool IsRemoved { get; private set; }
    public ScrewType InitialType => initialType;

    /// <summary>
    /// 表示用の順番。0は順番表示なし
    /// </summary>
    public int Order { get; private set; }

    /// <summary>
    /// ネジを外す操作の進み具合を0〜1で返す
    /// </summary>
    public float DragProgress01 =>
        owner == null ? 0f : Mathf.Clamp01(turnProgress / owner.RequiredTurnDegrees);

    private void Reset()
    {
        targetGraphic = GetComponent<Graphic>();
        orderLabel = GetComponentInChildren<TMP_Text>(true);
    }

    private void OnDisable()
    {
        CancelPress();
    }

    /// <summary>
    /// 管理するScrewModuleを登録する
    /// </summary
    public void Initialize(ScrewModule screwModule)
    {
        owner = screwModule;

        if (orderLabel == null)
            orderLabel = GetComponentInChildren<TMP_Text>(true);
    }

    /// <summary>
    /// ネジを取り付け直し、種類と操作状態を初期化する
    /// </summary>
    public void ResetScrew()
    {
        IsRemoved = false;
        CancelPress();

        if (targetGraphic != null)
            targetGraphic.enabled = true;

        ClearOrder();
        SetType(initialType);
    }

    public void SetType(ScrewType newType)
    {
        Type = newType;
        ApplyVisual();
    }

    /// <summary>
    /// 順番ラベルがあれば、指定された数字を表示する
    /// </summary>
    public void SetOrder(int order)
    {
        Order = order;

        if (orderLabel != null)
        {
            orderLabel.text = order.ToString();
            orderLabel.gameObject.SetActive(order > 0 && !IsRemoved);
        }
    }

    public void ClearOrder()
    {
        Order = 0;

        if (orderLabel != null)
            orderLabel.gameObject.SetActive(false);
    }

    /// <summary>
    /// ネジの種類に合わせて、対応する画像を表示する
    /// </summary>
    private void ApplyVisual()
    {
        if (targetGraphic is Image screwImage && plusScrewSprite != null && minusScrewSprite != null)
        {
            screwImage.sprite = Type == ScrewType.Plus
                ? plusScrewSprite
                : minusScrewSprite;
            screwImage.color = Color.white;
        }
        else if (targetGraphic != null && owner != null)
        {
            targetGraphic.color = owner.GetColor(Type);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            IsRemoved || activePointerId.HasValue || owner == null)
        {
            return;
        }

        // ドライバー違い・順番違いは、押した瞬間に1回だけ判定す
        owner.OnScrewPressed(this);
        if (!owner.CanRemove(this)) return;

        activePointerId = eventData.pointerId;
        hasPreviousDirection = TryGetPointerDirection(eventData, out previousDirection);
        SetProgress(0f);
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            activePointerId != eventData.pointerId)
        {
            return;
        }

        if (owner == null || !owner.CanRemove(this))
        {
            CancelPress();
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

            // 外す方向に回すと進み、逆方向に回すと進みが戻る
            SetProgress(turnProgress + rotation * owner.TurnSign);

            if (turnProgress >= owner.RequiredTurnDegrees)
            {
                Remove();
                return;
            }
        }

        previousDirection = currentDirection;
        hasPreviousDirection = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left &&
            activePointerId == eventData.pointerId)
        {
            CancelPress();
        }
    }

    /// <summary>
    /// ネジの回転軸からポインターへの方向を画面座標で求める
    /// 軸の近くでは角度が飛びやすいため、回転の計算を止める
    /// </summary>
    private bool TryGetPointerDirection(
        PointerEventData eventData, out Vector2 direction)
    {
        Vector2 center = RectTransformUtility.WorldToScreenPoint(
            eventData.pressEventCamera, transform.position);

        direction = eventData.position - center;
        return direction.sqrMagnitude >= centerDeadZone * centerDeadZone;
    }

    private void CancelPress()
    {
        activePointerId = null;
        hasPreviousDirection = false;
        SetProgress(0f);
    }

    /// <summary>
    /// 外す方向への進みを角度で保持し、ネジの見た目に反映する
    /// </summary>
    private void SetProgress(float degrees)
    {
        turnProgress = owner == null
            ? 0f
            : Mathf.Clamp(degrees, 0f, owner.RequiredTurnDegrees);

        float visualAngle = owner == null ? 0f : turnProgress * owner.TurnSign;
        ApplyRotation(visualAngle);
    }

    /// <summary>
    /// ネジを回し、順番ラベルがあれば読みやすい向きを保つ
    /// </summary>
    private void ApplyRotation(float degrees)
    {
        Quaternion rotation = Quaternion.Euler(0f, 0f, degrees);
        transform.localRotation = rotation;

        if (orderLabel != null)
            orderLabel.rectTransform.localRotation = Quaternion.Inverse(rotation);
    }

    private void Remove()
    {
        IsRemoved = true;
        CancelPress();
        ClearOrder();

        if (targetGraphic != null)
            targetGraphic.enabled = false;

        owner.OnScrewRemoved(this);
    }
}