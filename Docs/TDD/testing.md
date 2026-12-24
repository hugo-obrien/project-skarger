# Тестирование

## Структура

- `Assets/_Project/ProjectSkarger.Runtime.asmdef` — runtime-сборка проекта (покрывает `Assets/_Project/Scripts` и `Assets/_Project/Input/GameControls.cs`).
- `Assets/_Project/Tests/EditMode/ProjectSkarger.Tests.EditMode.asmdef` — сборка EditMode-тестов (NUnit, платформа Editor, `UNITY_INCLUDE_TESTS`).
- `Assets/_Project/Tests/PlayMode/ProjectSkarger.Tests.PlayMode.asmdef` — сборка PlayMode-тестов (NUnit/UnityTest, `UNITY_INCLUDE_TESTS`).
- `Assets/_Project/Tests/EditMode/*.cs`, `Assets/_Project/Tests/PlayMode/*.cs` — тесты.

## Как запускать

- **В Unity:** Window → General → Test Runner → вкладка EditMode или PlayMode → Run All.
- **Через MCP for Unity:** `run_tests` (`mode: "EditMode"` или `mode: "PlayMode"`, для PlayMode `init_timeout: 120000`) → дождаться результата через `get_test_job`.
- После изменения кода/asmdef: `refresh_unity` (compile request) → `read_console` (без ошибок) → `run_tests`.

## Что уже покрыто (EditMode)

- `CommandAdmissionPolicyTests` — правила допуска команд игрока/AI в очередь (`Replace` / `Append` / `Reject`).
- `FactionRelationsTests` — враждебность фракций (User/Allied/Enemy/Neutral), симметричность, нейтралитет.
- `FormationResolverTests` — построение точек формации: одиночный юнит, группа с минимальными интервалами, пустая группа.
- `GameControlsActionMapsTests` — наличие карт `GameControl` / `CameraControl` / `DevTools` / `Console`, биндинги `ToggleConsole` (backquote) и `CloseConsole` (Escape), разделение `Pause`/`SpeedUp`.
- `DefinitionRegistryTests` — регистрация, поиск по ID, дубликаты, ошибки некорректных ID.
- `CsvTableParserTests` — CSV с кавычками/запятыми/экранированием, CRLF/пустые строки, ошибки с номером строки и полем, дубликаты/неизвестные колонки, NaN.
- `ConfigLoaderTests` — загрузка валидных JSON/CSV, агрегирование ошибок (файл/строка/поле), дубликаты ID, невалидные значения и примеры из `StreamingAssets`.
- `ConfigAssetResolverTests` — явные ключи, fallback по типу/категории, иконки, каталог по умолчанию.
- `ConfigValidatorTests` — правила валидности ID, `equipSlot`/`stat`, валидация предметов и модификаторов.
- `DisplayNameLocalizerTests` — локализация `displayName` по ключу/локали и fallback на ключ as is.
- `GameConfigTests` — ленивая загрузка runtime-конфигов и каталога ассетов, `Reset`.
- `ItemStackTests` — `Item`/`ItemStack`: границы count, стекование, `Add`/`Remove`, `IsFull`/`IsEmpty`.
- `InventoryTests` — слоты (включая дефолтные 20 и ленивую инициализацию), атомарный `TryAdd`/`CanAdd`, порядок стекования, `TryAddItem`, удаление, `TryMoveStack` (частичный/полный merge, swap), `TryReplaceItemAt`, `Initialize`, `CountOf`, `TotalWeight`, события.
- `UnitEquipmentTests` — правила слотов (`Weapon/Armor/Ring1/Ring2`), экипировка/снятие, кольца в оба слота, операции с инвентарём (перенос/обмен/нехватка места), события.
- `EquipmentEffectsTests` — сумма модификаторов, пересчёт от базового снимка без накопления, нижние границы статов, сохранение доли здоровья в `UnitHealth.Initialize`, два кольца, null-кейсы.
- `UnitEquipmentStatsTests` — интеграция `UnitEquipment` со статами/здоровьем: пересчёт без накопления, обновление `MaxHealth` с сохранением доли, два кольца, запрет экипировки мёртвому юниту.
- `WeaponProfileFactoryTests` — маппинг `WeaponDefinition` → `WeaponProfile`, резолв снаряда/VFX, fallback.
- `EquipmentWeaponProviderTests` — выбор профиля по `AttackType`, fallback/clear.
- `UnitEquipmentWeaponTests` — интеграция `UnitEquipment` с `UnitCombat`/`IWeaponProvider`: смена оружия, возврат к дефолту, неизвестный `weaponId`.
- `UnitEquipmentIconViewTests` — мировые иконки экипировки: показ по `iconKey`, скрытие без иконки, два кольца, снятие.

## Что уже покрыто (PlayMode)

- `GameControlsProviderTests` — старт в `Gameplay`, переключение `Console`/`Gameplay`, повторные циклы, идемпотентность `SetInputMode`.
- `DebugConsolePlayModeTests` — реальный prefab консоли и события `InputSystem`: `backquote` открывает/закрывает, `Escape` закрывает, повторные циклы, внешнее переключение в `Gameplay` закрывает панель, `OnDisable` возвращает `Gameplay`.
- `InventoryUITests` — prefab `InventoryUI` и клавиша `I`: открытие/закрытие, блокировка переключения в `Console`-режиме.

## Правила добавления тестов

- Чистую логику (без сцены и `MonoBehaviour`) проверяем в EditMode.
- Для сцен/жизненного цикла `MonoBehaviour` (например, переключение режимов `GameControlsProvider`, `DebugConsole`) — PlayMode-тесты.
- Не использовать `Object.Destroy` в EditMode-тестах (для `ScriptableObject` использовать `DestroyImmediate`).
- Названия тестов: поведение + ожидаемый результат (`Method_Scenario_Expected`).
