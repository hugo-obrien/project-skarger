# Тестирование

## Структура

- `Assets/_Project/ProjectSkarger.Runtime.asmdef` — runtime-сборка проекта (покрывает `Assets/_Project/Scripts` и `Assets/_Project/Input/GameControls.cs`).
- `Assets/_Project/Tests/EditMode/ProjectSkarger.Tests.EditMode.asmdef` — сборка EditMode-тестов (NUnit, платформа Editor, `UNITY_INCLUDE_TESTS`).
- `Assets/_Project/Tests/EditMode/*.cs` — тесты.

## Как запускать

- **В Unity:** Window → General → Test Runner → EditMode → Run All.
- **Через MCP for Unity:** `run_tests` (`mode: "EditMode"`) → дождаться результата через `get_test_job`.
- После изменения кода/asmdef: `refresh_unity` (compile request) → `read_console` (без ошибок) → `run_tests`.

## Что уже покрыто (EditMode)

- `CommandAdmissionPolicyTests` — правила допуска команд игрока/AI в очередь (`Replace` / `Append` / `Reject`).
- `FactionRelationsTests` — враждебность фракций (User/Allied/Enemy/Neutral), симметричность, нейтралитет.
- `FormationResolverTests` — построение точек формации: одиночный юнит, группа с минимальными интервалами, пустая группа.
- `GameControlsActionMapsTests` — наличие карт `GameControl` / `CameraControl` / `DevTools` / `Console`, биндинги `ToggleConsole` (backquote) и `CloseConsole` (Escape), разделение `Pause`/`SpeedUp`.

## Правила добавления тестов

- Чистую логику (без сцены и `MonoBehaviour`) проверяем в EditMode.
- Для сцен/жизненного цикла `MonoBehaviour` (например, переключение режимов `GameControlsProvider`, `DebugConsole`) — отдельная сборка PlayMode-тестов.
- Не использовать `Object.Destroy` в EditMode-тестах (для `ScriptableObject` использовать `DestroyImmediate`).
- Названия тестов: поведение + ожидаемый результат (`Method_Scenario_Expected`).
