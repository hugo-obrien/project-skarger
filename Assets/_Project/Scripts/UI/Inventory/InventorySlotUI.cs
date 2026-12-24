using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using _Project.Scripts.Equipment;
using _Project.Scripts.Items;

namespace _Project.Scripts.UI.Inventory
{
    public sealed class InventorySlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public Image iconImage;
        public Text countText;
        public Text labelText;
        public InventoryUI owner;
        public bool isEquipmentSlot;
        public EquipmentSlotType equipmentSlot;
        public int inventoryIndex;

        public Item Item { get; private set; }
        public int Count { get; private set; }

        public void Apply(Item item, int count, Sprite icon, string fallbackText)
        {
            Item = item;
            Count = item != null ? count : 0;

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = item != null && icon != null;
            }

            if (countText != null)
            {
                bool showCount = item != null && count > 1;
                countText.text = showCount ? count.ToString() : string.Empty;
                countText.enabled = showCount;
            }

            if (labelText != null)
            {
                bool showLabel = item != null && icon == null;
                labelText.text = showLabel ? fallbackText : string.Empty;
                labelText.enabled = showLabel;
            }
        }

        public void Clear()
        {
            Apply(null, 0, null, string.Empty);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            owner?.BeginDrag(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            owner?.UpdateDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            owner?.EndDrag(this);
        }

        public void OnDrop(PointerEventData eventData)
        {
            owner?.DropOn(this);
        }
    }
}
