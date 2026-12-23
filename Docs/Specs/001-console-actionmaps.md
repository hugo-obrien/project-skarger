# 001. ActionMaps для консоли (Roadmap 0.3 / 0.3.1)

- **Статус:** done
- **Roadmap:** 0.3 Перевести управление вводом консоли на переключение ActionMaps; 0.3.1 убрать триггер игровых действий при вводе в консоль
- **Связанные документы:** `Docs/Roadmap.md`, `Docs/Manual-Test-Checklist.md`, `Docs/AgentWorkflow.md`

## Цель и контекст

Сейчас контроллеры вручную проверяют `DebugConsole.IsOpen`, а `GameTimeManager` и `DevSpawner` таких проверок не имеют.
Из-за этого ввод команд в консоль (`damage 1000`, `Tab`, `F1–F4`) может триггерить игровые действия (пауза, скорость, спавн).
Нужно перевести изоляцию ввода на переключение `InputActionMap` через единый `GameControlsProvider`.

Дополнительно исправляется баг жизненного цикла `DebugConsole`: в `OnDestroy` снимается listener с `onEndEdit` вместо `onSubmit`.

## Scope

- Режимы ввода `Gameplay` / `Console` в `GameControlsProvider` (переключение карт `GameControl`, `CameraControl`, `DevTools`, `Console`).
- В `Console`-режиме активна только карта `Console` (плюс UI-модуль EventSystem); `ToggleConsole` (backquote) и `CloseConsole` (Escape) работают из консоли.
- `DebugConsole` переключает режим при открытии/закрытии и корректно отписывается от `onSubmit`.
- Удаление ручных проверок `console.IsOpen` из `CrpgInputController`, `RightClickHandler`, `CameraController`.
- Защита `CameraController` от чтения выключенных действий (edge-scroll/зум/поворот не должны срабатывать при выключенных картах).
- Короткая заметка по Roadmap 0.4 (Polling vs Events) в `Docs/TDD/input-polling-vs-events.md`.

## Non-goals

- Полный переход контроллеров на Events (Roadmap 0.4) — только анализ.
- Автотесты Unity Test Framework и asmdef — отдельный шаг.
- Изменение геймплейных биндингов, не связанных с консолью.

## Acceptance criteria

- [x] Консоль открыта: `Console` map enabled; `GameControl`, `CameraControl`, `DevTools` disabled.
- [x] Консоль закрыта: `GameControl`, `CameraControl`, `DevTools` enabled; `Console` disabled.
- [x] В открытой консоли `damage 1000` (пробел) не меняет паузу, `Tab` не меняет скорость, `F1–F4` не спавнят юнитов.
- [x] `Escape` и `backquote` закрывают консоль; после закрытия игровой ввод и камера работают.
- [x] При открытой консоли камера не двигается/не вращается/не зумится и не дрейфует у края экрана.
- [x] Многократное открытие/закрытие консоли и повторный вход в Play Mode не ломают карты и не дают ошибок.
- [x] `DebugConsole.OnDestroy` снимает listener с `onSubmit`.
- [x] В игровых контроллерах нет проверок `console.IsOpen` для блокировки ввода.
- [x] Компиляция без ошибок; Unity Console без новых ошибок/предупреждений.
- [x] Обновлены `Docs/Roadmap.md` (статус 0.3/0.3.1) и при необходимости `Docs/Manual-Test-Checklist.md`.

## Верификация (фактические результаты)

- **Компиляция:** `refresh_unity` (scripts, compile) → `compiling=False`, `updating=False`.
- **Unity Console:** `read_console` (error/warning) → `0 log entries` после компиляции.
- **Play Mode (MCP `execute_code`):**
  - найдено `consoles=1`, `providers=1`;
  - старт: `mode=Gameplay`, `maps[Game=True, Cam=True, Dev=True, Console=False]`, `timeScale=1`;
  - открытие консоли ×3: `mode=Console`, `isOpen=True`, `panel=True`, `maps[Game=False, Cam=False, Dev=False, Console=True]`;
  - закрытие ×3: возврат в `mode=Gameplay`, `maps[Game=True, Cam=True, Dev=True, Console=False]`, `timeScale=1`;
  - симуляция ввода `Space` и `Tab` через `InputSystem.QueueStateEvent` при открытой консоли:
    `paused=False`, `timeScale=1`, `speedIndex=0` (утечки нет);
  - та же симуляция при закрытой консоли: `paused=True`, `timeScale=0`, `speedIndex=1`
    (обычный ввод/пауза/скорость работают), после теста состояние восстановлено (`timeScale=1`, `paused=False`).
- **Статическая проверка:** grep по `Assets/_Project/Scripts` — вхождений `IsOpen` в игровых контроллерах нет.
- **Ревью:** независимый `reviewer` проверил diff; найденные замечания (камера/edge-scroll, синхронизация режимов, документация) исправлены.

## Тест-план

- Компиляция: `refresh_unity` (scripts/compile) + `read_console` (error/warning).
- Play Mode (ручная проверка / checklist):
  - открыть консоль (`backquote`), ввести `damage 1000` — пауза не переключилась;
  - ввести `message`/нажать `Tab` — скорость не изменилась;
  - нажать `F1–F4` — юниты не заспавнились;
  - `Escape`/`backquote` — консоль закрывается;
  - закрыть консоль — выбор, ПКМ-команды, камера (WASD/zoom/rotate/edge) работают;
  - повторно открыть/закрыть несколько раз — поведение стабильно.
- Проверка состояния карт в Play Mode (Input Debugger или `execute_code`).
- Ревью `/review` независимым агентом.

## Затрагиваемые файлы

- `Assets/_Project/Input/GameControls.inputactions`
- `Assets/_Project/Input/GameControls.cs` (генерируется Unity)
- `Assets/_Project/Scripts/Systems/GameControlsProvider.cs`
- `Assets/_Project/Scripts/UI/Console/DebugConsole.cs`
- `Assets/_Project/Scripts/Controllers/CrpgInputController.cs`
- `Assets/_Project/Scripts/Controllers/RightClickHandler.cs`
- `Assets/_Project/Scripts/Controllers/CameraController.cs`
- `Docs/Roadmap.md`, `Docs/Manual-Test-Checklist.md`, `Docs/TDD/input-polling-vs-events.md`

## Риски

- `TMP_InputField`/UI ввод должен работать при выключенных игровых картах (проверяем, что EventSystem использует независимый UI Input Module).
- `CameraController` читает `PointerPosition` для edge-scroll; при выключенной карте `ReadValue()` может вернуть `(0,0)` — нужна защита по `enabled` карты/действия.
- `GameControlsProvider` и `DebugConsole` — оба `DontDestroyOnLoad`; переключение режимов должно быть безопасным при инициализации/уничтожении.
- Правка `.inputactions` должна корректно перегенерировать `GameControls.cs`.

## План реализации

1. Добавить `Console.ToggleConsole` (backquote) в `GameControls.inputactions`, дать Unity перегенерировать `GameControls.cs`.
2. Добавить режимы ввода в `GameControlsProvider`.
3. Обновить `DebugConsole`: переключение режимов, `OnDestroy` fix.
4. Убрать ручные проверки `console.IsOpen` из контроллеров, добавить защиту камеры по состоянию карт.
5. Компиляция + `read_console` + проверка Play Mode.
6. Обновить документацию и провести ревью.
