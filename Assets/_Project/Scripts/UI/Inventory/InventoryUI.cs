using UnityEngine;
using UnityEngine.UI;
using _Project.Scripts.Config;
using _Project.Scripts.Equipment;
using _Project.Scripts.Items;
using _Project.Scripts.Systems;
using _Project.Scripts.Units;
using ItemsInventory = _Project.Scripts.Items.Inventory;

namespace _Project.Scripts.UI.Inventory
{
    public sealed class InventoryUI : MonoBehaviour
    {
        [Header("References")]
        public GameObject panelRoot;
        public InventorySlotUI[] inventorySlots;
        public InventorySlotUI[] equipmentSlots;
        public Image dragGhost;
        public Text statusLabel;

        private readonly DisplayNameLocalizer localizer = new DisplayNameLocalizer();

        private SelectionGroup selectionGroup;
        private bool selectionGroupResolved;
        private bool selectionSubscribed;
        private Unit currentUnit;
        private ItemsInventory inventory;
        private UnitEquipment equipment;
        private InventorySlotUI dragSource;
        private Vector2 dragPointerPosition;
        private bool isOpen;

        private GameControls Controls => GameControlsProvider.Instance.Controls;

        public bool IsOpen => isOpen;
        public ItemsInventory CurrentInventory => inventory;
        public UnitEquipment CurrentEquipment => equipment;

        private void Awake()
        {
            SetupSlots();
            if (dragGhost != null)
            {
                dragGhost.raycastTarget = false;
                dragGhost.enabled = false;
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void Start()
        {
            EnsureSelectionGroup();
            SubscribeSelection();
            RefreshTarget();
            ApplyOpen(false);
        }

        private void OnEnable()
        {
            EnsureSelectionGroup();
            SubscribeSelection();
            RefreshTarget();
            RefreshView();
        }

        private void OnDisable()
        {
            UnsubscribeSelection();
            UnbindTarget();
            CancelDrag();
        }

        private void Update()
        {
            EnsureSelectionGroup();
            SubscribeSelection();

            if (Controls.GameControl.ToggleInventory.WasPressedThisFrame())
            {
                Toggle();
            }

            if (dragSource != null)
            {
                UpdateGhostPosition();
            }
        }

        public void Toggle()
        {
            ApplyOpen(!isOpen);
        }

        public void ApplyOpen(bool open)
        {
            isOpen = open;
            if (panelRoot != null)
            {
                panelRoot.SetActive(open);
            }

            if (open)
            {
                CancelDrag();
                RefreshTarget();
                RefreshView();
            }
            else
            {
                CancelDrag();
            }
        }

        public void BeginDrag(InventorySlotUI source)
        {
            if (source == null || source.Item == null)
            {
                return;
            }

            dragSource = source;
            dragPointerPosition = Controls.GameControl.PointerPosition.ReadValue<Vector2>();

            if (dragGhost != null)
            {
                Sprite ghostSprite = source.iconImage != null ? source.iconImage.sprite : null;
                dragGhost.sprite = ghostSprite;
                dragGhost.color = new Color(1f, 1f, 1f, 0.8f);
                dragGhost.enabled = ghostSprite != null;
                if (ghostSprite != null)
                {
                    UpdateGhostPosition();
                }
            }
        }

        public void UpdateDrag(Vector2 screenPosition)
        {
            if (dragSource == null)
            {
                return;
            }

            dragPointerPosition = screenPosition;
            UpdateGhostPosition();
        }

        public void EndDrag(InventorySlotUI source)
        {
            if (dragSource == source)
            {
                CancelDrag();
            }
        }

        public void DropOn(InventorySlotUI target)
        {
            if (dragSource == null || target == null || inventory == null)
            {
                CancelDrag();
                return;
            }

            if (dragSource != target)
            {
                if (!dragSource.isEquipmentSlot && !target.isEquipmentSlot)
                {
                    inventory.TryMoveStack(dragSource.inventoryIndex, target.inventoryIndex);
                }
                else if (!dragSource.isEquipmentSlot && target.isEquipmentSlot && equipment != null)
                {
                    equipment.TryEquipFromInventory(inventory, dragSource.inventoryIndex, target.equipmentSlot);
                }
                else if (dragSource.isEquipmentSlot && !target.isEquipmentSlot && equipment != null)
                {
                    equipment.TryUnequipToInventorySlot(dragSource.equipmentSlot, inventory, target.inventoryIndex);
                }
            }

            CancelDrag();
            RefreshView();
        }

        private void SetupSlots()
        {
            if (inventorySlots != null)
            {
                for (int i = 0; i < inventorySlots.Length; i++)
                {
                    InventorySlotUI slot = inventorySlots[i];
                    if (slot == null)
                    {
                        continue;
                    }

                    slot.owner = this;
                    slot.isEquipmentSlot = false;
                    slot.inventoryIndex = i;
                    slot.Clear();
                }
            }

            if (equipmentSlots != null)
            {
                for (int i = 0; i < equipmentSlots.Length; i++)
                {
                    InventorySlotUI slot = equipmentSlots[i];
                    if (slot == null)
                    {
                        continue;
                    }

                    slot.owner = this;
                    slot.isEquipmentSlot = true;
                    slot.equipmentSlot = (EquipmentSlotType) i;
                    slot.Clear();
                }
            }
        }

        private void EnsureSelectionGroup()
        {
            if (selectionGroup != null || selectionGroupResolved)
            {
                return;
            }

            selectionGroupResolved = true;
            selectionGroup = FindAnyObjectByType<SelectionGroup>();
        }

        private void SubscribeSelection()
        {
            if (selectionSubscribed || selectionGroup == null)
            {
                return;
            }

            selectionGroup.SelectionChanged += HandleSelectionChanged;
            selectionSubscribed = true;
        }

        private void UnsubscribeSelection()
        {
            if (!selectionSubscribed)
            {
                return;
            }

            if (selectionGroup != null)
            {
                selectionGroup.SelectionChanged -= HandleSelectionChanged;
            }

            selectionSubscribed = false;
        }

        private void HandleSelectionChanged()
        {
            CancelDrag();
            RefreshTarget();
            RefreshView();
        }

        private void HandleTargetDied()
        {
            CancelDrag();
            RefreshTarget();
            RefreshView();
        }

        private void RefreshTarget()
        {
            UnbindTarget();

            if (selectionGroup == null)
            {
                return;
            }

            Unit candidate = null;
            foreach (Unit unit in selectionGroup.GetPlayerControlledUnits())
            {
                if (unit != null && !unit.IsDead && unit.GetComponent<ItemsInventory>() != null)
                {
                    candidate = unit;
                    break;
                }
            }

            if (candidate == null)
            {
                return;
            }

            currentUnit = candidate;
            currentUnit.Died += HandleTargetDied;
            inventory = candidate.GetComponent<ItemsInventory>();
            equipment = candidate.GetComponent<UnitEquipment>();

            if (inventory != null)
            {
                inventory.Changed += RefreshView;
            }

            if (equipment != null)
            {
                equipment.Changed += RefreshView;
            }
        }

        private void UnbindTarget()
        {
            if (currentUnit != null)
            {
                currentUnit.Died -= HandleTargetDied;
            }

            if (inventory != null)
            {
                inventory.Changed -= RefreshView;
            }

            if (equipment != null)
            {
                equipment.Changed -= RefreshView;
            }

            currentUnit = null;
            inventory = null;
            equipment = null;
        }

        private void RefreshView()
        {
            ConfigAssetResolver assets = GameConfig.Assets;

            if (inventory == null)
            {
                ClearSlots(inventorySlots);
                ClearSlots(equipmentSlots);

                if (statusLabel != null)
                {
                    statusLabel.text = "No inventory";
                    statusLabel.enabled = true;
                }

                return;
            }

            if (statusLabel != null)
            {
                statusLabel.enabled = false;
            }

            if (inventorySlots != null)
            {
                for (int i = 0; i < inventorySlots.Length; i++)
                {
                    InventorySlotUI slot = inventorySlots[i];
                    if (slot == null)
                    {
                        continue;
                    }

                    ItemStack stack = i < inventory.Slots.Count ? inventory.Slots[i] : null;
                    if (stack == null || stack.IsEmpty)
                    {
                        slot.Clear();
                    }
                    else
                    {
                        ApplyItem(slot, stack.Item, stack.Count, assets);
                    }
                }
            }

            if (equipmentSlots != null)
            {
                for (int i = 0; i < equipmentSlots.Length; i++)
                {
                    InventorySlotUI slot = equipmentSlots[i];
                    if (slot == null)
                    {
                        continue;
                    }

                    Item item = equipment != null ? equipment.Get(slot.equipmentSlot) : null;
                    if (item == null)
                    {
                        slot.Clear();
                    }
                    else
                    {
                        ApplyItem(slot, item, 1, assets);
                    }
                }
            }
        }

        private void ApplyItem(InventorySlotUI slot, Item item, int count, ConfigAssetResolver assets)
        {
            Sprite icon = null;
            if (assets != null)
            {
                assets.TryResolveItemIcon(item.Definition, out icon);
            }

            string fallbackText = localizer.Resolve(item.Definition, null);
            slot.Apply(item, count, icon, fallbackText);
        }

        private static void ClearSlots(InventorySlotUI[] slots)
        {
            if (slots == null)
            {
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i]?.Clear();
            }
        }

        private void UpdateGhostPosition()
        {
            if (dragGhost == null)
            {
                return;
            }

            RectTransform parent = dragGhost.transform.parent as RectTransform;
            if (parent != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, dragPointerPosition, null,
                    out Vector2 localPoint))
            {
                dragGhost.rectTransform.localPosition = localPoint;
            }
            else
            {
                dragGhost.transform.position = dragPointerPosition;
            }
        }

        private void CancelDrag()
        {
            dragSource = null;
            if (dragGhost != null)
            {
                dragGhost.enabled = false;
            }
        }
    }
}
