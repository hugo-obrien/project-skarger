# Настройка Unity MCP сервера (MCP for Unity)

> Назначение: пошаговая инструкция по подключению AI-агента (OpenCode) к Unity Editor
> через MCP for Unity, чтобы агент мог управлять сценами, скриптами, консолью и запуском тестов.

## Что используется

- **Unity-пакет:** [MCP for Unity](https://github.com/CoplayDev/unity-mcp) (`com.coplaydev.unity-mcp`, MIT)
- **Python MCP-сервер:** `mcpforunityserver` (запускается через `uvx`)
- **Клиент:** OpenCode V2
- **Транспорт:** `stdio` (рекомендуется)

Требования:
- Unity **2021.3 LTS – 6.x** (проект использует `6000.5.6f1`);
- Python **3.10+** и утилита `uv`/`uvx` ([установка uv](https://docs.astral.sh/uv/getting-started/installation/));
- установленный OpenCode.

## 1. Установка пакета в Unity

Открой проект в Unity Editor и установи пакет через **Package Manager**:

**Window → Package Manager → + → Install package from git URL…**

```
https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main
```

Для фиксации конкретной версии можно использовать тег, например `#v10.3.0`, либо установить через OpenUPM:

```sh
openupm add com.coplaydev.unity-mcp
```

После импорта в меню появится **Window → MCP for Unity**. В этом окне отображается статус сервера,
выбор транспорта и настройки подключения.

Проверить, что пакет установлен, можно в `Packages/manifest.json` / `Packages/packages-lock.json`
(запись `com.coplaydev.unity-mcp`).

## 2. Установка uv (если ещё не установлен)

Windows (PowerShell):

```powershell
powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 | iex"
```

Проверка:

```powershell
uv --version
uvx --version
```

Обычно `uvx.exe` оказывается в `C:\Users\<user>\.local\bin\uvx.exe`.
Если Unity не находит `uvx`, путь можно указать в **Window → MCP for Unity → Advanced Settings**.

## 3. Настройка транспорта в Unity

В окне **Window → MCP for Unity** выбери **Stdio** (значение по умолчанию).
В этом режиме OpenCode сам запускает Python-сервер `mcp-for-unity --transport stdio`,
а Unity подключается к нему как bridge (локальный порт `6400`).

Альтернатива — **HTTP Local**: сервер поднимается на `http://127.0.0.1:8080/mcp`,
и в OpenCode его нужно указывать как `remote`-сервер (см. ниже).

> Когда Unity открыт с установленным пакетом, bridge слушает `127.0.0.1:6400`.
> Проверить: `Get-NetTCPConnection -State Listen | Where-Object LocalPort -eq 6400`.

## 4. Настройка OpenCode V2

### Важно про формат конфига

Кнопка **Configure All Detected Clients** в MCP for Unity пишет конфиг для OpenCode в старом
формате V1:

```json
"mcp": {
  "unityMCP": {
    "type": "remote",
    "url": "http://127.0.0.1:8080/mcp",
    "enabled": true
  }
}
```

OpenCode V2 такой формат не использует: серверы должны лежать в `mcp.servers.<name>`,
а вместо `enabled` используется `disabled`. Для OpenCode V2 конфиг нужно поправить вручную.

### Вариант A — Stdio (рекомендуется)

Глобальный конфиг OpenCode:
- Windows: `C:\Users\<user>\.config\opencode\opencode.json`
- Linux/macOS: `~/.config/opencode/opencode.json`

Либо проектный `opencode.json` в корне репозитория.

Добавь/замени секцию `mcp` (остальные поля конфига не трогай):

```jsonc
{
  "$schema": "https://opencode.ai/config.json",
  "mcp": {
    "servers": {
      "unity": {
        "type": "local",
        "command": [
          "uvx",
          "--from",
          "mcpforunityserver==10.3.0",
          "mcp-for-unity",
          "--transport",
          "stdio"
        ]
      }
    }
  }
}
```

Если `uvx` не виден OpenCode в `PATH`, укажи абсолютный путь:

```jsonc
"command": [
  "C:\\Users\\<user>\\.local\\bin\\uvx.exe",
  "--from",
  "mcpforunityserver==10.3.0",
  "mcp-for-unity",
  "--transport",
  "stdio"
]
```

Версию `mcpforunityserver` лучше синхронизировать с версией установленного Unity-пакета
(посмотреть в `package.json` пакета / окне MCP for Unity). Можно также не пинить версию:
`"mcpforunityserver"`.

### Вариант B — HTTP Local

Если в Unity выбран транспорт **HTTP Local** и сервер запущен на `http://127.0.0.1:8080/mcp`:

```jsonc
{
  "$schema": "https://opencode.ai/config.json",
  "mcp": {
    "servers": {
      "unity": {
        "type": "remote",
        "url": "http://127.0.0.1:8080/mcp"
      }
    }
  }
}
```

## 5. Проверка

1. Unity Editor открыт, проект загружен, в окне **Window → MCP for Unity** сервер в статусе
   Running/Connected.
2. OpenCode подхватывает конфиг на лету — перезапуск не обязателен, при необходимости
   выполни `/reload`.
3. В OpenCode открой `/mcps` — сервер `unity` должен быть в статусе `connected`.
4. Первый запуск `uvx` может занять время (скачивание Python-зависимостей).
5. Тестовая проверка: попроси агента прочитать активную сцену или ошибки Unity Console.
   В логах OpenCode (`~/.local/share/opencode/log/opencode.log`) не должно быть
   `mcp connect failed` для `unity`.

## Типовые проблемы

| Симптом | Причина / решение |
| --- | --- |
| `ECONNREFUSED 127.0.0.1:8080` | В конфиге остался старый HTTP-адрес или сервер не запущен. Переведи на `stdio` (вариант A) либо запусти HTTP Local в Unity. |
| Сервер `unity` не появился в `/mcps` | Конфиг в старом формате (`mcp.unityMCP`). Перенеси запись в `mcp.servers.unity` и убери `enabled`. |
| `uvx not found` / сервер не стартует | Укажи абсолютный путь к `uvx.exe` в `command` или задай путь в Advanced Settings окна MCP for Unity. |
| Первый запуск долгий | `uvx` скачивает пакет `mcpforunityserver` и зависимости — нужно подождать. |
| Инструменты не отвечают | Unity закрыт/окно MCP не запущено. Убедись, что Editor открыт и порт `6400` слушается. |

## Безопасность и правила работы

- MCP-сервер работает локально; не включай LAN-bind / удалённый доступ без необходимости.
- Инструменты MCP могут менять сцены, ассеты и настройки проекта — держи проект под Git
  и проверяй изменения через `git status` / `git diff`.
- Не коммить в репозиторий локальные пути и персональные конфиги OpenCode.
- После изменения сцен/скриптов через MCP проверяй Unity Console на ошибки компиляции.
