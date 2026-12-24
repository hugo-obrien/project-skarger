# Project Skarger — Agent Guide

## Project

- **Unity:** `6000.5.6f1` (Unity 6.5), URP 17.5, Input System 1.20, AI Navigation (`NavMeshSurface`), TextMeshPro.
- **Genre:** изометрическая партийная CRPG (RTWP), тёмное фэнтези по кельтской мифологии.
- **Ветка:** `develop`.
- Основной язык документации — русский, код и имена в коде — английский.

## Read first

- `Docs/GDD/GDD.md` — геймдизайн и задуманные системы.
- `Docs/Roadmap.md` — текущие задачи и статусы.
- `Docs/Manual-Test-Checklist.md` — ручная проверка перед завершением задач.
- `Docs/Unity-MCP-Setup.md` — подключение OpenCode к Unity через MCP.
- `Docs/AgentWorkflow.md` — роли агентов, команды, skills и правила процесса.

Не загружай эти документы целиком без необходимости: читай нужные разделы.

## Project layout

- `Assets/_Project/Scripts/Units/` — `Unit` (фасад) и компоненты: движение, здоровье, бой, команды, анимации, смерть/ragdoll, визуал выделения, речевые пузыри.
- `Assets/_Project/Scripts/Units/Commands/` — очередь команд, `IUnitCommand`, `CommandAdmissionPolicy`, `Move/Attack/SpeechBubbleCommand`.
- `Assets/_Project/Scripts/Units/State/` — state machine боя: `Idle`, `Move`, `Melee/Ranged/Spell Attack`.
- `Assets/_Project/Scripts/Units/AI/` — `UnitAI`.
- `Assets/_Project/Scripts/Combat/` — `WeaponProfile`, `IWeaponProvider`, `DefaultWeaponProvider` (заглушка до системы экипировки), `Projectile`.
- `Assets/_Project/Scripts/Controllers/` — ввод, выбор, камера, правый клик.
- `Assets/_Project/Scripts/Controllers/ContextActions/` — стратегии правого клика (`ScriptableObject`-действия: Attack, Interact, Move-fallback).
- `Assets/_Project/Scripts/Systems/` — `BootstrapManager`, `GameControlsProvider`, `GameTimeManager`, `AnimationEventProxy`.
- `Assets/_Project/Scripts/UI/` — маркеры, выделение, речевые пузыри, `DebugConsole`.
- `Assets/_Project/Scripts/Dev/` — dev-инструменты (`DevSpawner`).
- `Assets/_Project/Tests/EditMode/` — EditMode-тесты (NUnit, asmdef `ProjectSkarger.Tests.EditMode`); см. `Docs/TDD/testing.md`.
- `Assets/_Project/Tests/PlayMode/` — PlayMode-тесты (NUnit/UnityTest, asmdef `ProjectSkarger.Tests.PlayMode`); см. `Docs/TDD/testing.md`.
- `Assets/_Project/Scripts/Config/` — система конфигураций: `ConfigLoader`, `CsvTableParser`, `DefinitionRegistry<T>`, `ConfigAssetCatalog`/`ConfigAssetResolver`, DTO `WeaponDefinition`/`ItemDefinition`; см. `Docs/TDD/config-system.md`.
- `Assets/_Project/Scripts/Items/` — `Item`, `ItemStack`, `Inventory`.
- `Assets/_Project/Scripts/Equipment/` — `UnitEquipment`, `EquipmentSlotRules`, `EquipmentEffects`, `UnitEquipmentIconView`; см. `Docs/TDD/inventory-equipment.md`.
- `Assets/_Project/Scripts/Combat/` — профили боя, `WeaponProfileFactory`, `EquipmentWeaponProvider`.
- `Assets/_Project/Scripts/UI/Inventory/` — `InventoryUI`, `InventorySlotUI`; префаб `Assets/_Project/Resources/Prefabs/InventoryUI.prefab`.
- `Assets/StreamingAssets/Configs/` — data-конфиги (JSON по сущностям, CSV-таблицы).
- `Assets/_Project/Editor/` — Editor-утилиты (`Tools → Configs → Validate`).
- `Assets/_Project/Resources/Configs/ConfigAssetCatalog.asset` — каталог ключей ассетов и дефолтов.
- `Assets/_Project/ProjectSkarger.Runtime.asmdef` — runtime-сборка проекта (скрипты в `Scripts/`, `Input/GameControls.cs`).
- `Assets/_Project/Scenes/SampleScene.unity` — основная рабочая сцена (есть NavMeshSurface и dev-юниты).
- `Assets/_Project/Prefabs/` — префабы, в т.ч. `ContextActions/*.asset` и снаряды.

## Architecture conventions

- Придерживайся SOLID/SRP и текущего стиля: `Unit` — фасад, поведение разнесено по компонентам; внешние системы работают через API `Unit`.
- Namespace новых скриптов — `_Project.Scripts.<Module>` / `_Project.Scripts.<Module>.<Submodule>`.
- Команды юнитов реализуют `IUnitCommand` и проходят через `UnitCommandController` / `UnitCommandQueue`; новые типы команд добавляй в `Units/Commands/`.
- Поведение правого клика расширяй новыми `ContextAction` (`ScriptableObject`), не правь `RightClickHandler` без необходимости.
- Параметры оружия/атак — через `WeaponProfile` / `IWeaponProvider`, не хардкодь числа в состояниях.
- В конфигах `displayName` — это **ключ локализации** (lower-case id, не текст); локализованные строки в конфиги не пишем. Если локализации нет/ключ не найден — используется ключ `displayName` as is (`DisplayNameLocalizer`).
- Не ломай существующие точки расширения: события `Unit` (`Died`, `ReceivedDamage`, `SelectionChanged` и т.п.), `UnitRegistry`, `FactionRelations`.
- Не оставляй временный `Debug.Log` в runtime-коде (отладочный вывод — через `LogUtil` и только по делу).
- Не используй `FindObjectOfType` в новом коде без необходимости; кэшируй ссылки.

## Unity / MCP workflow

MCP for Unity настроен через `stdio`, инструменты доступны как `tools.unity.*`.

1. **Перед изменением состояния Editor** прочитай нужные данные: `manage_scene` (hierarchy/active), `find_gameobjects`, ресурсы/компоненты цели.
2. **После правки C#-скриптов** запусти компиляцию (`refresh_unity` с `scope: "scripts"`, `compile: "request"`) и дождись завершения, затем обязательно вызови `read_console` (ошибки/предупреждения). Не продолжай, пока есть ошибки компиляции.
3. **Массовые операции** (создание/изменение нескольких объектов, компонентов, ассетов) выполняй через `batch_execute`, а не десятками одиночных вызовов.
4. **Сцены, префабы и ассеты** меняй только через Unity-инструменты MCP (`manage_scene`, `manage_gameobject`, `manage_components`, `manage_asset`, `manage_prefabs`, `manage_scriptable_object`, `execute_code`). Не редактируй `.unity`, `.prefab`, `.asset`, `.meta` вручную.
5. После изменений сцен/префабов/ассетов **осознанно сохраняй** сцену/ассеты и проверяй `git status` / diff. Убедись, что не осталось временных объектов, лишних материалов и т.п.
6. **Один Unity Editor — один пишущий агент.** Не запускай параллельные сессии/субагентов, которые одновременно меняют Editor, сцены или ассеты.
7. Для проверки API Unity 6/URP/Input System/пакетов используй `unity_reflect` / `unity_docs`, если инструмент доступен, а не догадки из памяти.
8. Для больших выборок используй пагинацию (`page_size`/`cursor`) и не запрашивай свойства компонентов без необходимости.

## Verification

- После изменений — компиляция без ошибок и `read_console` без новых ошибок/предупреждений.
- Автотесты: если есть подходящие — запускай `run_tests` (EditMode / PlayMode) и дожидайся результата через `get_test_job`; при отсутствии тестов на новую логику по возможности добавляй EditMode-тест.
- Для геймплейных/визуальных изменений — Play Mode или ручная проверка по затронутым пунктам `Docs/Manual-Test-Checklist.md`.
- В отчёте о работе приводи фактические доказательства: вывод ошибок консоли, результаты тестов, параметры объектов/сцены. Фраза «всё работает» без проверки не считается результатом.

## Definition of Done

- Код компилируется, в Unity Console нет новых ошибок/предупреждений.
- Задача ограничена согласованным объёмом; нет лишних изменений и временного мусора.
- Затронутые ассеты/сцены сохранены, `.meta`-файлы на месте.
- Автотесты/ручные проверки выполнены и подтверждены.
- Документация обновлена в том же изменении, если менялось поведение, управление или процесс.

## Git and safety

- **Коммиты и `git push` — только с явного разрешения пользователя.**
- **Формат сообщений коммитов:** префиксы в квадратных скобках с именами затронутых глобальных систем, модулей или частей проекта, затем краткое описание:
  - `[SPEC][CONFIGS][LOCALIZATION] add config system, asset catalog and localization keys`
  - `[TESTS] add PlayMode tests for input modes and console`
  - теги — верхним регистром, без пробела между ними; перечисляй все значимые затронутые области (например: `[INPUT]`, `[CONFIG]`/`[CONFIGS]`, `[LOCALIZATION]`, `[UNITS]`, `[COMBAT]`, `[AI]`, `[UI]`, `[TESTS]`, `[DOCS]`, `[SPEC]`).
- Не откатывай и не перезаписывай чужие незакоммиченные изменения; если они мешают — сообщи о них.
- Не редактируй сгенерированные/локальные папки: `Library/`, `Temp/`, `Logs/`, `obj/`, `.vs/`, `.idea/`, `.doaid/`.
- Не удаляй ассеты/сцены и не делай деструктивных операций в Unity без подтверждения.
- Не коммить локальные конфиги с путями/секретами; глобальный конфиг OpenCode не хранится в репозитории.
- При изменении пакетов (`Packages/manifest.json`, `packages-lock.json`) проверяй, что изменение действительно нужно задаче.

## Known current state / gotchas

- Демо-объекты MCP-проверки (`Test_RedCube`, `Test_BlueCylinder`, `Test_GreenCone`) сгруппированы в `DemoObjects` в `SampleScene`, слой `Obstacle`; учитываются в NavMesh. Не добавляй в сцену новый мусор без необходимости.
- `DefaultWeaponProvider` — fallback-провайдер оружия для юнитов без экипированного оружия; экипировка использует `EquipmentWeaponProvider`.
- Переключение ввода `Gameplay` / `Console` реализовано в `GameControlsProvider`; `DebugConsole` при открытии/закрытии переключает ActionMaps (Roadmap 0.3). `DebugConsole.IsOpen` остался информационным свойством.
- `Docs/TDD/` содержит `README.md`, `config-system.md`, `testing.md` и `input-polling-vs-events.md`; `Docs/NDD/` пока только README-заглушка.
- `displayName` в конфигах (`Assets/StreamingAssets/Configs/`) хранит ключ локализации, а не текст; fallback — ключ as is.
