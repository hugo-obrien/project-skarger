using UnityEngine;
using _Project.Scripts.Config;
using _Project.Scripts.Items;
using _Project.Scripts.Units;

namespace _Project.Scripts.Equipment
{
    [DisallowMultipleComponent]
    public sealed class UnitEquipmentIconView : MonoBehaviour
    {
        private const int IconCount = 4;

        public UnitEquipment equipment;
        public Unit unit;
        public Camera targetCamera;
        public Vector3 localOffset = new Vector3(0f, 2.4f, 0f);
        public float iconSpacing = 0.55f;

        private SpriteRenderer[] icons;
        private bool subscribed;

        private void Awake()
        {
            ResolveReferences();
            EnsureIcons();
        }

        private void OnEnable()
        {
            ResolveReferences();
            EnsureIcons();
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void LateUpdate()
        {
            if (icons == null)
            {
                return;
            }

            Transform cameraTransform = targetCamera != null
                ? targetCamera.transform
                : (Camera.main != null ? Camera.main.transform : null);
            if (cameraTransform == null)
            {
                return;
            }

            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null && icons[i].enabled)
                {
                    icons[i].transform.rotation = cameraTransform.rotation;
                }
            }
        }

        public void Refresh()
        {
            ResolveReferences();
            Subscribe();
            EnsureIcons();
            if (icons == null)
            {
                return;
            }

            if (equipment == null || (unit != null && unit.IsDead))
            {
                HideAll();
                return;
            }

            ConfigAssetResolver assets = GameConfig.Assets;
            for (int i = 0; i < icons.Length; i++)
            {
                EquipmentSlotType slot = (EquipmentSlotType) i;
                Item item = equipment.Get(slot);

                Sprite icon = null;
                bool hasIcon = item != null && assets != null &&
                               assets.TryResolveItemIcon(item.Definition, out icon) &&
                               icon != null;

                icons[i].sprite = hasIcon ? icon : null;
                icons[i].enabled = hasIcon;
            }
        }

        private void ResolveReferences()
        {
            if (equipment == null)
            {
                equipment = GetComponent<UnitEquipment>();
            }

            if (unit == null)
            {
                unit = GetComponent<Unit>();
            }

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        private void Subscribe()
        {
            if (subscribed || (equipment == null && unit == null))
            {
                return;
            }

            if (equipment != null)
            {
                equipment.Changed += Refresh;
            }

            if (unit != null)
            {
                unit.Died += Refresh;
            }

            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
            {
                return;
            }

            if (equipment != null)
            {
                equipment.Changed -= Refresh;
            }

            if (unit != null)
            {
                unit.Died -= Refresh;
            }

            subscribed = false;
        }

        private void EnsureIcons()
        {
            if (icons != null)
            {
                return;
            }

            icons = new SpriteRenderer[IconCount];
            for (int i = 0; i < IconCount; i++)
            {
                var iconGo = new GameObject("EquipmentIcon_" + i);
                iconGo.transform.SetParent(transform, false);
                iconGo.transform.localPosition = localOffset + new Vector3(
                    (i - (IconCount - 1) * 0.5f) * iconSpacing, 0f, 0f);

                SpriteRenderer renderer = iconGo.AddComponent<SpriteRenderer>();
                renderer.enabled = false;
                icons[i] = renderer;
            }
        }

        private void HideAll()
        {
            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null)
                {
                    icons[i].sprite = null;
                    icons[i].enabled = false;
                }
            }
        }
    }
}
