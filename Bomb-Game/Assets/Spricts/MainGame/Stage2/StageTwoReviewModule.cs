using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 2-4の表裏切り替えと、4つのパズルの解除判定を担当
/// 開始時に2-1の裏面をH型・I型から1つ選び、各パズルを初期化する
/// 表2つと裏2つがすべて解除されたらMainGameに通知する
/// </summary>
public class StageTwoReviewModule : MonoBehaviour
{
    [Header("接続")]
    [Tooltip("ステージの解除を通知する、シーン内のMainGameを設定する")]
    [SerializeField] private MainGame mainGame;

    [Header("表面")]
    [Tooltip("表面のパズル2つをまとめたFrontを設定する")]
    [SerializeField] private GameObject front;

    [Tooltip("2-1から複製した表のTimingModuleを設定する")]
    [SerializeField] private TimingModule timingFront;

    [Tooltip("2-2から複製した表のNotchAlignModuleを設定する")]
    [SerializeField] private NotchAlignModule notchFront;

    [Header("裏面")]
    [Tooltip("裏面のパズルをまとめたBackを設定する")]
    [SerializeField] private GameObject back;

    [Tooltip("2-1から複製したH型のSlideTimingModuleを設定する")]
    [SerializeField] private SlideTimingModule timingBackH;

    [Tooltip("2-1から複製したI型のSlideTimingModuleを設定する")]
    [SerializeField] private SlideTimingModule timingBackI;

    [Tooltip("2-3から複製した裏のParityWireModuleを設定する")]
    [SerializeField] private ParityWireModule parityBack;

    [Header("イベント")]
    [Tooltip("4つのパズルがすべて解除されたときに呼ばれる")]
    public UnityEvent onCleared;

    private SlideTimingModule selectedTimingBack;
    private bool initialized;
    private bool isFrontSelected;
    private bool isCleared;

    /// <summary>
    /// ステージ開始時に裏面を抽選し、今回使う4つのパズルを初期化する。
    /// </summary>
    public void OnStageStarted(StageData stage)
    {
        RemoveListeners();
        selectedTimingBack = null;
        initialized = false;
        isCleared = false;
        isFrontSelected = true;

        if (mainGame == null || front == null || back == null || front == back ||  timingFront == null || notchFront == null || parityBack == null || timingBackH == null || timingBackI == null || timingBackH == timingBackI)
        {
            Debug.LogError("[StageTwoReviewModule] 2-4の表裏と各パズルを設定してください", this);
            return;
        }

        selectedTimingBack = Random.Range(0, 2) == 0 ? timingBackH : timingBackI;

        timingBackH.gameObject.SetActive(selectedTimingBack == timingBackH);
        timingBackI.gameObject.SetActive(selectedTimingBack == timingBackI);
        ApplySideVisibility();

        // 2-1の表だけを解いても、MainGameへ直接通知しないようにする。
        timingFront.SetReportToMainGame(false);
        timingFront.ResetModule();

        if (!notchFront.ResetModule(mainGame)) return;

        selectedTimingBack.ResetModule();
        parityBack.ResetModule();

        if (timingFront.onCleared == null) timingFront.onCleared = new UnityEvent();
        if (notchFront.onCleared == null) notchFront.onCleared = new UnityEvent();
        if (selectedTimingBack.onCleared == null) selectedTimingBack.onCleared = new UnityEvent();
        if (parityBack.onCleared == null) parityBack.onCleared = new UnityEvent();

        timingFront.onCleared.AddListener(CheckAllCleared);
        notchFront.onCleared.AddListener(CheckAllCleared);
        selectedTimingBack.onCleared.AddListener(CheckAllCleared);
        parityBack.onCleared.AddListener(CheckAllCleared);

        initialized = true;
    }

    /// <summary>
    /// FlipButtonのOn Clickから呼ばれ、表と裏の表示を切り替える
    /// </summary>
    public void ToggleSide()
    {
        if (!CanPlay()) return;

        isFrontSelected = !isFrontSelected;
        ApplySideVisibility();
    }

    private bool CanPlay()
    {
        return initialized && isActiveAndEnabled && !isCleared && mainGame != null && mainGame.State == GameState.Playing;
    }

    private void ApplySideVisibility()
    {
        front.SetActive(isFrontSelected);
        back.SetActive(!isFrontSelected);
    }

    private void CheckAllCleared()
    {
        if (!CanPlay()) return;

        if (!timingFront.IsCleared || !notchFront.IsCleared || !selectedTimingBack.IsCleared || !parityBack.IsCleared)
        {
            return;
        }

        isCleared = true;
        mainGame.NotifyModuleCleared(ModuleId.StageTwoReview);
        onCleared?.Invoke();
    }

    private void RemoveListeners()
    {
        if (timingFront != null)
            timingFront.onCleared?.RemoveListener(CheckAllCleared);

        if (notchFront != null)
            notchFront.onCleared?.RemoveListener(CheckAllCleared);

        if (selectedTimingBack != null)
            selectedTimingBack.onCleared?.RemoveListener(CheckAllCleared);

        if (parityBack != null)
            parityBack.onCleared?.RemoveListener(CheckAllCleared);
    }

    private void OnDestroy()
    {
        RemoveListeners();
    }
}
