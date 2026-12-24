using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Config;
using _Project.Scripts.Equipment;
using _Project.Scripts.Items;

namespace ProjectSkarger.Tests.EditMode
{
    public class UnitEquipmentIconViewTests
    {
        private GameObject go;
        private ConfigAssetCatalog catalog;
        private Texture2D texture;
        private Sprite armorIcon;
        private Sprite ringIcon;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<ConfigAssetCatalog>();
            texture = new Texture2D(2, 2);
            armorIcon = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            ringIcon = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            catalog.AddOrUpdateEntry("item.armor.icon", armorIcon);
            catalog.AddOrUpdateEntry("item.ring.icon", ringIcon);

            GameConfig.AssetsLoader = () => new ConfigAssetResolver(catalog);
            GameConfig.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            GameConfig.AssetsLoader = ConfigAssetResolver.LoadDefault;
            GameConfig.Reset();

            if (go != null)
            {
                Object.DestroyImmediate(go);
                go = null;
            }

            DestroyObject(armorIcon);
            DestroyObject(ringIcon);
            DestroyObject(texture);
            DestroyObject(catalog);
        }

        [Test]
        public void Refresh_ShowsIconsForEquippedItemsWithResolvedSprites()
        {
            go = new GameObject("IconViewTest");
            UnitEquipment equipment = go.AddComponent<UnitEquipment>();
            UnitEquipmentIconView view = go.AddComponent<UnitEquipmentIconView>();
            Item armor = new Item(new ItemDefinition
            {
                id = "armor", equipSlot = "Armor", iconKey = "item.armor.icon", maxStack = 1
            });
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Armor, armor, out _));

            view.Refresh();

            SpriteRenderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.AreEqual(4, renderers.Length);
            Assert.IsFalse(renderers[0].enabled);
            Assert.IsTrue(renderers[1].enabled);
            Assert.AreSame(armorIcon, renderers[1].sprite);
            Assert.IsFalse(renderers[2].enabled);
            Assert.IsFalse(renderers[3].enabled);
        }

        [Test]
        public void Refresh_HidesIconIfSpriteIsNotResolved()
        {
            go = new GameObject("IconViewMissingTest");
            UnitEquipment equipment = go.AddComponent<UnitEquipment>();
            UnitEquipmentIconView view = go.AddComponent<UnitEquipmentIconView>();
            Item armor = new Item(new ItemDefinition
            {
                id = "armor", equipSlot = "Armor", iconKey = "missing.icon", maxStack = 1
            });
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Armor, armor, out _));

            view.Refresh();

            SpriteRenderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.IsFalse(renderers[1].enabled);
            Assert.IsNull(renderers[1].sprite);
        }

        [Test]
        public void Refresh_ShowsTwoRingIconsAndHidesAfterUnequip()
        {
            go = new GameObject("IconViewRingsTest");
            UnitEquipment equipment = go.AddComponent<UnitEquipment>();
            UnitEquipmentIconView view = go.AddComponent<UnitEquipmentIconView>();

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Ring1,
                new Item(new ItemDefinition { id = "ring", equipSlot = "Ring", iconKey = "item.ring.icon", maxStack = 1 }), out _));
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Ring2,
                new Item(new ItemDefinition { id = "ring", equipSlot = "Ring", iconKey = "item.ring.icon", maxStack = 1 }), out _));
            view.Refresh();

            SpriteRenderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.IsTrue(renderers[2].enabled);
            Assert.IsTrue(renderers[3].enabled);
            Assert.AreSame(ringIcon, renderers[2].sprite);

            Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Ring1, out _));
            view.Refresh();
            Assert.IsFalse(renderers[2].enabled);
            Assert.IsTrue(renderers[3].enabled);
        }

        private static void DestroyObject(Object target)
        {
            if (target != null)
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
