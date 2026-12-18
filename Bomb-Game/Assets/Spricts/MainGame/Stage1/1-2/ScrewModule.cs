using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// ネジを外すために回す方向
/// </summary>
public enum ScrewTurnDirection
{
    Counterclockwise,
    Clockwise
}

/// <summary>
/// ネジモジュール全体を担当する
/// ドライバーの切り替え、プラスとマイナスを交互に外す順番
/// 全ネジの取り外し判定とMainGameへの通知を管理する
/// </summary>
public class ScrewModule : MonoBehaviour
{
    [Header("接続")]
    [Tooltip("ミスと解除を通知する、シーン内のMainGameを設定する")]
    [SerializeField] private MainGame mainGame;

    [Header("このモジュールのネジ")]
    [Tooltip("このモジュールに属するModuleScrewをすべて設定する")]
    [SerializeField] private ModuleScrew[] screws;

    [Header("ドライバー")]
    [Tooltip("ステージ開始時に選ばれているドライバーの種類")]
    [SerializeField] private ScrewType initialMode = ScrewType.Plus;

    [Tooltip("選択中のドライバーの種類を色で表示するUI。省略可")]
    [SerializeField] private Graphic modeIndicator;

    [Header("交互に外す順番")]
    [Tooltip("最初に外すネジの種類。その後はプラスとマイナスが交互になる")]
    [SerializeField] private ScrewType firstRemoveType = ScrewType.Plus;

    [Header("ネジを外す回転操作")]
    [Tooltip("ネジを外すために回す方向")]
    [SerializeField]
    private ScrewTurnDirection turnDirection =
        ScrewTurnDirection.Counterclockwise;

    [Tooltip("ネジが外れるまでに必要な回転角度。単位は度。180なら半回転")]
    [SerializeField, Min(1f)] private float requiredTurnDegrees = 180f;

    [Header("ネジの初期配置")]
    [Tooltip("オンならプラスとマイナスを半々にランダム配置する。奇数の場合は最初に外す種類が1個多くなる")]
    [SerializeField] private bool randomizeOnReset = true;

    [Header("ミスの扱い")]
    [Tooltip("ドライバーが合っているが順番が違うネジを押したとき、ミスにする")]
    [SerializeField] private bool wrongOrderIsMistake = true;

    [Tooltip("ドライバーと違う種類のネジを押したとき、ミスにする")]
    [SerializeField] private bool wrongDriverIsMistake = false;

    [Header("ネジの色")]
    [Tooltip("プラスネジとプラスドライバーの表示色")]
    [SerializeField] private Color plusColor = new Color(0.2f, 0.5f, 1f);

    [Tooltip("マイナスネジとマイナスドライバーの表示色")]
    [SerializeField] private Color minusColor = new Color(1f, 0.85f, 0.2f);

    [Header("イベント")]
    [Tooltip("すべてのネジが外れたときに呼ばれる。演出などに使用できる")]
    public UnityEvent onCleared;

    [Header("ドライバーの画像")]
    [SerializeField] private Sprite plusDriverSprite;
    [SerializeField] private Sprite minusDriverSprite;

    private ScrewType currentMode;
    private ScrewType nextRequiredType;
    private bool isCleared;
    private bool initialized;

    public ScrewType CurrentMode => currentMode;
    public ScrewType NextRequiredType => nextRequiredType;
    public float RequiredTurnDegrees => Mathf.Max(1f, requiredTurnDegrees);

    // UnityのZ回転では反時計回りが正、時計回りが負。
    public float TurnSign =>
        turnDirection == ScrewTurnDirection.Clockwise ? -1f : 1f;

    private void Reset()
    {
        screws = GetComponentsInChildren<ModuleScrew>();
    }

    private void Awake()
    {
        EnsureInitialized();
        ResetModule();
    }

    private void EnsureInitialized()
    {
        if (initialized) return;

        initialized = true;
        if (screws == null) return;

        foreach (ModuleScrew screw in screws)
        {
            if (screw != null)
                screw.Initialize(this);
        }
    }

    /// <summary>
    /// ステージ開始時にネジの配置と外す順番を初期化する
    /// </summary>
    public void OnStageStarted(StageData stage)
    {
        EnsureInitialized();
        ResetModule();
    }

    /// <summary>
    /// ネジを取り付け直し、ドライバーと外す順番を初期状態に戻す
    /// </summary>
    public void ResetModule()
    {
        isCleared = false;
        nextRequiredType = firstRemoveType;
        SetMode(initialMode);

        if (screws == null || screws.Length == 0)
        {
            Debug.LogWarning("[ScrewModule] ネジが登録されていません", this);
            return;
        }

        foreach (ModuleScrew screw in screws)
        {
            if (screw != null)
                screw.ResetScrew();
        }

        if (randomizeOnReset)
            AssignTypesBalanced();
        else
            CheckBalanceWarning();
    }

    /// <summary>
    /// 交互に外し切れるよう、プラスとマイナスを半々に割り振る
    /// </summary>
    private void AssignTypesBalanced()
    {
        var validScrews = new List<ModuleScrew>();

        foreach (ModuleScrew screw in screws)
        {
            if (screw != null)
                validScrews.Add(screw);
        }

        Shuffle(validScrews);

        int firstTypeCount = (validScrews.Count + 1) / 2;
        ScrewType otherType = firstRemoveType == ScrewType.Plus
            ? ScrewType.Minus
            : ScrewType.Plus;

        for (int i = 0; i < validScrews.Count; i++)
        {
            validScrews[i].SetType(i < firstTypeCount ? firstRemoveType : otherType);
        }
    }

    /// <summary>
    /// 固定配置のとき、交互に外し切れる本数になっているか確認する
    /// </summary>
    private void CheckBalanceWarning()
    {
        int firstCount = 0;
        int otherCount = 0;

        foreach (ModuleScrew screw in screws)
        {
            if (screw == null) continue;

            if (screw.Type == firstRemoveType)
                firstCount++;
            else
                otherCount++;
        }

        if (firstCount != otherCount && firstCount != otherCount + 1)
        {
            Debug.LogWarning(
                $"[ScrewModule] 交互に外し切れない構成です" +
                $"最初の種類は{firstCount}個、もう一方は{otherCount}個です",
                this);
        }
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <summary>
    /// 切り替えボタンのOn Clickから呼び、ドライバーの種類を切り替える
    /// </summary>
    public void ToggleMode()
    {
        if (isCleared || mainGame == null || mainGame.State != GameState.Playing)
            return;

        SetMode(currentMode == ScrewType.Plus ? ScrewType.Minus : ScrewType.Plus);
    }

    /// <summary>
    /// 使用中のドライバーを切り替え、対応する画像を表示する
    /// </summary>
    private void SetMode(ScrewType mode)
    {
        currentMode = mode;

        Sprite driverSprite = mode == ScrewType.Plus
            ? plusDriverSprite
            : minusDriverSprite;

        if (modeIndicator is Image driverImage && plusDriverSprite != null && minusDriverSprite != null)
        {
            driverImage.sprite = driverSprite;
            driverImage.color = Color.white;
        }
        else if (modeIndicator != null)
        {
            modeIndicator.color = GetColor(mode);
        }
    }

    public Color GetColor(ScrewType type)
    {
        return type == ScrewType.Plus ? plusColor : minusColor;
    }

    /// <summary>
    /// ネジを押した瞬間に、ドライバーと外す順番を判定する
    /// </summary>
    public void OnScrewPressed(ModuleScrew screw)
    {
        if (isCleared || screw == null || screw.IsRemoved)
            return;

        if (mainGame == null || mainGame.State != GameState.Playing)
            return;

        if (screw.Type != currentMode)
        {
            if (wrongDriverIsMistake)
                mainGame.NotifyModuleMistake();

            return;
        }

        if (screw.Type != nextRequiredType && wrongOrderIsMistake)
            mainGame.NotifyModuleMistake();
    }

    /// <summary>
    /// 指定したネジを現在のドライバーと順番で外せるか確認する
    /// </summary>
    public bool CanRemove(ModuleScrew screw)
    {
        if (isCleared || mainGame == null || mainGame.State != GameState.Playing)
            return false;

        if (screw == null || screw.IsRemoved)
            return false;

        return screw.Type == currentMode && screw.Type == nextRequiredType;
    }

    /// <summary>
    /// ネジが外れたら次の種類に切り替え、すべて外れたか確認する
    /// </summary>
    public void OnScrewRemoved(ModuleScrew screw)
    {
        if (isCleared) return;

        nextRequiredType = nextRequiredType == ScrewType.Plus
            ? ScrewType.Minus
            : ScrewType.Plus;

        if (CheckAllRemoved())
            HandleModuleCleared();
    }

    private bool CheckAllRemoved()
    {
        foreach (ModuleScrew screw in screws)
        {
            if (screw != null && !screw.IsRemoved)
                return false;
        }

        return true;
    }

    private void HandleModuleCleared()
    {
        isCleared = true;
        onCleared?.Invoke();

        if (mainGame == null)
        {
            Debug.LogError("[ScrewModule] MainGameが未設定です", this);
            return;
        }

        mainGame.NotifyModuleCleared(ModuleId.Screw);
    }
}