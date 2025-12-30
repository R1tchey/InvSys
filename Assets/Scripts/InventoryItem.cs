using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class InventoryItem : MonoBehaviour
{
    public Image iconImage;
    public TMP_Text nameText;
    public Button btn;

    private ItemData currentData;

    public void Setup(ItemData data, UnityAction<ItemData> onClick)
    {
        currentData = data;

        if (data.icon != null) iconImage.sprite = data.icon;
        if (nameText != null) nameText.text = data.name;

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => {
            onClick?.Invoke(currentData);
        });
    }
}