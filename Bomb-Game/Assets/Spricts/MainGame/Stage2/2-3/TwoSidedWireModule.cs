using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 2-3の表裏切り替えと両面の解除判定を担当
/// ステージ開始時に両面を初期化し、表と裏の両方が解除されたらMainGameにSequenceWireの解除を通知する
/// </summary>
public class TwoSidedWireModule : MonoBehaviour
{
    [Header("接続")]
    [Tooltip("ステージの解除を通知する、シーン内のMainGameを設定する")]
    [SerializeField] private MainGame mainGame;

    [Tooltip("記号の順番で配線を切る表面を設定する")]
    [SerializeField] private SequenceWireModule front;

    [Tooltip("偶数のときに配線を切る裏面を設定する")]
    [SerializeField] private ParityWireModule back;

    [Header("演出用イベント(任意)")]
    public UnityEvent onCleared;

    private bool initialized;
    private bool isFrontSelected;
    private bool isCleared;

    public void OnStageStarted(StageData stage)
    {
        RemoveListeners();
        initialized = false;
        isFrontSelected = true;
        isCleared = false;

        if (mainGame == null || front == null || back == null ||
            front.gameObject == back.gameObject)
        {
            Debug.LogError("[TwoSidedWireModule] 2-3のMainGame、表面、裏面を設定してください", this);
            return;
        }

        ApplySideVisibility();
        front.ResetModule();
        back.ResetModule();

        if (front.onCleared == null) front.onCleared = new UnityEvent();
        if (back.onCleared == null) back.onCleared = new UnityEvent();

        front.onCleared.AddListener(CheckBothSidesCleared);
        back.onCleared.AddListener(CheckBothSidesCleared);
        initialized = true;
    }

    /// <summary>
    /// FlipButtonのOn Clickから呼ばれ、表と裏を切り替える。
    /// </summary>
    public void ToggleSide()
    {
        if (!CanPlay()) return;

        isFrontSelected = !isFrontSelected;
        ApplySideVisibility();
    }

    private bool CanPlay()
    {
        return initialized && isActiveAndEnabled &&  mainGame != null && mainGame.State == GameState.Playing;
    }

    private void ApplySideVisibility()
    {
        front.gameObject.SetActive(isFrontSelected);
        back.gameObject.SetActive(!isFrontSelected);
    }

    private void CheckBothSidesCleared()
    {
        if (!CanPlay() || isCleared || !front.IsCleared || !back.IsCleared)
            return;

        isCleared = true;
        mainGame.NotifyModuleCleared(ModuleId.SequenceWire);
        onCleared?.Invoke();
    }

    private void RemoveListeners()
    {
        if (front != null) front.onCleared?.RemoveListener(CheckBothSidesCleared);

        if (back != null)  back.onCleared?.RemoveListener(CheckBothSidesCleared);
    }

    private void OnDestroy()
    {
        RemoveListeners();
    }
}
