using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using TMPro;
using UnityEngine.Pool;

public enum ItemType { All, Equipment, Material }

[System.Serializable]
public class ItemData
{
    public int id;
    public string name;
    public ItemType type;
    public Sprite icon;
    [TextArea] public string description;
}

public class InventoryController : MonoBehaviour
{

    public ScrollRect scrollRect;
    public RectTransform content;
    public GameObject itemPrefab;


    public GameObject popupPanel;
    public TMP_Text popupNameText;
    public TMP_Text popupDescText;
    public Image popupIconImage;
    public Button closePopupButton;


    public List<Sprite> equipmentIcons;
    public List<Sprite> materialIcons;


    public float itemWidth = 100f;
    public float itemHeight = 100f;
    public float spacing = 10f;

    private int columnCount = 1;

    private List<ItemData> allData = new List<ItemData>();
    private List<ItemData> currentDisplayList = new List<ItemData>();
    private Dictionary<int, GameObject> activeItems = new Dictionary<int, GameObject>();

    private ObjectPool<GameObject> pool;

    IEnumerator Start()
    {
        pool = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                GameObject go = Instantiate(itemPrefab, content);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                return go;
            },
            actionOnGet: (go) => go.SetActive(true),
            actionOnRelease: (go) => go.SetActive(false),
            actionOnDestroy: (go) => Destroy(go),
            collectionCheck: true,
            defaultCapacity: 20,
            maxSize: 100
        );

        if (closePopupButton) closePopupButton.onClick.AddListener(() => popupPanel.SetActive(false));
        if (popupPanel) popupPanel.SetActive(false);

        GenerateDataFromResources();

        yield return null;

        float contentWidth = content.rect.width;
        columnCount = Mathf.FloorToInt((contentWidth + spacing) / (itemWidth + spacing));
        if (columnCount < 1) columnCount = 1;

        scrollRect.onValueChanged.AddListener(OnScroll);
        SwitchTab("All");
    }

    public void SwitchTab(string typeStr)
    {
        ItemType type = (ItemType)System.Enum.Parse(typeof(ItemType), typeStr);

        if (type == ItemType.All) currentDisplayList = allData;
        else currentDisplayList = allData.Where(i => i.type == type).ToList();

        content.anchoredPosition = Vector2.zero;
        ReturnAllActiveItemsToPool();

        int rowCount = Mathf.CeilToInt((float)currentDisplayList.Count / columnCount);
        float contentH = rowCount * (itemHeight + spacing);
        content.sizeDelta = new Vector2(content.sizeDelta.x, contentH);

        OnScroll(Vector2.zero);
    }

    private void OnScroll(Vector2 pos)
    {
        if (currentDisplayList.Count == 0) return;

        float contentY = content.anchoredPosition.y;
        float viewPortH = scrollRect.viewport.rect.height;

        int startRow = Mathf.FloorToInt(contentY / (itemHeight + spacing));
        int endRow = startRow + Mathf.CeilToInt(viewPortH / (itemHeight + spacing)) + 1;

        if (startRow < 0) startRow = 0;

        int startIndex = startRow * columnCount;
        int endIndex = endRow * columnCount + (columnCount - 1);

        if (endIndex >= currentDisplayList.Count) endIndex = currentDisplayList.Count - 1;

        List<int> toRemove = new List<int>();
        foreach (var kvp in activeItems)
        {
            int index = kvp.Key;
            if (index < startIndex || index > endIndex)
            {
                pool.Release(kvp.Value);
                toRemove.Add(index);
            }
        }
        foreach (int key in toRemove) activeItems.Remove(key);

        for (int i = startIndex; i <= endIndex; i++)
        {
            if (activeItems.ContainsKey(i)) continue;

            GameObject itemObj = pool.Get();

            float x = (i % columnCount) * (itemWidth + spacing) + (spacing / 2);
            float y = -((i / columnCount) * (itemHeight + spacing)) - (spacing / 2);

            itemObj.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, y);

            var script = itemObj.GetComponent<InventoryItem>();
            script.Setup(currentDisplayList[i], OnItemClick);

            activeItems.Add(i, itemObj);
        }
    }

    private void OnItemClick(ItemData data)
    {
        Debug.Log($"Clicked Item: ID={data.id}, Name={data.name}");

        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
            popupNameText.text = data.name;
            popupDescText.text = $"[ID:{data.id}] {data.type}\n\n{data.description}";

            if(popupIconImage != null)
            {
                popupIconImage.sprite = data.icon;
            }
        }
    }

    void ReturnAllActiveItemsToPool()
    {
        foreach (var kvp in activeItems) pool.Release(kvp.Value);
        activeItems.Clear();
    }

    string GetCleanName(string rawName)
    {
        string clean = rawName;
        clean = clean.Replace("equip_icon_", "");
        clean = clean.Replace("icon_equip_", "");

        clean = clean.Replace("icon_", "");
        clean = clean.Replace("equip_", "");


        clean = clean.Replace("_", " ");


        clean = clean.Trim();
        if (clean.Length > 0)
        {
            clean = char.ToUpper(clean[0]) + clean.Substring(1);
        }

        return clean;
    }


    void GenerateDataFromResources()
    {
        int currentId = 0;

        if (equipmentIcons != null)
        {
            foreach (Sprite icon in equipmentIcons)
            {
                if (icon == null) continue;

                ItemData data = new ItemData();
                data.id = currentId++;
                data.type = ItemType.Equipment;
                data.icon = icon;

                data.name = GetCleanName(icon.name);

                data.description = "Equipment: " + data.name;
                allData.Add(data);
            }
        }

        if (materialIcons != null)
        {
            foreach (Sprite icon in materialIcons)
            {
                if (icon == null) continue;

                ItemData data = new ItemData();
                data.id = currentId++;
                data.type = ItemType.Material;
                data.icon = icon;

                data.name = GetCleanName(icon.name);

                data.description = "Material: " + data.name;
                allData.Add(data);
            }
        }
    }
}