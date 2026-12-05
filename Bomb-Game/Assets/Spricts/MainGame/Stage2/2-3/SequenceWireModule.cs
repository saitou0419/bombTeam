using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 2-3の表面にある配線パズルを担当
/// 6本から4本を順番付きで抽選し、切る順番を指示欄に表示する
/// 順番違いはMainGameにミスを通知し、4本を正しく切ったら解除イベントを呼ぶ
/// </summary>
public class SequenceWireModule : MonoBehaviour
{
    private const int WireCount = 6;
    private const int RequiredCutCount = 4;

    [Header("接続")]
    [Tooltip("ミスを通知する、シーン内のMainGameを設定する。")]
    [SerializeField] private MainGame mainGame;

    [Tooltip("表面の配線6本を登録する。配列の順番は盤面の上から下に揃える。")]
    [SerializeField] private ModuleSequenceWire[] wires = new ModuleSequenceWire[WireCount];

    [Header("指示表示")]
    [Tooltip("「切る順番」と抽選された4つの記号を表示するTextMeshPro。")]
    [SerializeField] private TMP_Text sequenceText;

    [Header("イベント")]
    [Tooltip("指示された4本がすべて正しい順番で切られたときに呼ばれる。")]
    public UnityEvent onCleared;

    private readonly ModuleSequenceWire[] cutOrder = new ModuleSequenceWire[RequiredCutCount];

    private bool initialized;
    private int nextCutIndex;

    public bool IsCleared { get; private set; }

    /// <summary>
    /// ステージ開始時に配線と指示を初期化する。
    /// </summary>
    public void OnStageStarted(StageData stage)
    {
        ResetModule();
    }

    /// <summary>
    /// 配線を復元し、その回に切る4本と順番を抽選する。
    /// </summary>
    public void ResetModule()
    {
        initialized = false;
        IsCleared = false;
        nextCutIndex = 0;

        if (sequenceText != null) sequenceText.text = string.Empty;

        if (!HasValidSettings())
        {
            Debug.LogError("[SequenceWireModule] MainGame、指示テキスト、異なる記号の配線6本を設定してください。",this);
            return;
        }

        var candidates = (ModuleSequenceWire[])wires.Clone();

        foreach (ModuleSequenceWire wire in wires)
        {
            wire.Initialize(this);
        }

        // 選んだ配線を候補の先頭側に移し、同じ配線を2回選ばないようにする。
        var symbols = new string[RequiredCutCount];

        for (int i = 0; i < RequiredCutCount; i++)
        {
            int selectedIndex = UnityEngine.Random.Range(i, candidates.Length);
            (candidates[i], candidates[selectedIndex]) = (candidates[selectedIndex], candidates[i]);

            cutOrder[i] = candidates[i];
            symbols[i] = cutOrder[i].Symbol;
        }

        sequenceText.text = "切る順番\n" + string.Join(" → ", symbols);
        initialized = true;
    }

    /// <summary>
    /// 右クリックされた配線を、次に切るべき配線と照合する。
    /// </summary>
    internal void TryCut(ModuleSequenceWire wire)
    {
        if (!initialized || !isActiveAndEnabled || IsCleared ||  mainGame == null || mainGame.State != GameState.Playing || wire == null || wire.IsCut)
        {
            return;
        }

        if (wire != cutOrder[nextCutIndex])
        {
            mainGame.NotifyModuleMistake();
            return;
        }

        wire.Cut();
        nextCutIndex++;

        if (nextCutIndex == RequiredCutCount)
        {
            IsCleared = true;
            onCleared?.Invoke();
        }
    }

    private bool HasValidSettings()
    {
        if (mainGame == null || sequenceText == null || wires == null || wires.Length != WireCount)
        {
            return false;
        }

        for (int i = 0; i < wires.Length; i++)
        {
            ModuleSequenceWire wire = wires[i];

            if (wire == null || !wire.HasValidSettings)
                return false;

            for (int previous = 0; previous < i; previous++)
            {
                if (wires[previous] == wire || string.Equals(wires[previous].Symbol, wire.Symbol, StringComparison.Ordinal))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
