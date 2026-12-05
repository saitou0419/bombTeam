using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 2-3の裏面にある配線1本を担当
/// 右クリックされたらParityWireModuleに判定を依頼し、切断が認められたら配線のImageを非表示にする
/// </summary>
[RequireComponent(typeof(Image))]
public class ModuleParityWire : MonoBehaviour, IPointerClickHandler
{
    private ParityWireModule owner;
    private Image wireImage;

    public bool IsCut { get; private set; }

    internal void Initialize(ParityWireModule module)
    {
        owner = module;
        wireImage = GetComponent<Image>();
        IsCut = false;
        wireImage.enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Right || IsCut || owner == null)
        {
            return;
        }

        owner.TryCut(this);
    }

    internal void Cut()
    {
        IsCut = true;
        wireImage.enabled = false;
    }
}
