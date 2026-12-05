using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 2-3の表面にある配線1本を担当
/// 配線の記号を表示し、右クリックされたらSequenceWireModuleに判定を依頼する
/// 正しい順番で切られたときは、配線のImageを非表示にする
/// </summary>
[RequireComponent(typeof(Image))]
public class ModuleSequenceWire : MonoBehaviour, IPointerClickHandler
{
    [Header("記号")]
    [Tooltip("この配線の記号。他の5本と異なる文字を設定する。")]
    [SerializeField] private string symbol;

    [Tooltip("配線の横に記号を表示するTextMeshProを設定する。")]
    [SerializeField] private TMP_Text symbolText;

    private SequenceWireModule owner;
    private Image wireImage;

    public string Symbol => symbol == null ? string.Empty : symbol.Trim();
    public bool IsCut { get; private set; }

    internal bool HasValidSettings =>
        symbolText != null && !string.IsNullOrWhiteSpace(Symbol);

    /// <summary>
    /// 配線を復元し、Inspectorで設定した記号を表示する。
    /// </summary>
    internal void Initialize(SequenceWireModule module)
    {
        owner = module;
        wireImage = GetComponent<Image>();
        IsCut = false;

        wireImage.enabled = true;
        symbolText.text = Symbol;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Right || IsCut || owner == null)
        {
            return;
        }

        owner.TryCut(this);
    }

    /// <summary>
    /// 配線を切断済みにし、配線のImageを隠す。
    /// </summary>
    internal void Cut()
    {
        IsCut = true;
        wireImage.enabled = false;
    }
}