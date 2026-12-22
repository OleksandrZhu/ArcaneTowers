# Arcane Towers

Arcane Towers — навчальна одиночна тактична гра на Unity: гравець розігрує карти військ і лікування на двосмуговій арені, а комп’ютер грає за тими самими правилами енергії, руки й черги карт.

## Стан проєкту

У проєкті є сцена арени, матчевий таймер і завершення матчу, енергія, шестикарткова колода з рукою та чергою, п’ять типів військ, заклинання лікування, атаки військ і споруд, суперник під керуванням AI та HUD з результатом і перезапуском. Рух юнітів і вибір цілі розбиті на окремі компоненти.

Це навчальний проєкт, а не мережевий режим. У цій документаційній зміні Unity Editor, Play Mode та збірка не запускалися. Останній запис про стан редактора в [журналі робіт](docs/AI_LOG.md) зазначає, що Unity CLI не міг під’єднатися до редактора; тому README не стверджує, що поточна збірка або повний матч перевірені.

## Вимоги

- Unity **6000.6.12f1**.
- Залежності проєкту встановлюються через Unity Package Manager з `Packages/manifest.json`.
- Основні пакети: Universal Render Pipeline, Input System та UGUI. У проєкті також налаштовані Unity AI Assistant та інші пакети редактора; див. manifest для повного списку.

## Запуск у Unity Editor

1. Відкрийте цей каталог у Unity Hub за допомогою Unity **6000.6.12f1** і дочекайтеся імпорту ресурсів та пакетів.
2. Відкрийте `Assets/ArcaneTowers/Scenes/Arena.unity`. Це стартова сцена, увімкнена в `ProjectSettings/EditorBuildSettings.asset`; `SampleScene` вимкнена.
3. Натисніть **Play**.
4. Виберіть карту внизу екрана, потім клацніть у допустимій зоні своєї половини поля. Для заклинання виберіть точку в його зоні. ПКМ або Escape скасовує вибір карти.
5. Щоб перезапустити матч, скористайтеся кнопкою результату після його завершення. Вихід із Play Mode — повторне натискання **Play**.

Перед збиранням перевірте, що `Arena.unity` залишається першою увімкненою сценою у Build Profiles / Build Settings.

## Правила матчу, задані в проєкті

- Тривалість — 4 хвилини. Енергія починається з 5, має межі 0–10 і відновлюється зі швидкістю 0,5 за секунду; в останню хвилину швидкість становить 1 за секунду.
- У кожної сторони є Fortress і дві вежі. За кодом початкові значення здоров’я споруд налаштовуються на компонентах `Health` сцени.
- Знищення Fortress завершує матч. Якщо час сплив, порівнюються знищені споруди, потім сумарне HP споруд; за рівності результат — нічия.
- Колода має 6 карт: 4 у руці та 2 в черзі. Після розіграшу карта переходить у кінець черги. Початковий порядок може перемішуватися параметром `shuffleOnStart` у `CardSystem`.
- Є карти п’яти військ — Bat, Dragon, Golem, Knight і Wizard — та карта Heal. Дані карт, військ і веж зберігаються в ScriptableObject у `Assets/ArcaneTowers/Data/`.
- `UnitData` задає допустимі категорії цілей прапорами `GroundUnits`, `AirUnits` та `Buildings`. Пошук цілі виконує спільний `TargetFinder`.

## Архітектура

Усі ігрові класи належать до namespace `ArcaneTowers` і розміщені в `Assets/ArcaneTowers/Scripts/`.

| Модуль | Основні класи | Відповідальність |
| --- | --- | --- |
| Core | `GameManager`, `Combat`, `TargetFinder`, `MatchEffect`, `MatchParticles`, `ObjectPool`, `VisualProjectile`, effect listeners, `TeamTint` | Стан і результат матчу, спільний виклик атаки та пошуку цілі, ефекти, снаряди й підсвічування сторін. |
| Economy | `EnergySystem` | Запас, відновлення та витрати енергії кожної сторони. |
| Cards | `CardData`, `CardSystem`, `CardPlayService`, `CardPlacement`, `PlacementZone`, `ArenaBounds`, `SpellData`, `HealingSpellData`, `HealingSpell` | Дані карт, рука і черга, перевірка та застосування розіграшу, зони розміщення і лікування. Гравець і AI передають хід у спільний `CardPlayService`. |
| Units | `Unit`, `UnitData`, `UnitFactory`, `SpawnPlacer`, `UnitCombat`, `UnitMovement`, `UnitDetour`, `UnitSeparation`, `UnitVisual`, `LaneRoute`, `RiverCrossing` | Дані та створення юнітів; бій і цілі; рух waypoint-маршрутом, перехід мостом, обхід споруд і розходження наземних юнітів; візуальна анімація. |
| Structures | `Health`, `Tower`, `TowerData` | Здоров’я, загибель і лікування; атаки веж; дані атак веж і снарядів. |
| AI | `AIController` | Оцінка доступних карт і доріг за загрозою, можливістю тиску та лікуванням; розіграш через спільні системи гри. |
| UI | `MatchHud`, `HealthIndicators`, `MatchResultView`, `MatchAudio` | HUD, індикатори HP, результат матчу та звук. HUD і його Canvas створюються під час запуску. |

### Структура ресурсів

- `Assets/ArcaneTowers/Scenes/` — `Arena.unity`.
- `Assets/ArcaneTowers/Scripts/` — код за модулями з таблиці вище.
- `Assets/ArcaneTowers/Data/` — ScriptableObject для карт, військ, заклинання та веж.
- `Assets/ArcaneTowers/Prefabs/` — префаби військ і снарядів.
- `Assets/ArcaneTowers/Art/` — моделі, матеріали, текстури, іконки та анімаційні контролери.
- `Assets/ArcaneTowers/Audio/` та `Assets/ArcaneTowers/Resources/Audio/` — аудіоресурси.
- `Assets/Settings/` — Universal Render Pipeline та renderer assets.
- `Packages/manifest.json` — прямі залежності Unity Package Manager.
- `ProjectSettings/` — версія редактора, налаштування проєкту й список сцен для збірки.
- `docs/` — вихідні вимоги, ліцензійні тексти та журнал робіт.

## Кредити та ліцензії

Локальні ліцензійні тексти зберігаються в [`docs/Licences/`](docs/Licences/), а короткий список джерел — у [`CREDITS.md`](CREDITS.md).

- **Kenney**: Tower Defense Kit, Impact Sounds, Interface Sounds і Music Jingles. Ліцензійні файли проєкту вказують **CC0**: `License2.txt`–`License5.txt`.
- **Quaternius**: Animated Monsters і LowPoly Models. Ліцензійні файли проєкту вказують **CC0 1.0 Universal**: `License.txt` і `License6.txt`.
- **Згенероване аудіо** у `Assets/ArcaneTowers/Audio/Generated/` створене для проєкту. Окремий сторонній набір або ліцензійний файл для нього в репозиторії не зазначений.
- Окремих імпортованих файлів шрифтів у проєкті не знайдено. HUD використовує вбудований Unity ресурс `LegacyRuntime.ttf`.
- Код і архітектуру доопрацьовано за допомогою AI-асистента; подробиці заносяться до [`docs/AI_LOG.md`](docs/AI_LOG.md).

## Редагування даних

Щоб змінити характеристики карти або війська, відкрийте відповідний `.asset` у `Assets/ArcaneTowers/Data/` та змініть поля в Inspector. Зміни ScriptableObject застосовуються до нових матчевих екземплярів; поточне HP зберігається окремо компонентом `Health`.

## Документи проєкту

- [Вимоги завдання](docs/Вимоги.docx)
- [Журнал робіт](docs/AI_LOG.md)
- [Кредити й ліцензії](CREDITS.md)
- [Локальні тексти ліцензій](docs/Licences/)
