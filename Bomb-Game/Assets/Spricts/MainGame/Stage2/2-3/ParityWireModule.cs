using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 2-3の裏面を担当
/// パネルに1〜9をランダムに表示し、偶数のときだけ配線を切る
/// 奇数での操作はミスとして通知し、5本すべて切れたら裏面解除を通知する
/// </summary>
public class ParityWireModule : MonoBehaviour
{
    private const int WireCount = 5;

    [Header("接続")]
    [Tooltip("ミスを通知する、シーン内のMainGameを設定する")]
    [SerializeField] private MainGame mainGame;

    [Tooltip("裏面にある5本の配線を登録する")]
    [SerializeField] private ModuleParityWire[] wires = new ModuleParityWire[WireCount];

    [Header("数字の表示")]
    [Tooltip("抽選された数字を表示するTextMeshProを設定する")]
    [SerializeField] private TMP_Text numberText;

    [Tooltip("次の数字を抽選するまでの秒数")]
    [SerializeField, Min(0.1f)] private float changeInterval = 1f;

    [Header("演出用イベント(任意)")]
    public UnityEvent onCleared;

    private bool initialized;
    private int currentNumber;
    private int cutCount;
    private float timeUntilChange;

    public bool IsCleared { get; private set; }

    private bool CanPlay => initialized && isActiveAndEnabled && !IsCleared && mainGame != null && mainGame.State == GameState.Playing;

    /// <summary>
    /// ステージ開始時に配線を復元し、最初の数字を抽選する
    /// </summary>
    public void ResetModule()
    {
        initialized = false;
        IsCleared = false;
        cutCount = 0;

        if (mainGame == null || numberText == null || wires == null || wires.Length != WireCount)
        {
            Debug.LogError("[ParityWireModule] 裏面のMainGame、数字表示、配線5本を設定してください", this);
            return;
        }

        var registeredWires = new HashSet<ModuleParityWire>();

        foreach (var wire in wires)
        {
            if (wire == null || !registeredWires.Add(wire))
            {
                Debug.LogError("[ParityWireModule] 裏面には異なる5本の配線を登録してください", this);
                return;
            }
        }

        foreach (var wire in wires) wire.Initialize(this);

        DrawNumber();
        initialized = true;
    }

    private void Update()
    {
        if (!CanPlay) return;

        timeUntilChange -= Time.deltaTime;

        if (timeUntilChange <= 0f)
            DrawNumber();
    }

    /// <summary>
    /// 配線が右クリックされた時点の表示数字で判定する
    /// </summary>
    internal void TryCut(ModuleParityWire wire)
    {
        if (!CanPlay || wire == null || wire.IsCut) return;

        if (currentNumber % 2 != 0)
        {
            mainGame.NotifyModuleMistake();
            return;
        }

        wire.Cut();
        cutCount++;

        if (cutCount == WireCount)
        {
            IsCleared = true;
            onCleared?.Invoke();
        }
    }

    private void DrawNumber()
    {
        currentNumber = Random.Range(1, 10);
        numberText.text = currentNumber.ToString();
        timeUntilChange = Mathf.Max(0.1f, changeInterval);
    }
}
