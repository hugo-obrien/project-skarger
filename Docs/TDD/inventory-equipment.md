# Инвентарь и экипировка (Roadmap 1.1)

Спека: `Docs/Specs/003-inventory-equipment.md`.

## Структура кода

- `Assets/_Project/Scripts/Items/Item.cs` — runtime-экземпляр (`ItemDefinition`).
- `Assets/_Project/Scripts/Items/ItemStack.cs` — стопка (`Item`, `Count`, `MaxStack`, `Add`/`Remove`).
- `Assets/_Project/Scripts/Items/Inventory.cs` — компонент инвентаря (20 слотов по умолчанию, стекование, перенос/обмен, события `Changed`).
- `Assets/_Project/Scripts/Equipment/`:
  - `EquipmentSlotType` (`Weapon`, `Armor`, `Ring1`, `Ring2`), `ItemEquipSlot` (`None`, `Weapon`, `Armor`, `Ring`);
  - `EquipmentSlotRules` — совместимость слота и предмета;
  - `UnitEquipment` — слоты экипировки, атомарные операции с инвентарём, пересчёт статов и оружия;
  - `EquipmentEffects`/`StatsBaseline` — аддитивные модификаторы от экипировки и пересчёт от базы;
  - `UnitEquipmentIconView` — временные мировые иконки экипированного над персонажем.
- `Assets/_Project/Scripts/Combat/WeaponProfileFactory.cs`, `EquipmentWeaponProvider.cs` — оружие из конфига → боевой профиль.
- `Assets/_Project/Scripts/UI/Inventory/` — `InventoryUI`, `InventorySlotUI` (сетка 5×4, 4 слота экипировки, drag-and-drop).
- `Assets/_Project/Resources/Prefabs/InventoryUI.prefab` — префаб UI инвентаря; экземпляр добавлен в `SampleScene`.
- `Assets/_Project/Prefabs/Unit.prefab` — на юнитов добавлены `Inventory`, `UnitEquipment`, `UnitEquipmentIconView`.

## Конфиги

- `Assets/StreamingAssets/Configs/Tables/items.csv`: колонки `equipSlot` (`None/Weapon/Armor/Ring`) и `weaponId` (ссылка на `WeaponDefinition.id` для оружия).
- `Assets/StreamingAssets/Configs/Tables/item_modifiers.csv`: `itemId,stat,value` (аддитивные модификаторы экипируемых предметов).
- `Assets/StreamingAssets/Configs/Weapons/*.json`: оружие (`iron_sword.json`, `bow.json` и т.д.).

## Управление

- **I** (`GameControl.ToggleInventory`) — открыть/закрыть окно инвентаря (только в `Gameplay`-режиме; в консоли карта `GameControl` отключена).
- Окно показывает инвентарь первого выделенного живого player-юнита (`UnitFaction.User`) с компонентом `Inventory`.
- **Drag-and-drop:**
  - инвентарь → инвентарь: `TryMoveStack` (перенос/объединение/обмен);
  - инвентарь → слот экипировки: `TryEquipFromInventory` (при занятом слоте — обмен, если предмет совместим);
  - слот экипировки → инвентарь: `TryUnequipToInventorySlot` (обмен на совместимый одиночный предмет);
  - дроп вне слотов отменяется.
- UI не модальный: мир продолжает жить; клики по UI не проходят в мир (`UiUtils.IsPointerOverUI()`).

## Консоль

- `give <itemId> [count]` — выдать предмет(ы) первому выделенному живому player-юниту с инвентарём (например, `give health_potion 5`, `give iron_sword`).
- `help` выводит список команд, включая `give`.

## Эффекты экипировки

- `StatsBaseline` снимается в `UnitEquipment.Awake`; пересчёт идёт от базы при каждом изменении экипировки:
  `effective(stat) = max(min(stat), baseline + Σ modifiers)`.
- Статы MVP: `MaxHealth`, `WalkSpeed`, `RunSpeed`, `Acceleration`, `TurnSpeed`.
- `MaxHealth` обновляет `UnitHealth` с сохранением доли здоровья (`Unit.RefreshStats()`); `Acceleration` применяется к `NavMeshAgent` через `UnitMovement.RefreshFromStats()`.
- Экипированное оружие подменяет `IWeaponProvider` (`EquipmentWeaponProvider`): профиль строится `WeaponProfileFactory` из `WeaponDefinition`; без оружия/при неизвестном `weaponId` — fallback на `DefaultWeaponProvider`. При смене оружия в бою состояние атаки пересоздаётся.

## Иконки экипированного

- `UnitEquipmentIconView` показывает до 4 `SpriteRenderer` над персонажем (billboard к камере) по `iconKey` через `ConfigAssetResolver`; при отсутствии иконки слот скрыт; при смерти юнита иконки скрываются.

## Тесты

См. `Docs/TDD/testing.md`: `InventoryTests`, `UnitEquipmentTests`, `UnitEquipmentStatsTests`, `UnitEquipmentWeaponTests`, `UnitEquipmentIconViewTests`, `EquipmentEffectsTests`, `WeaponProfileFactoryTests`, `EquipmentWeaponProviderTests`, `InventoryUITests` (PlayMode).
