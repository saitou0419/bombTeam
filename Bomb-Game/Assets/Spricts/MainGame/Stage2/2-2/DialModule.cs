using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>
/// 2-2の裏面にあるダイヤルを担当する。
/// 正解の区画を抽選して指示を表示し、横ドラッグで針を回す。
/// 左ボタンを離したときに判定し、成功時は解除イベント、失敗時はミスを通知する。
/// </summary>
public class DialModule : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("表示の参照")]
    [Tooltip("円盤の中心を軸に回す針。Z回転0度で真上を向くように置く")]
    [SerializeField] private RectTransform needle;

    [Tooltip("今回の正解を「○に合わせる」のように表示するTextMeshPro")]
    [SerializeField] private TMP_Text instructionText;

    [Header("区画と操作")]
    [Tooltip("真上の境界から時計回りに並べる区画名。記号型は4個、数字型は8個")]
    [SerializeField] private string[] labels;

    [Tooltip("横に1ピクセル動かしたときに針が回る角度")]
    [SerializeField, Min(0.01f)] private float degreesPerPixel = 0.6f;

    [Header("演出用イベント(任意)")]
    public UnityEvent onCleared;

    private MainGame mainGame;
    private int targetSector;
    private float angle;
    private int? activePointerId;
    private bool movedHorizontally;
    private bool initialized;

    public bool IsCleared { get; private set; }

    private float SectorWidth => 360f / labels.Length;

    private bool CanPlay => initialized && !IsCleared && isActiveAndEnabled &&
        mainGame != null && mainGame.State == GameState.Playing;

    public bool ResetModule(MainGame game)
    {
        initialized = false;
        IsCleared = false;
        CancelDrag();

        if (game == null || needle == null || instructionText == null ||
            labels == null || (labels.Length != 4 && labels.Length != 8))
        {
            Debug.LogError("針、指示テキスト、4個または8個の区画ラベルを設定してください。", this);
            return false;
        }

        mainGame = game;
        targetSector = Random.Range(0, labels.Length);
        instructionText.text = $"{labels[targetSector]}に合わせる";

        // 正解以外の区画を選び、その区画の内側に針を置く。
        int offset = Random.Range(1, labels.Length);
        int startSector = (targetSector + offset) % labels.Length;
        float offsetWithinSector = Random.Range(-0.45f, 0.45f) * SectorWidth;
        SetAngle((startSector + 0.5f) * SectorWidth + offsetWithinSector);

        initialized = true;
        return true;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanPlay || activePointerId.HasValue ||
            eventData.button != PointerEventData.InputButton.Left)
            return;

        activePointerId = eventData.pointerId;
        movedHorizontally = false;
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanPlay || activePointerId != eventData.pointerId) return;

        float horizontalDelta = eventData.delta.x;
        if (Mathf.Approximately(horizontalDelta, 0f)) return;

        movedHorizontally = true;
        SetAngle(angle + horizontalDelta * degreesPerPixel);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (activePointerId != eventData.pointerId ||
            eventData.button != PointerEventData.InputButton.Left)
            return;

        bool shouldJudge = CanPlay && movedHorizontally;
        CancelDrag();

        if (!shouldJudge) return;

        int currentSector = Mathf.FloorToInt(angle / SectorWidth) % labels.Length;
        if (currentSector != targetSector)
        {
            mainGame.NotifyModuleMistake();
            return;
        }

        IsCleared = true;
        onCleared?.Invoke();
    }

    private void OnDisable()
    {
        CancelDrag();
    }

    private void CancelDrag()
    {
        activePointerId = null;
        movedHorizontally = false;
    }

    private void SetAngle(float value)
    {
        // 真上を0度、時計回りを正として扱う。
        angle = Mathf.Repeat(value, 360f);
        needle.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }
}