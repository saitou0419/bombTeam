using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 2-2の表裏切り替えと解除判定を担当する。
/// 開始時に裏面を記号型・数字型から1つ選び、表面と選ばれた裏面の
/// 両方が解除されたらMainGameに通知する。
/// </summary>
public class RandomSideAlignmentModule : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("シーン内のMainGameコンポーネントを設定する")]
    [SerializeField] private MainGame mainGame;

    [Tooltip("表面の円3つを管理するNotchAlignModuleを設定する")]
    [SerializeField] private NotchAlignModule front;

    [Tooltip("裏面の記号型ダイヤルを設定する")]
    [SerializeField] private DialModule symbolBack;

    [Tooltip("裏面の数字型ダイヤルを設定する")]
    [SerializeField] private DialModule numberBack;

    [Header("演出用イベント(任意)")]
    public UnityEvent onCleared;

    private DialModule selectedBack;
    private bool isFrontSelected;
    private bool isCleared;

    public void OnStageStarted(StageData stage)
    {
        RemoveListeners();
        selectedBack = null;
        isFrontSelected = true;
        isCleared = false;

        if (mainGame == null || front == null || symbolBack == null ||
            numberBack == null || symbolBack == numberBack)
        {
            Debug.LogError("2-2のMain Game、表面、記号型、数字型を設定してください。", this);
            return;
        }

        ApplySideVisibility();

        DialModule candidate = Random.Range(0, 2) == 0 ? symbolBack : numberBack;
        if (!front.ResetModule(mainGame) || !candidate.ResetModule(mainGame))
            return;

        selectedBack = candidate;

        if (front.onCleared == null)
            front.onCleared = new UnityEvent();

        if (selectedBack.onCleared == null)
            selectedBack.onCleared = new UnityEvent();

        front.onCleared.AddListener(CheckBothSidesCleared);
        selectedBack.onCleared.AddListener(CheckBothSidesCleared);
    }

    /// <summary>
    /// FlipButtonのOn Clickから呼ばれ、表と裏の表示を切り替える。
    /// </summary>
    public void ToggleSide()
    {
        if (!CanPlay()) return;

        isFrontSelected = !isFrontSelected;
        ApplySideVisibility();
    }

    private bool CanPlay()
    {
        return isActiveAndEnabled && selectedBack != null &&
            mainGame != null && mainGame.State == GameState.Playing;
    }

    private void ApplySideVisibility()
    {
        front.gameObject.SetActive(isFrontSelected);
        symbolBack.gameObject.SetActive(!isFrontSelected && selectedBack == symbolBack);
        numberBack.gameObject.SetActive(!isFrontSelected && selectedBack == numberBack);
    }

    private void CheckBothSidesCleared()
    {
        if (!CanPlay() || isCleared || !front.IsCleared || !selectedBack.IsCleared)
            return;

        isCleared = true;
        mainGame.NotifyModuleCleared(ModuleId.Alignment);
        onCleared?.Invoke();
    }

    private void RemoveListeners()
    {
        if (front != null)
            front.onCleared?.RemoveListener(CheckBothSidesCleared);

        if (selectedBack != null)
            selectedBack.onCleared?.RemoveListener(CheckBothSidesCleared);
    }

    private void OnDestroy()
    {
        RemoveListeners();
    }
}