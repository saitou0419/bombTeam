using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 2-2の表面を担当する。
/// 3つの円を初期化し、ドラッグを離したときにくぼみと黄色い線が
/// 揃っているかを判定する。失敗はMainGameに通知し、
/// すべての円が固定されたら解除イベントを呼ぶ。
/// </summary>
public class NotchAlignModule : MonoBehaviour
{
    [Header("円の参照")]
    [Tooltip("左、中央、右の順で3つのModuleNotchCircleを設定する。")]
    [SerializeField] private ModuleNotchCircle[] circles = new ModuleNotchCircle[3];

    [Header("くぼみの判定")]
    [Tooltip("黄色い線とのずれを許容する角度。単位は度。")]
    [SerializeField, Range(0f, 45f)] private float angleTolerance = 10f;

    [Header("ドラッグ操作")]
    [Tooltip("マウスを横に1ピクセル動かしたときに円が回る角度。")]
    [SerializeField, Min(0.01f)] private float degreesPerPixel = 0.18f;

    [Tooltip("ドラッグが速いときの回転速度の上限。単位は度/秒。")]
    [SerializeField, Min(1f)] private float maxRotationSpeed = 120f;

    [Header("イベント")]
    [Tooltip("3つの円がすべて固定されたときに呼ばれる。")]
    public UnityEvent onCleared;

    private MainGame mainGame;
    private bool initialized;
    private int fixedCount;

    public bool IsCleared { get; private set; }

    internal bool CanPlay => initialized && isActiveAndEnabled &&
        !IsCleared && mainGame != null && mainGame.State == GameState.Playing;

    /// <summary>
    /// ステージ開始時に表面と3つの円を初期化する。
    /// </summary>
    public bool ResetModule(MainGame game)
    {
        initialized = false;
        IsCleared = false;
        fixedCount = 0;

        if (game == null || circles == null || circles.Length != 3 ||
            circles[0] == null || circles[1] == null || circles[2] == null ||
            circles[0] == circles[1] || circles[0] == circles[2] ||
            circles[1] == circles[2])
        {
            Debug.LogError("MainGameと、表面の異なる3つの円を設定してください。", this);
            return false;
        }

        mainGame = game;

        foreach (ModuleNotchCircle circle in circles)
        {
            circle.Initialize(this);
        }

        initialized = true;
        return true;
    }

    /// <summary>
    /// 横ドラッグの移動量を回転角に変換し、1フレーム分の上限をかける。
    /// </summary>
    internal float GetDragRotation(float horizontalDelta)
    {
        float rotation = horizontalDelta * degreesPerPixel;
        float limit = maxRotationSpeed * Time.unscaledDeltaTime;

        return Mathf.Clamp(rotation, -limit, limit);
    }

    /// <summary>
    /// ドラッグを離した円を判定する。正解した円はその位置で固定する。
    /// </summary>
    internal void CheckCircle(ModuleNotchCircle circle)
    {
        if (!CanPlay || !circle.CanAttempt) return;

        if (!circle.IsAligned(angleTolerance))
        {
            mainGame.NotifyModuleMistake();
            return;
        }

        circle.LockInPlace();
        fixedCount++;

        if (fixedCount == circles.Length)
        {
            IsCleared = true;
            onCleared?.Invoke();
        }
    }
}