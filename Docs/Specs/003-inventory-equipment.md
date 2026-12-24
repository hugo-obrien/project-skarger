# 003. Система инвентаря и экипировки (Roadmap 1.1)

- **Статус:** done (реализовано; см. `Docs/TDD/inventory-equipment.md`)
- **Roadmap:** 1.1 Система снаряжения (инвентарь)
- **Связанные документы:** `Docs/GDD/GDD.md` (4.4 Снаряжение), `Docs/TDD/config-system.md`, `Docs/Specs/002-config-system.md`
- **Метки:** **[РЕШЕНИЕ]** — подтверждено; **[ДОПУЩЕНИЕ]** — предложено при финализации спеки, не блокирует старт, уточняется при реализации; **[ГИПОТЕЗА]** — числа/баланс, только для тестовых данных.

## Цель и контекст

Базовая система инвентаря и экипировки персонажей на данных из конфигов:
- хранить предметы в слотах инвентаря (стеки, перемещение, удаление);
- экипировать оружие/броню/кольца в слоты;
- считать эффекты экипировки на статы и менять боевой профиль экипированным оружием;
- дать минимальный UI (сетка + drag-and-drop) и временное отображение экипированного через иконки у персонажа;
- не заниматься визуальной настройкой слотов на модели, анимациями и т.п. (Roadmap 1.1).

Опирается на готовую систему конфигов (`ItemDefinition`, `WeaponDefinition`, `ConfigLoader`, `ConfigAssetResolver`,
`DisplayNameLocalizer`). Состояние кода на момент спеки (важно для решений ниже):
- `ConfigDatabase` нигде в runtime-коде не загружается (только тесты/Editor-валидатор) — нужен runtime-доступ (блок 2).
- `UnitStats` — сериализуемый класс на `Unit`; `walkSpeed/runSpeed` читаются в `UnitMovement.Tick` каждый кадр, `turnSpeed` — в `Unit` каждый кадр,
  `acceleration` копируется в `NavMeshAgent` один раз в `UnitMovement.Initialize`, `maxHealth` копируется в `UnitHealth` в `Unit.Awake` через `UnitHealth.Initialize`.
- `UnitHealth.Initialize(newMax)` уже сохраняет долю текущего здоровья (`cur/prevMax * newMax`), игнорирует мёртвых и `newMax <= 0`.
- `UnitCombat` берёт `IWeaponProvider` через `GetComponent` (если нет — добавляет `DefaultWeaponProvider`), есть `SetWeaponProvider`;
  состояния атаки получают `WeaponProfile` в момент создания состояния.
- `CsvTableParser` заполняет публичные поля DTO по имени колонки (без учёта регистра); отсутствующие колонки допустимы (поле остаётся по умолчанию),
  пустое значение для `int/float/bool/enum` — ошибка, для `string` — допустимо.

## Принятые решения [РЕШЕНИЕ]

1. **Слоты экипировки:** `Weapon`, `Armor`, `Ring1`, `Ring2`. Предмет с `equipSlot = Ring` подходит в оба кольца.
2. **Инвентарь:** фиксированное число слотов, по умолчанию 20 (`[SerializeField] capacity`); вес (`weight`) только справочный (без ограничений).
3. **`items.csv`:** новая колонка `equipSlot` (`None`/`Weapon`/`Armor`/`Ring`; пусто = `None`). `armorClass` в 1.1 **не** вводим.
4. **Модификаторы:** отдельная таблица `Tables/item_modifiers.csv` (`itemId,stat,value`; аддитивно; несколько строк на предмет);
   валидация: существование `itemId`, допустимость `stat`, конечность `value`.
5. **`StatType` (MVP):** `MaxHealth`, `WalkSpeed`, `RunSpeed`, `Acceleration`, `TurnSpeed`.
6. **Оружие входит в 1.1:** экипированное оружие меняет боевой профиль через `IWeaponProvider` (`WeaponDefinition` → `WeaponProfile`);
   без оружия — fallback на `DefaultWeaponProvider`.
7. **UI:** открытие клавишей **I** (новый action в `GameControls`), сетка **5×4** (20 слотов); drag-and-drop: перемещение/объединение/обмен стопок;
   перетаскивание на занятый слот экипировки — **обмен**, если предмет совместим со слотом; drag-and-drop между инвентарём и экипировкой в обе стороны.
8. **Временные иконки экипированного:** над/сбоку персонажа (`UnitEquipmentIconView`), иконка через `ConfigAssetResolver` по `iconKey`;
   **если иконки нет — слот иконки скрывается** (единое поведение; заглушки в мире нет).
9. **`displayName` в конфигах — ключ локализации**, fallback на ключ as is (`DisplayNameLocalizer`, уже реализовано). Локализованный текст в конфиги не пишется.
10. **`itemType`:** существующее строковое поле; допустимые значения в 1.1: `Consumable`, `Weapon`, `Armor`, `Ring`, `Quest`, `CraftingMaterial`
    (регистр игнорируется). Примеры в `items.csv` (`Consumable`, `Weapon`) остаются валидными. `equipSlot` — отдельное поле.

## Scope (вертикальные срезы)

### 1. Ядро предметов и инвентаря (без UI)

Namespace: `_Project.Scripts.Items`.

#### `Item`
- Обычный C#-класс, runtime-экземпляр: `ItemDefinition Definition`, `string Id => Definition.id`.
- Конструктор `Item(ItemDefinition)`: `null` → `ArgumentNullException`.
- Идентичность экземпляра нужна, чтобы экипировка/снятие возвращали тот же объект (задел под прочность/зачарования). Два `Item` с одним `id` — разные экземпляры.

#### `ItemStack`
- Обычный C#-класс: `Item Item`, `int Count`, `int MaxStack => Item.Definition.maxStack`, `bool IsFull`, `bool IsEmpty` (`Item == null || Count <= 0`).
- Конструктор `ItemStack(Item, int count)`: `1 <= count <= MaxStack`, иначе `ArgumentException`.
- `bool CanStackWith(Item other)` = `other != null && Item.Id == other.Id && Item.Definition.stackable`.
- `int Add(int n)` — добавляет не более `MaxStack - Count`, возвращает принятое; `bool Remove(int n)` — `n > 0 && n <= Count`, иначе `false` без изменений.
- Мутаторы публичные, но контракт: менять стопки инвентаря только через `Inventory` (shortcut: без `internal`/read-only-обёртки, потому что тестовая сборка отдельная; усилить при появлении внешних потребителей).

#### `Inventory` (MonoBehaviour на персонаже)
- `[SerializeField] int capacity = 20`; хранилище `ItemStack[]` (`null` = пустой слот), создаётся **лениво** при первом обращении (не зависит от `Awake`, чтобы тестироваться в EditMode);
  `Initialize(int capacity)` — для кода/тестов, допустимо только пока инвентарь пуст.
- Чтение: `int Capacity`, `IReadOnlyList<ItemStack> Slots`, `int CountOf(string itemId)`, `float TotalWeight` (сумма `Count * weight`, только для отображения), `event Action Changed`.
- Изменение (все возвращают `bool`, **при `false` состояние не меняется и `Changed` не вызывается**):
  - `bool CanAdd(ItemDefinition def, int count)`;
  - `bool TryAdd(ItemDefinition def, int count)` — создаёт `Item` сам; для нестекуемых создаёт `count` отдельных `Item`;
  - `bool TryAddItem(Item item)` — кладёт готовый экземпляр (count = 1; возврат снятого предмета с сохранением идентичности);
  - `bool TryRemove(string itemId, int count)` — по `id` суммарно; порядок снятия: с последних подходящих слотов к первым;
  - `bool TryRemoveAt(int slotIndex, int count, out ItemStack removed)` — `removed` новая стопка с тем же `Item`; `count > stack.Count` → `false` (без усечения);
  - `bool TryMoveStack(int from, int to)`;
  - `bool TryReplaceItemAt(int slotIndex, Item incoming, out Item outgoing)` — служебный для обмена с экипировкой: слот пуст (`outgoing = null`) или содержит стопку из **одного** предмета
    (`outgoing` = он, на его место кладётся `incoming`); `incoming == null` — просто изъять.

#### Семантика и инварианты
- **Атомарность:** любая операция либо применяется целиком, либо не меняет ничего. `TryAdd` сначала считает свободное место
  (`Σ(MaxStack - Count)` по совпадающим стопкам + `пустые слоты * MaxStack`), и только при `место >= count` меняет состояние. Нехватка места → `false`.
- **Стекование:** по `ItemDefinition.id`, только `stackable`, `Count <= maxStack`. Порядок заполнения: сначала существующие неполные стопки в порядке индексов, затем пустые слоты в порядке индексов.
- Нестекуемый предмет = стопка из 1 (`maxStack = 1`); два нестекуемых предмета никогда не объединяются.
- **`TryMoveStack(from, to)`:**
  - индексы вне диапазона, `from == to`, пустой `from` → `false`;
  - `to` пуст → стопка целиком переезжает;
  - один `id`, стекуемые: переносится `min(from.Count, MaxStack - to.Count)`; остаток остаётся в `from`; если `to` уже полон (перенос 0) → `false`;
  - разные предметы (или нестекуемые одного `id`) → стопки меняются местами.
- **Нет пустых «живых» стопок:** стопка с `Count == 0` удаляется из слота (слот становится `null`).
- **События:** `Changed` вызывается ровно один раз на успешную операцию, после того как состояние полностью согласовано; обработчики не должны менять инвентарь внутри `Changed`.
- Некорректные аргументы (`def == null`, `count <= 0`, индекс вне диапазона) → `false`, исключения не выбрасываются (кроме конструкторов `Item/ItemStack`).

### 2. Экипировка

Namespace: `_Project.Scripts.Equipment`.

- `enum EquipmentSlotType { Weapon, Armor, Ring1, Ring2 }`.
- `enum ItemEquipSlot { None, Weapon, Armor, Ring }` — значение из `items.csv` (`ItemDefinition.TryGetEquipSlot(out ItemEquipSlot)`: пусто → `None`, неизвестное → `false`).
- Правило совместимости (`EquipmentSlotRules.Accepts(EquipmentSlotType slot, ItemEquipSlot itemSlot)`): `Weapon↔Weapon`, `Armor↔Armor`, `Ring1/Ring2↔Ring`; `None` не подходит никуда.
- `UnitEquipment` (MonoBehaviour на персонаже; ленивая инициализация, `Unit` опционален — без `Unit` статы/бой не затрагиваются, что позволяет тестировать в EditMode):
  - `Item Get(EquipmentSlotType slot)`, `event Action Changed` (один раз на успешную операцию);
  - `bool CanEquip(EquipmentSlotType slot, Item item)`;
  - `bool TryEquip(EquipmentSlotType slot, Item item, out Item replaced)` — прямая установка (без инвентаря); `replaced` — прежний предмет слота или `null`;
  - `bool TryUnequip(EquipmentSlotType slot, out Item item)`;
  - с инвентарём (атомарно относительно **обоих** хранилищ; события обоих вызываются после согласования состояния, по одному разу):
    - `bool TryEquipFromInventory(Inventory inv, int invSlotIndex, EquipmentSlotType slot)`: предмет в слоте инвентаря — стопка из одного совместимого предмета.
      Слот экипировки пуст → предмет переезжает. Занят → **обмен**: прежний предмет кладётся в тот же слот инвентаря (место гарантировано, т.к. слот освобождается);
    - `bool TryUnequipToInventory(EquipmentSlotType slot, Inventory inv)` — в первый подходящий/пустой слот через `TryAddItem`; нет места → `false`, состояние не меняется;
    - `bool TryUnequipToInventorySlot(EquipmentSlotType slot, Inventory inv, int invSlotIndex)` — для drag на конкретный слот: целевой пуст → предмет кладётся;
      занят одиночным совместимым со `slot` предметом → **обмен** (предмет из инвентаря экипируется); иначе `false`.
- Ограничения: если на `Unit` и `unit.IsDead` — все операции экипировки возвращают `false` **[ДОПУЩЕНИЕ]**. Смена экипировки в бою разрешена, без кулдауна **[ДОПУЩЕНИЕ]**.
- Перемещение `Ring1 ⇄ Ring2` и быстрая экипировка двойным кликом — вне 1.1.

### 3. `EquipmentEffects` — влияние на статы

Namespace: `_Project.Scripts.Equipment` (`StatType`, `StatModifier` — `_Project.Scripts.Units.Stats`, рядом с `UnitStats`).

- `enum StatType { MaxHealth, WalkSpeed, RunSpeed, Acceleration, TurnSpeed }`; `struct StatModifier { StatType stat; float value; }` (аддитивный).
- `EquipmentEffects` — обычный C#-класс (EditMode-тестируем):
  - `static float Sum(IEnumerable<Item> equipped, ConfigDatabase db, StatType stat)` / `GetAllModifiers(...)` — суммирует модификаторы всех экипированных предметов
    (модификаторы берутся из `db.ItemModifiers` по `item.Id`);
  - `static void Apply(UnitStats target, StatsBaseline baseline, IReadOnlyDictionary<StatType,float> sums)`.
- `StatsBaseline` (struct) — снимок **базовых** значений пяти статов из `UnitStats`: снимается в `UnitEquipment.Awake` **до** первого применения.

#### Правило пересчёта (без накопления)
```
effective(stat) = max(min(stat), baseline(stat) + Σ modifiers(stat) по ВСЕМ экипированным предметам)
```
- Пересчёт всегда идёт от `baseline`, а не от текущего значения → повторное применение идемпотентно, снятие предмета возвращает базу точно.
- Нижние границы повторяют `[Min]` в `UnitStats`: `MaxHealth ≥ 1`, `WalkSpeed ≥ 0.05`, `RunSpeed ≥ 0.05`, `Acceleration ≥ 0`, `TurnSpeed ≥ 0`.
- Первое применение — в `UnitEquipment.Start` (после `Awake` всех компонентов, чтобы `Unit.Awake` успел инициализировать здоровье/движение базовыми значениями); далее — на каждый `UnitEquipment.Changed`.
- `Unit.Stats` остаётся единственным источником значений для `UnitMovement`/`Unit` (они читают поля каждый кадр, их менять не нужно), кроме двух мест, где значение копируется:
  - в `Unit` добавляется `RefreshStats()` (фасад): `health.Initialize(stats.maxHealth)` + `movement.RefreshFromStats()`;
  - в `UnitMovement` добавляется `RefreshFromStats()` (применяет `acceleration` к `NavMeshAgent`, если `agent.isOnNavMesh`; `Initialize` переиспользует этот метод).
- **`MaxHealth`:** используется существующая логика `UnitHealth.Initialize` — **доля здоровья сохраняется** (`cur/prevMax * newMax`).
  Пример: 50/100 + кольцо `+10` → 55/110; снятие → 50/100. Это исключает лечение «надел/снял». Мёртвые юниты не меняются (`Initialize` игнорирует). Новый API у `UnitHealth` не нужен.
- Ограничение MVP **[РЕШЕНИЕ как shortcut]**: `UnitStats` перезаписывается напрямую; сторонние runtime-изменения этих пяти полей (баффы, правки в инспекторе во время игры) будут перезаписаны при следующем пересчёте.
  Апгрейд — когда появится общий пайплайн статов (Roadmap 1.2+).

### 4. Оружие: `WeaponDefinition` → `WeaponProfile` → бой

Связь «предмет → оружие»: **новая колонка `weaponId`** в `items.csv` (ссылка на `WeaponDefinition.id`) **[ДОПУЩЕНИЕ, необходимо для решения 6]**; обязательна для `equipSlot = Weapon`, запрещена для остальных.

#### Конвертация (`WeaponProfileFactory.Create(WeaponDefinition def, ConfigAssetResolver resolver, WeaponProfile fallback)`)
| `WeaponProfile` | Источник |
|---|---|
| `minRange`, `maxRange`, `damage`, `attackCooldown` | напрямую из `WeaponDefinition` |
| `usesProjectile`, `projectileSpeed`, `projectileHitRadius` | напрямую из `WeaponDefinition` |
| `projectilePrefab` | `resolver.TryResolveProjectile(def)` → `GameObject.GetComponent<Projectile>()`; не найдено → `fallback.projectilePrefab` |
| `hitEffectPrefab` | `resolver.TryResolveHitVfx(def)`; не найдено → `fallback.hitEffectPrefab` |
| `hitEffectLifetime` | `fallback.hitEffectLifetime` (в `WeaponDefinition` поля нет; отдельное поле — вне 1.1) |
| тип атаки | `def.TryGetAttackType` (`Melee/Ranged/Spell`) — определяет, какое из свойств провайдера вернёт профиль |

`fallback` — профиль того же `AttackType` из исходного `IWeaponProvider` юнита (`DefaultWeaponProvider`), чтобы префабы снарядов, заданные в сцене, не терялись.

#### Провайдер
- `EquipmentWeaponProvider : IWeaponProvider` — **обычный C#-класс** (не компонент, поэтому не конфликтует с `GetComponent<IWeaponProvider>()`).
  Конструктор принимает `IWeaponProvider fallback`; `SetWeapon(WeaponProfile, AttackType)`, `ClearWeapon()`.
  - `MeleeProfile/RangedProfile/SpellProfile`: профиль экипированного оружия, если его `AttackType` совпадает со свойством, иначе — `fallback.*Profile`;
  - `CurrentAttackType`: тип экипированного оружия, а без оружия — `fallback.CurrentAttackType`.
- `UnitEquipment.Start`: `fallback = GetComponent<IWeaponProvider>()` (к этому моменту `UnitCombat.Awake` гарантирует наличие `DefaultWeaponProvider`), затем
  `unit.Combat.SetWeaponProvider(new EquipmentWeaponProvider(fallback))` — провайдер подключается один раз.
- На изменение слота `Weapon`: профиль строится заново (`WeaponProfileFactory`) → `SetWeapon`/`ClearWeapon`. Если `combat.IsActive && combat.HasValidTarget`, вызывается
  `combat.Attack(combat.Target, force: true)`, чтобы пересоздать состояние атаки с новым профилем (состояния держат профиль, полученный при создании).
  Побочный эффект **[ДОПУЩЕНИЕ]**: таймер атаки сбрасывается; в 1.1 принимается.
- Ошибки: `weaponId` не найден в `Weapons` в runtime (в норме отсекается валидацией) → `LogUtil`-предупреждение, профиль не меняется (остаётся fallback).
- `DefaultWeaponProvider` остаётся как fallback и для юнитов без `UnitEquipment`; комментарии-«заглушка» в нём обновить (блок 11).

### 5. Расширение конфигов под 1.1

#### `ItemDefinition` (`Tables/items.csv`) — итоговые поля
| Колонка | Тип C# | Обязательна | Правила |
|---|---|---|---|
| `id` | `string` | да | как сейчас (`^[a-z0-9][a-z0-9_.-]*$`, уникален) |
| `displayName` | `string` | да | ключ локализации, как сейчас |
| `weight` | `float` | да | конечное, `>= 0` (справочно) |
| `stackable` | `bool` | да | |
| `maxStack` | `int` | да | `>= 1`; не стекуемый → `1` |
| `itemType` | `string` | да | один из `Consumable, Weapon, Armor, Ring, Quest, CraftingMaterial` (регистр игнорируется) |
| `iconKey` | `string` | нет | ключ каталога ассетов; пусто → `item.default.icon` (как сейчас в `ConfigAssetResolver`) |
| **`equipSlot`** | `string` | нет | `None/Weapon/Armor/Ring`, пусто = `None`; иное значение → ошибка |
| **`weaponId`** | `string` | нет | см. ниже |

`equipSlot` и `weaponId` — `string` (а не enum), потому что `CsvTableParser` считает пустое значение enum-поля ошибкой, а здесь пусто = `None`; в `ItemDefinition` добавляется `TryGetEquipSlot(out ItemEquipSlot)` по образцу `WeaponDefinition.TryGetAttackType`.
Старые CSV с неэкипируемыми типами (`Consumable`/`Quest`/`CraftingMaterial`) без новых колонок остаются валидными;
для `itemType` `Weapon`/`Armor`/`Ring` новые колонки обязательны (существующие тесты не ломаются).

Дополнительные правила `ConfigValidator.ValidateItem` **[ДОПУЩЕНИЕ]**:
- `equipSlot ≠ None` ⇒ `itemType` совпадает с `equipSlot` (`Weapon/Armor/Ring`) и наоборот: `itemType ∈ {Weapon, Armor, Ring}` ⇒ `equipSlot` задан и совпадает;
- `equipSlot ≠ None` ⇒ `stackable = false`, `maxStack = 1`;
- `weaponId`: обязателен при `equipSlot = Weapon` и должен существовать среди загруженных `Weapons` (оружие загружается раньше предметов — уже так в `ConfigLoader`); при других `equipSlot` должен быть пустым.

#### `ItemModifierDefinition` (`Tables/item_modifiers.csv`)
| Колонка | Тип C# | Правила |
|---|---|---|
| `itemId` | `string` | предмет существует в `Items`, и у него `equipSlot ≠ None` **[ДОПУЩЕНИЕ]** |
| `stat` | `string` | значение `StatType` (регистр игнорируется; числа запрещены); неизвестное → ошибка |
| `value` | `float` | конечное (парсер уже отвергает NaN/Infinity/пусто); `0` допустимо; знак любой |

- Не `IConfigDefinition` (нет собственного `id`). Пара `(itemId, stat)` уникальна — дубликат → ошибка **[ДОПУЩЕНИЕ]**. Несколько строк на предмет (разные `stat`) разрешены; значения аддитивны.
- Загрузка: `ConfigLoader.LoadItemModifiers` вызывается **после** `LoadItems`; отсутствие файла = модификаторов нет (как для `items.csv`). Ошибки — `ConfigValidationError(file, line, "itemId"/"stat"/"value", …)`; `ConfigLoadException` с полным списком.
- Хранение: `ConfigDatabase.ItemModifiers` — `ItemModifierTable` с `IReadOnlyList<StatModifier> Get(string itemId)` (пустой список, если нет).
- Строка с невалидным `itemId` не попадает в таблицу (как невалидные предметы не регистрируются).

#### Runtime-доступ к конфигам [ДОПУЩЕНИЕ]
Статический `GameConfig` (`Database`, `Assets`): ленивая загрузка `ConfigLoader.LoadFromStreamingAssets()` и `ConfigAssetResolver.LoadDefault()`; при `ConfigLoadException` — `LogUtil.Error` и пустая база (игра не падает, предметы недоступны).
Shortcut: статический синглтон без перезагрузки; заменить на инъекцию из `BootstrapManager`, когда появится второй потребитель/hot-reload.

#### Тестовые данные (все числа — **[ГИПОТЕЗА]**, только для проверки механики, не баланс)
`items.csv`:
```
id,displayName,weight,stackable,maxStack,itemType,iconKey,equipSlot,weaponId
health_potion,item.health_potion.name,0.5,true,10,Consumable,,,
iron_sword,item.iron_sword.name,3.0,false,1,Weapon,,Weapon,iron_sword
short_bow,item.short_bow.name,1.5,false,1,Weapon,,Weapon,bow
leather_armor,item.leather_armor.name,5.0,false,1,Armor,,Armor,
ring_of_vigor,item.ring_of_vigor.name,0.1,false,1,Ring,,Ring,
ring_of_swiftness,item.ring_of_swiftness.name,0.1,false,1,Ring,,Ring,
```
`item_modifiers.csv`:
```
itemId,stat,value
leather_armor,MaxHealth,20
ring_of_vigor,MaxHealth,10
ring_of_swiftness,WalkSpeed,0.5
ring_of_swiftness,RunSpeed,0.5
```
`Weapons/iron_sword.json`: `attackType = Melee`, `minRange 0`, `maxRange 2`, `damage 12`, `attackCooldown 1.2`, без снаряда. `short_bow` использует существующий `bow.json`.
`iconKey` у тестовых предметов пустые (иконки добавляются в `ConfigAssetCatalog` по мере появления спрайтов; без них UI показывает текстовую заглушку, а мир скрывает иконку — см. п. 6/7).

### 6. UI инвентаря

Namespace: `_Project.Scripts.UI.Inventory` (uGUI/TMP, как остальной UI проекта).

- **Открытие:** новый action `ToggleInventory` в action map `GameControl`, binding `<Keyboard>/i`; `GameControls.inputactions` правится через Unity, затем регенерируется C#-обёртка (`Input/GameControls.cs`);
  `GameControlsActionMapsTests` дополняется проверкой наличия action. Инвентарь **не модальный** (RTWP продолжается); `GameControl`-карта остаётся активной, клики по UI блокируют мир через существующий `UiUtils.IsPointerOverUI()`
  (`CrpgInputController`, `RightClickHandler`, `CameraController`). В режиме `Console` карта `GameControl` отключена — инвентарь не открывается и не мешает вводу консоли.
- **Чей инвентарь:** первого персонажа из `SelectionGroup.GetPlayerControlledUnits()`, у которого есть `Inventory` **[ДОПУЩЕНИЕ]**; при смене выделения окно переключается на нового; если подходящего нет — окно закрывается/пустое состояние.
- **Сетка:** 5 колонок × `ceil(capacity/5)` строк (для 20 — 5×4). Рядом 4 слота экипировки (`Weapon`, `Armor`, `Ring1`, `Ring2`).
- **Слот:** иконка (`ConfigAssetResolver.TryResolveItemIcon`), счётчик (если `Count > 1`); если иконки нет — текстовая заглушка с `DisplayNameLocalizer.Localize(...)` (до локализации — ключ).
  Обновление по `Inventory.Changed` / `UnitEquipment.Changed`. Тултипы, разделение стопки, «выбросить» — вне 1.1.
- **Drag-and-drop** (`IBeginDragHandler/IDragHandler/IEndDragHandler/IDropHandler`, перетаскивается стопка целиком; визуальный «призрак» следует за курсором):
  | Откуда → Куда | Операция | Результат |
  |---|---|---|
  | инвентарь → инвентарь | `TryMoveStack` | перемещение в пустой / объединение / обмен |
  | инвентарь → слот экипировки | `TryEquipFromInventory` | пустой слот — экипировать; занятый — **обмен**, если предмет совместим; несовместим — отказ |
  | слот экипировки → инвентарь | `TryUnequipToInventorySlot` | пустой слот инвентаря — снять; занятый совместимым — **обмен**; иначе отказ |
  | куда угодно → вне слотов | — | ничего не происходит, «призрак» возвращается |
  Отказ — без изменения состояния; визуальную индикацию ошибки (кроме возврата иконки) не делаем.
- Требования к сцене: `EventSystem` с `InputSystemUIInputModule` и `GraphicRaycaster` на Canvas — проверить в блоке 9 (если нет — добавить через Unity-инструменты).

### 7. Временные иконки экипированного

- `UnitEquipmentIconView` (MonoBehaviour на персонаже): до 4 мировых иконок (`SpriteRenderer`) рядком над персонажем, смещение настраивается в инспекторе (`localOffset`), в `LateUpdate` поворачиваются к камере (billboard).
- Подписка на `UnitEquipment.Changed`; иконка берётся через `ConfigAssetResolver.TryResolveItemIcon`; **если не разрешилась — иконка этого слота скрыта**; пустой слот — скрыт.
- Все иконки скрываются при смерти юнита (`Unit.Died`). Никаких сокетов на модели, анимаций и визуала оружия в руке.

## Non-goals

- Настройка слотов на модели, анимации экипировки, визуал оружия в руке.
- Полноценная система статов/баффов/дебаффов (для MVP — аддитивные модификаторы экипировки).
- `armorClass` и расчёт защиты/брони; требования к уровню/атрибутам; прочность.
- Ограничение ёмкости по весу; разделение стопок; выбрасывание/уничтожение предметов; тултипы; быстрая экипировка по двойному клику; `Ring1 ⇄ Ring2`.
- Крафт, экономика, торговля, сохранение/загрузка инвентаря, лут и подбор предметов из мира.
- Эффекты расходников (`health_potion` — только хранится).
- Локализация UI (до системы локализации — ключи/заглушки).
- Addressables (каталог ассетов остаётся через `ConfigAssetCatalog`).

## Влияние на существующие системы/документы

| Область | Изменение |
|---|---|
| `Config/` | `ItemDefinition` (+`equipSlot`, `weaponId`, `TryGetEquipSlot`), новый `ItemModifierDefinition`, `ConfigValidator`, `ConfigLoader` (`LoadItemModifiers`), `ConfigDatabase.ItemModifiers`, `ConfigPaths` (путь таблицы), `GameConfig` |
| `Units/` | `Unit.RefreshStats()`; `UnitMovement.RefreshFromStats()`; `UnitHealth` без изменений |
| `Combat/` | новые `WeaponProfileFactory`, `EquipmentWeaponProvider`; `DefaultWeaponProvider` без изменения контракта (обновить комментарии) |
| Input | action `ToggleInventory` + регенерация `GameControls.cs`; тест карт |
| Scene/Prefabs | `Inventory`, `UnitEquipment`, `UnitEquipmentIconView` на играбельных юнитах `SampleScene` и префабах для `DevSpawner` (только через Unity MCP); Canvas/EventSystem инвентаря |
| Dev | консольная команда `give <itemId> [count]` (первому выделенному юниту) — единственный способ получить предметы в 1.1 |
| Тесты | существующие тесты конфигов не ломаются (новые колонки опциональны); добавляются новые (ниже) |
| Docs | `Docs/TDD/inventory-equipment.md` (новый), `Docs/TDD/config-system.md` (новые колонки/таблица), `Docs/Roadmap.md` (1.1), `Docs/Manual-Test-Checklist.md`, `AGENTS.md` (раскладка `Items/`, `Equipment/`, `UI/Inventory/`; пометка про `DefaultWeaponProvider`) |

## Критерии приёмки (AC)

1. **Конфиги:** `items.csv` с `equipSlot`/`weaponId` и `item_modifiers.csv` загружаются; ошибки (неизвестный `equipSlot`/`itemId`/`stat`/`weaponId`, нарушение правил `itemType`↔`equipSlot`, дубликат `(itemId, stat)`, нестекуемость экипировки)
   дают `ConfigLoadException` со строкой/полем; `Tools → Configs → Validate` проходит на штатных данных; старые CSV с неэкипируемыми типами (`Consumable`/`Quest`/`CraftingMaterial`) без новых колонок грузятся;
строки с `itemType` `Weapon`/`Armor`/`Ring` теперь требуют соответствующий `equipSlot` (и `weaponId` для оружия).
2. **Инвентарь:** 20 слотов по умолчанию (`capacity` настраивается); `TryAdd` атомарен, стекует по `id` до `maxStack` (сначала в существующие стопки), при нехватке места возвращает `false` и ничего не меняет;
   `TryRemove/TryRemoveAt/TryMoveStack` по правилам из п. 1; `Changed` — один раз на успешную операцию, ни разу на неуспешную.
3. **Экипировка:** слоты `Weapon/Armor/Ring1/Ring2`; `Ring` подходит в оба кольца; несовместимый предмет не экипируется; экипировка/снятие через инвентарь атомарны (при нехватке места снятие невозможно, всё остаётся как было); обмен в занятый слот работает.
4. **Статы:** при экипировке/снятии `UnitStats` пересчитывается от базы без накопления (повторные циклы экип/снятие возвращают точно базу); два кольца складываются; `MaxHealth` обновляет `UnitHealth` с сохранением доли здоровья;
   `Acceleration` попадает в `NavMeshAgent`; значения не опускаются ниже нижних границ `UnitStats`.
5. **Оружие:** экипировка `iron_sword` / `short_bow` меняет `CurrentAttackType` и профиль атаки юнита (дальность/урон/кулдаун из `WeaponDefinition`); снятие возвращает профиль `DefaultWeaponProvider`;
   смена оружия во время активной атаки применяет новый профиль без исключений.
6. **UI:** `I` открывает/закрывает окно сетки 5×4 + 4 слота экипировки; все drag-and-drop сценарии из таблицы п. 6 работают; клики по окну не выбирают юнитов и не отдают команд; камера/консоль не ломаются.
7. **Иконки у персонажа:** экипированные предметы с разрешимой иконкой показываются над персонажем и обновляются при смене экипировки; без иконки слот скрыт; при смерти скрываются.
8. **Качество:** компиляция без ошибок/предупреждений, `read_console` чистая, EditMode-тесты зелёные, PlayMode-проверка по чек-листу выполнена, независимое ревью (`reviewer`) пройдено, документация обновлена.

## Тест-план

### EditMode (NUnit, `ProjectSkarger.Tests.EditMode`)
- **`ItemStackTests`:** конструктор (границы `count`), `CanStackWith`, `Add/Remove`, `IsFull/IsEmpty`.
- **`InventoryTests`:** атомарный `TryAdd` (успех, ровно в лимит, переполнение с проверкой «ничего не изменилось»), порядок стекования (существующие → пустые), нестекуемые, `TryRemove` (в т.ч. по нескольким стопкам и недостаточное количество),
  `TryRemoveAt`, `TryMoveStack` (пустой/merge/частичный merge/полный целевой/swap/`from==to`/вне диапазона), `TryReplaceItemAt`, `CountOf`, `TotalWeight`, события (счётчик вызовов на успех/неуспех).
- **`UnitEquipmentTests`:** матрица `EquipmentSlotRules`, `Ring` в оба слота, `TryEquip/TryUnequip`, `TryEquipFromInventory` (пустой слот, обмен, несовместимый), `TryUnequipToInventory` при полном инвентаре (состояние не меняется),
  `TryUnequipToInventorySlot` (пустой/обмен/отказ), события.
- **`EquipmentEffectsTests`:** сумма модификаторов, два кольца, пересчёт от базы без накопления (N циклов), нижние границы, `MaxHealth` + `UnitHealth.Initialize` (доля сохраняется), предмет без модификаторов.
- **`WeaponProfileFactoryTests` / `EquipmentWeaponProviderTests`:** маппинг полей, fallback префабов, выбор профиля по `AttackType`, `CurrentAttackType` с оружием/без.
- **Конфиги (`ConfigValidatorTests`, `ConfigLoaderTests`, `CsvTableParserTests`):** `equipSlot` (валид/пусто/мусор), правила `itemType`↔`equipSlot`, `weaponId` (нет/неизвестный/лишний), `item_modifiers.csv` (неизвестные `itemId`/`stat`, NaN/Infinity/пусто, дубликат пары,
  отсутствие файла), обратная совместимость старых заголовков; тест на штатные `StreamingAssets/Configs`.
- **`GameControlsActionMapsTests`:** наличие `GameControl.ToggleInventory`.

### PlayMode / ручной (`Docs/Manual-Test-Checklist.md`)
- Открытие/закрытие по `I`; при открытой консоли — `I` не срабатывает; переключение выделения меняет содержимое окна.
- `give health_potion 25` → стек 10+10+5; `give iron_sword`, `give leather_armor`, `give ring_of_vigor`, `give ring_of_swiftness`; переполнение инвентаря.
- Все drag-and-drop сценарии (перемещение/объединение/обмен, в/из экипировки, обмен занятого слота, несовместимый предмет, дроп вне слотов).
- Статы: броня/кольца → видимое изменение скорости/здоровья (`Unit.MaxHealth` в консоли/инспекторе); снятие → возврат к базе.
- Бой: экипировать `short_bow` (стрельба снарядом), затем `iron_sword` (ближний бой); смена оружия в бою; снятие → поведение по умолчанию.
- Иконки над персонажем: появление/исчезновение, отсутствие иконки, смерть юнита.
- Регрессия: выбор рамкой, ПКМ-команды, камера, консоль (клики над окном инвентаря не проходят в мир).

### Ревью
Независимый `reviewer` после реализации.

## Оценка и декомпозиция (блоки внедрения)

Оценка в идеальных часах, **[ГИПОТЕЗА]** (±30%). Один Unity Editor — один пишущий агент, блоки идут последовательно.

| # | Блок | Содержание | Зависит от | Оценка |
|---|---|---|---|---|
| 1 | Конфиги | `ItemDefinition` (+поля, `TryGetEquipSlot`), `ItemModifierDefinition`, `StatType/StatModifier`, валидация, `LoadItemModifiers`, `ItemModifierTable`, тестовые данные (CSV/JSON), тесты конфигов | — | 5–6 ч |
| 2 | Runtime-доступ к конфигам | `GameConfig` (Database + Assets), обработка ошибок загрузки | 1 | 1–2 ч |
| 3 | `Item`/`ItemStack` | классы + `ItemStackTests` | — (параллелится с 1) | 2 ч |
| 4 | `Inventory` | компонент, все операции, события + `InventoryTests` | 3 | 4–5 ч |
| 5 | `UnitEquipment` | слоты, правила, операции с инвентарём, события + тесты | 3, 4 | 4–5 ч |
| 6 | `EquipmentEffects` | `StatsBaseline`, пересчёт, `Unit.RefreshStats`, `UnitMovement.RefreshFromStats`, интеграция в `UnitEquipment` + тесты | 1, 2, 5 | 3–4 ч |
| 7 | Оружие в бою | `WeaponProfileFactory`, `EquipmentWeaponProvider`, интеграция с `UnitCombat`, перезапуск атаки при смене + тесты | 1, 2, 5 | 4–5 ч |
| 8 | Ввод | action `ToggleInventory`, регенерация `GameControls.cs`, тест карт | — | 1–2 ч |
| 9 | UI инвентаря | Canvas/EventSystem, сетка, слоты экипировки, drag-and-drop, привязка к выделению | 4, 5, 8 | 8–12 ч |
| 10 | Иконки у персонажа | `UnitEquipmentIconView`, billboard, скрытие при отсутствии иконки/смерти | 5, 2 | 3–4 ч |
| 11 | Интеграция и закрытие | компоненты на юнитах/префабах в `SampleScene`, команда `give`, ручные/PlayMode-проверки, документация (TDD, Roadmap, checklist, AGENTS), ревью и правки | 1–10 | 5–7 ч |
| | **Итого** | | | **≈ 40–54 ч** |

Рекомендуемая последовательность: 1 → 2 → 3 → 4 → 5 → 6 → 7 (ядро и бой без UI проверяются в EditMode) → 8 → 9 → 10 → 11.
Коммиты — только по явному разрешению пользователя; предлагаемые теги: `[SPEC][CONFIGS]`, `[ITEMS][TESTS]`, `[EQUIPMENT][COMBAT][UNITS]`, `[INPUT][UI]`, `[DOCS]`.

## Открытые вопросы

Блокирующих нет. Ниже — допущения, внесённые при финализации и требующие беглого подтверждения владельцем, но не мешающие стартовать:

1. **`weaponId` в `items.csv`** (связь предмета с `WeaponDefinition`) — решения 3 и 6 без неё не реализуются; альтернатива «`item.id == weapon.id`» отвергнута как неявная.
2. **Перезапуск состояния атаки при смене оружия в бою** (сброс таймера атаки) — допустимо в MVP или нужно сохранять остаток кулдауна?
3. **Валидационные «ужесточения»:** `itemType`↔`equipSlot`, нестекуемость экипировки, модификаторы только у экипируемых предметов, запрет дубликатов `(itemId, stat)`.
4. **Чей инвентарь показывает UI** — первый выделенный игровой юнит с `Inventory`; общий инвентарь отряда в 1.1 не делаем.
5. **Запрет экипировки у мёртвых юнитов**; смена экипировки в бою без ограничений.
6. Числа в тестовых данных (`+20/+10/+0.5`, урон `iron_sword`) — гипотезы, не баланс.
7. `EventSystem`/`InputSystemUIInputModule` в `SampleScene` проверены — присутствуют; `UiUtils.IsPointerOverUI()` работает через `IsPointerOverGameObject()` (InputSystemUIInputModule поддерживает вызов без pointerId).
