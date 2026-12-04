using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 2-2の表面を担当する。
/// 3つの円を初期化し、くぼみと黄色い線が揃っているかを判定する。
/// 失敗はMainGameに通知し、すべての円が固定されたら解除イベントを呼ぶ。
/// </summary>
public class NotchAlignModule : MonoBehaviour
{
    [Header("円の参照")]
    [Tooltip("左、中央、右の順で3つのModuleNotchCircleを設定する")]
    [SerializeField] private ModuleNotchCircle[] circles = new ModuleNotchCircle[3];

    [Header("回転と判定")]
    [Tooltip("円の回転速度の下限。単位は度/秒")]
    [SerializeField, Min(1f)] private float minSpeed = 60f;

    [Tooltip("円の回転速度の上限。単位は度/秒")]
    [SerializeField, Min(1f)] private float maxSpeed = 140f;

    [Tooltip("黄色い線とのずれを許容する角度。10なら正解角度の前後10度まで成功")]
    [SerializeField, Range(0f, 45f)] private float angleTolerance = 10f;

    [Tooltip("判定に失敗した円が回転を再開するまでの秒数")]
    [SerializeField, Min(0f)] private float missPause = 0.35f;

    [Header("演出用イベント(任意)")]
    public UnityEvent onCleared;

    private MainGame mainGame;
    private bool initialized;
    private int fixedCount;

    public bool IsCleared { get; private set; }

    internal bool CanPlay => initialized && isActiveAndEnabled &&
        !IsCleared && mainGame != null && mainGame.State == GameState.Playing;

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
            Debug.LogError("表面には異なる3つの円を登録してください。", this);
            return false;
        }

        mainGame = game;

        float low = Mathf.Max(1f, Mathf.Min(minSpeed, maxSpeed));
        float high = Mathf.Max(low, Mathf.Max(minSpeed, maxSpeed));

        foreach (ModuleNotchCircle circle in circles)
        {
            float speed = Random.Range(low, high);
            float signedSpeed = Random.value < 0.5f ? -speed : speed;
            circle.Initialize(this, signedSpeed);
        }

        initialized = true;
        return true;
    }

    internal void CheckCircle(ModuleNotchCircle circle)
    {
        if (!CanPlay || !circle.CanAttempt) return;

        if (!circle.IsAligned(angleTolerance))
        {
            circle.PauseAfterMiss(missPause);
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