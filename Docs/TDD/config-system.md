# Система конфигураций

Документация по `_Project.Scripts.Config` (Roadmap 1.0). Спека: `Docs/Specs/002-config-system.md`.

## Где лежат конфиги

```
Assets/StreamingAssets/Configs/
  Weapons/
    dagger.json
    bow.json
    iron_sword.json
  Tables/
    items.csv
    item_modifiers.csv
```

- JSON — одна сущность = один файл, `id` обязан совпадать с именем файла (без расширения).
- CSV — одна таблица = один файл; первая строка — заголовки, обязательна колонка `id`.
- ID: lower-case `[a-z0-9][a-z0-9_.-]*`.
- Загрузчик читает `Application.streamingAssetsPath/Configs` в Editor, EditMode-тестах и runtime-сборке (PC/Steam Deck).

## Текущие типы сущностей

### `WeaponDefinition` (JSON, `Weapons/*.json`)

Поля:
- `id`, `displayName` (ключ локализации, не текст), `attackType` (`Melee` / `Ranged` / `Spell`);
- `minRange`, `maxRange`, `damage`, `attackCooldown`, `usesProjectile`, `projectileSpeed`, `projectileHitRadius`;
- ключи ассетов: `visualKey`, `projectileKey`, `hitVfxKey` (необязательные).

### `ItemDefinition` (CSV, `Tables/items.csv`)

Колонки: `id`, `displayName` (ключ локализации, не текст), `weight`, `stackable`, `maxStack`, `itemType`, `iconKey`, `equipSlot`, `weaponId` (последние три необязательные).

- `itemType`: `Consumable`, `Weapon`, `Armor`, `Ring`, `Quest`, `CraftingMaterial`.
- `equipSlot`: `None` (или пусто), `Weapon`, `Armor`, `Ring`; для экипируемых `itemType` должен совпадать со слотом, `stackable=false`, `maxStack=1`.
- `weaponId`: обязателен для `equipSlot=Weapon` (ссылка на `WeaponDefinition.id`), для остальных пустой.

### `ItemModifierDefinition` (CSV, `Tables/item_modifiers.csv`)

Плоская таблица аддитивных модификаторов экипировки: `itemId,stat,value`.
- `itemId` — существующий экипируемый предмет (`equipSlot != None`);
- `stat` — `MaxHealth`, `WalkSpeed`, `RunSpeed`, `Acceleration`, `TurnSpeed`;
- `value` — конечное число (знак любой);
- пара `(itemId, stat)` уникальна; файл необязателен. Доступ в runtime: `ConfigDatabase.ItemModifiers.Get(itemId)`.

## Локализация `displayName`

- В `displayName` хранится **только ключ локализации** (например, `weapon.dagger.name`, `item.health_potion.name`), формат — тот же, что у ID: lower-case `[a-z0-9][a-z0-9_.-]*`.
- Локализованный текст в конфигах запрещён; валидатор отклоняет `displayName` с кириллицей/пробелами/верхним регистром.
- Заготовка под будущую систему локализации:
  - `ILocalizationProvider.TryGet(key, locale, out value)`;
  - `DisplayNameLocalizer.Resolve(definitionOrKey, locale)`.
- Правило fallback: если система локализации не подключена (`provider == null`), вернула `false`, пустую/пробельную строку или нет значения для ключа/локали — возвращается **сам ключ `displayName` as is**. Локализованные значения в конфиги не пишем.

## Как загрузить

```csharp
ConfigDatabase db = ConfigLoader.LoadFromStreamingAssets();
// или ConfigLoader.LoadFromDirectory(pathToConfigs)
WeaponDefinition dagger = db.Weapons.Get("dagger");
if (db.Items.TryGet("health_potion", out ItemDefinition potion)) { ... }
```

`ConfigLoader` собирает все ошибки (файл/строка/поле) и бросает `ConfigLoadException`, если ошибки есть.
В Editor проверка без запуска игры: **Tools → Configs → Validate** (в Console выводится `[Configs] Validation passed: ...`).

В runtime доступ к общей базе и каталогу ассетов — через `GameConfig.Database` и `GameConfig.Assets` (ленивая загрузка;
при `ConfigLoadException` пишется ошибка в лог и возвращается пустая база; `GameConfig.Reset()` сбрасывает кэш).

## Ассеты, ключи и дефолты

- `ConfigAssetCatalog` (`Assets/_Project/Resources/Configs/ConfigAssetCatalog.asset`) — таблица `key → Object`.
  Загружается через `Resources.Load<ConfigAssetCatalog>(ConfigPaths.AssetCatalogResourcePath)`.
- `ConfigAssetResolver`:
  - `TryResolveVisual(weapon, out prefab)`;
  - `TryResolveProjectile(weapon, out prefab)`;
  - `TryResolveHitVfx(weapon, out prefab)`;
  - `TryResolveItemIcon(item, out sprite)`.
- Fallback: если ключ определения пустой — дефолт по типу (`weapon.<attackType>.<category>.default`) → `weapon.default.<category>`;
  для иконок — `iconKey` → `item.default.icon`. Если **явный** ключ задан, но отсутствует в каталоге, возвращается `false`
  (ошибка конфигурации, дефолт не подставляется — чтобы опечатка не скрывалась).
- Префаб — единица визуальной сборки (модель, материалы, сокеты, VFX); JSON хранит только ключи.
- Дефолтные записи в каталоге сейчас: `weapon.ranged.projectile.default` → `RangedProjectile.prefab`,
  `weapon.spell.projectile.default` → `SpellProjectile.prefab`, `weapon.ranged.hitVfx.default` / `weapon.spell.hitVfx.default` → `RangedHitPrefab.prefab`.

## Как добавить контент

1. **Новое оружие:** создать `Configs/Weapons/<id>.json` (имя файла = `id`), при необходимости добавить префаб/ключи в `ConfigAssetCatalog`, нажать **Tools → Configs → Validate**.
2. **Новый предмет:** добавить строку в `Configs/Tables/items.csv` с уникальным `id`, проверить через меню.
3. **Новый тип сущности:** создать DTO (публичные поля, например `SkillDefinition`), добавить реестр в `ConfigDatabase` и загрузку в `ConfigLoader`, добавить тесты и описать здесь.
4. **Новый дефолтный ассет:** добавить запись в `ConfigAssetCatalog` (ключ → ассет); при необходимости использовать ключ в JSON.

## Тесты

См. `Docs/TDD/testing.md`: `DefinitionRegistryTests`, `CsvTableParserTests`, `ConfigLoaderTests`, `ConfigAssetResolverTests`,
`ConfigValidatorTests`, `DisplayNameLocalizerTests`, `GameConfigTests`.
Команда проверки в Unity Test Runner — EditMode, либо MCP `run_tests` (`mode: "EditMode"`).
