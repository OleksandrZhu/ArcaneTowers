
## Unit movement and spawn placement decomposition
- Split route movement, structure detours, and unit separation into `UnitMovement`, `UnitDetour`, and `UnitSeparation`. Separation uses a static `UnitMovement` registry, list indexing, and idempotent disable/destroy cleanup; it does not call `GetComponent` per pair.
- Moved ring-based spawn placement to `SpawnPlacer`; `UnitFactory.Spawn` is 26 lines. Added `UnitData.flyingSpawnOffset` with a 1.5 default.
- Retained the kinematic Rigidbody on unit prefabs: all unit colliders move at runtime through Transform, and the project has no `OnTrigger*` or `OnCollision*` callbacks. Unity 6000.6 manual `collider-types-introduction.html` recommends kinematic bodies for runtime-moving colliders.
- Changed classes: `UnitMovement`, `UnitDetour`, `UnitSeparation`, `SpawnPlacer`, `UnitFactory`, and `UnitData`.
- Existing Knight, Wizard, Golem, Dragon, and Bat prefab values remain serialized on `UnitMovement` and are passed once to the new components during `Awake`: tolerance 0.03, clearance 0.35, tower padding 0.15, separation radius 0.6, and strength 2. `flyingSpawnOffset` defaults to 1.5 in `UnitData`.
- The temporary Editor migration helper was removed after Unity batch startup exited with code 1 before importing assets. Unity Play Mode and FPS checks remain unavailable in this session.

## Етап А — дані юнітів
- UnitData отримав isFlying, TargetMask і параметри атаки.
- UnitFactory винесено в окремий файл; UnitMovement використовує маску цілей і параметри атаки.
- Додано MigrateUnitData для створення п’яти UnitData, оновлення карт і видалення старих асетів після SaveAssets.
- Старі підкласи та InteractionMode залишено до етапу Б. Light без змін.

## Діагностика міграції UnitData
- MigrateUnitData завантажує префаби з Assets/ArcaneTowers/Prefabs/Units за назвами юнітів.
- Перевірки карт, префабів, нових і старих асетів повідомляють конкретну причину та шлях.

## Виправлення перевірки міграції
- Існування асетів перевіряється за файлами на диску.
- Нові UnitData створюються і завантажуються перед перепризначенням карт.
- Старі Typed-асети видаляються після SaveAssets.

## Етап Б — очищення старих класів
- Видалено шість підкласів UnitData та їхні .meta.
- З UnitData прибрано InteractionMode і властивості сумісності IsAirborne та Mode.
- Видалено одноразовий MigrateUnitData і його .meta після успішної міграції.
- Перевірено посилання на старі класи й асети у файлах проєкту.

### Перевірка етапу Б
- Статичний пошук не виявив посилань на видалені класи та GUID старих асетів.
- Посилання на скрипти сцени Arena і префабів знайдено в проєкті або кеші пакетів.
- У незміненому DefaultVolumeProfile.asset залишилися чотири GUID скриптів, які не вдалося зіставити з .meta. Їхній стан потребує перевірки в Unity.

## Вибір поточної лінії та маршруту
- UnitMovement визначає лінію за X під час спавну й оновлює її після перетину центру, зокрема під час переслідування.
- Для споруд обирається жива бічна башта поточної лінії або центральна фортеця.
- Юніт проходить точки поточної дороги до її кінця, потім наближається до споруди.
- UnitFactory, CardPlacement і ComputerPlayer передають обидва маршрути.

## Рефакторинг Health і сторін

- Health отримав TakeDamage, Heal, SetSide та статичну подію AnyDied. SetHp став приватним.
- UnitSide перейменовано на Unit зі збереженням GUID. Сторона зберігається в Health, Unit надає Data та IsFlying.
- HealingSpell перевіряє дружність через Health.Side. Евристику за Z видалено.
- Ефект і звук знищення перенесено до DestructionEffectListener з автоматичною підпискою.
- Споруди вимикають лише власні Renderer і Collider. Пошуки Health переведено на Health.Active.
- Оновлено UnitFactory, UnitMovement, TowerRangeEffect, ComputerPlayer і MatchHud.

### Перевірка
- Компіляція C# з доступними бібліотеками Unity завершилася без помилок.
- Пакетний запуск Unity завершився з кодом 1 під час запуску. Play Mode і Console потребують перевірки в редакторі.
- Слухач підключається автоматично під час запуску. Додавати компонент у сцену не потрібно.


## Єдиний пошук цілі та атаки

- Додано TargetFinder для вибору живих ворожих цілей за маскою та відстанню до точки взаємодії.
- UnitCombat керує вибором цілі, дальністю й інтервалом атаки. UnitMovement зберігає рух і маршрути, UnitFactory ініціалізує UnitCombat з UnitData.
- TowerRangeEffect перейменовано на Tower зі збереженням GUID. Башти й фортеці атакують наземні та повітряні цілі.
- Combat.OnAttack передає атакувальника й ціль до AttackEffectListener для візуальних ефектів і звуку.
- Скомпільовано C# з бібліотеками Unity 6000.6.12f1 без помилок. Пакетний запуск Unity заблоковано іншим відкритим екземпляром проєкту. Play Mode потребує перевірки в редакторі.

## Рух по дорогах і зупинка на дальності атаки

- Додано LaneRoute з waypoint-ами, баштами та фортецями обох сторін.
- UnitMovement рухається без SphereCastAll, після погоні вибирає найближчу точку з індексом від поточного.
- UnitCombat зупиняє рух у межах attackRange та веде юнітів до башти своєї дороги, потім до фортеці.
- Health.InteractionPoint використовує ClosestPoint також для колайдерів юнітів.
- UnitFactory, CardPlacement і ComputerPlayer передають вибрану LaneRoute.
- C# скомпільовано з бібліотеками Unity 6000.6.12f1 без помилок. Play Mode потребує призначення полів у сцені та ручної перевірки.

## Зупинка біля башти та обхід союзних споруд

- UnitCombat надає пріоритет башті дороги в межах attackRange. Будівлі входять до ефективної маски всіх юнітів.
- UnitMovement не проходить waypoint за живою ворожою баштою. Наземні юніти обходять союзні споруди за межами колайдерів і пропускають точки всередині них.
- Health надає межі колайдерів для обходу.
- Перевірено UnitData. Ембер використовує Wisp з маскою GroundUnits | AirUnits без Buildings. Prism має всі біти, Sentinel має GroundUnits | Buildings, Sprite і Stonekin мають Buildings.
- Додано Editor-скрипт UnitBuildingTargets, який додає Buildings до відсутніх масок під час імпорту редактором.
- C# і Editor-скрипт скомпільовано з бібліотеками Unity без помилок. Пакетний запуск Unity завершився помилкою ліцензування, тому збереження маски редактором і Play Mode залишаються неперевіреними.

### git diff --check
- Перевірка завершилася з кодом 2 через пробіли в рядках m_Name сцени Arena.unity (494 і 2373). Сцену не редаговано.

## Обліт союзних споруд повітряними юнітами

- У UnitMovement обхід колайдерів і пропуск waypoint-ів усередині союзних споруд поширено на всі юніти, зокрема Wisp.
- C# перевірено компілятором із бібліотеками Unity.

## Розміщення карт і черга

- CardSystem зберігає чотири слоти руки та дві карти черги. Додано PeekQueue.
- CardPlayService перевіряє стан матчу, карту, енергію та зону, застосовує карту й оновлює руку.
- CardPlacement і ComputerPlayer використовують сервіс для гри карт.
- PlacementZone задає межі для обох сторін і заклинань та малює їх у Scene View при виборі об’єкта.
- CardPlacementSetup додає компоненти й прив’язки в Arena без зміни посилань на маршрути.
- C# перевірено компілятором із бібліотеками Unity. Приклад перестановки дає [A,E,C,D|F,B].
- Пакетний запуск Unity завершився помилкою ліцензування. Налаштування сцени слід застосувати через меню Arcane Towers → Set Up Card Placement у редакторі. Play Mode не перевірено.


## HUD матчу та екран результату

- MatchHud показує енергію, чотири карти й наступну карту черги. HUD створює один екранний Canvas зі ScaleWithScreenSize.
- HealthIndicators використовує синій і червоний кольори за командою. Для споруд індикатори створюються під час запуску. Текстовий рядок HP прибрано.
- CardPlacement скасовує вибір через ПКМ/Esc, показує зони без колайдерів і передає PlayResult до HUD. PlacementZone відкриває наявні межі для відображення.
- MatchResultView використовує Canvas HUD для результату й кнопки Restart. Розміри та кольори UI мають значення за замовчуванням у серіалізованих полях.
- C# перевірено компілятором із бібліотеками Unity 6000.6.12f1. Play Mode не перевірено.


## Текст і фон прев’ю карти

- MatchHud показує назву й вартість наступної карти без префікса. Фон бере колір карти з меншою прозорістю через previewOpacity.
- Повідомлення PlayResult у MatchHud переведено на ASCII. Перевірено кодування MatchHud, CardPlacement і MatchResultView.


## Preview contrast and fortress activation

- MatchHud uses a lower preview background opacity and a configurable green outline.
- GameManager identifies the fortress from the existing structure references. Tower waits for the first HP decrease on each fortress and remains active after healing. Other towers retain their existing behavior.


## Preview size and placement grid

- MatchHud scales the next card to 80% and uses a translucent gray background and outline.
- CardPlacement draws a blue grid for player bounds and a faint red outline for computer bounds when a unit is selected. Geometry has no colliders. Colors, opacity and grid dimensions are configurable.


## Full arena placement tint

- CardPlacement draws continuous blue and red translucent fills across the lower and upper halves of each FieldBounds. Grid lines and outlines were removed. Indicators have no colliders. Placement rules remain unchanged.


## Placement tint alignment

- CardPlacement uses Field collider or renderer world bounds for the full field width and surface height. Tint depth follows the existing placement bounds and leaves a configurable neutral center strip. No placement rules changed.


## Narrow neutral band

- PlacementZone exposes a configurable neutralBandWidth of 1.5. Unit placement bounds extend to the edges of the band.
- CardPlacement uses the same bounds for tint limits. Spell bounds remain unchanged.

## AIController

- Renamed ComputerPlayer to AIController, preserving the component GUID. Updated CardPlacementSetup.
- AI checks its hand every 2–4 seconds and scores card and lane combinations. It considers nearby threats, tower health, the configured golem and healing within the spell radius.
- Waiting can win the score when the golem is unaffordable. Waiting never calls CardPlayService.TryPlay.
- Healing evaluates damaged friendly units and structures and their pairwise midpoints. Set the AIController golem field to the intended UnitData (Stonekin if that is the golem).
- CardPlacementSetup assigns Stonekin to the golem field when it is empty. Run Arcane Towers > Set Up Card Placement to save the reference in Arena.

## Shuffle starting decks

- CardSystem shuffles a copy of each deck with Fisher–Yates during Awake when shuffleOnStart is enabled.
- Each player and AI CardSystem shuffles independently before dealing the hand and queue. The serialized deck remains unchanged.
- Disable shuffleOnStart on either component to test its fixed order.

## Golem defense scoring

- AIController separates defense scores on threatened lanes from pressure scores on safe lanes.
- Golem receives its pressure bonus only on safe lanes and a defense penalty on threatened lanes. Other units receive defense scores for enemy types they can target.
- Waiting for the golem is disabled when the greatest threat exceeds the configurable defenseThreshold.

## AI threat and placement improvements

- AIController uses the friendly fortress as the defense reference after the side tower falls.
- Threat sums proximity contributions from targetable enemies and is capped at one.
- Defense placement interpolates between the defended structure and the nearest targetable enemy, then clamps to the placement zone. Pressure placement uses the front of the allowed zone.
- Unit scores include a configurable penalty for deviation from preferredCost, scaled by energy capacity.

## AI balance priorities

- AIController caps summed lane threat at the configurable maxThreat (default 3).
- While any lane exceeds defenseThreshold, unit actions defend threatened lanes with targetable enemies. Pressure and golem bonuses are suppressed.
- The golem bonus is now golemPressureWeight, default 0.7. The new field uses its default on existing components instead of the old serialized golemWeight value.
- Debug logging reports the selected action, score, greatest threat and per-lane threats, including when no action is available.

## Resume route after combat

- UnitMovement.ResumeRoute now skips waypoints behind the unit along its side's forward Z direction.
- UnitCombat passes the unit's side when pursuit ends. When no waypoints remain, existing movement continues toward the enemy structure.

## River and bridges

- Added RiverAndBridgesSetup to create or update the river and bridges in Arena using the lane routes. The visual surfaces have no colliders.
- LaneRoute exposes bridge positions derived from its waypoints. RiverCrossing centralizes river bank and bridge selection logic.
- UnitMovement steers ground units through the nearest bridge. Flying units ignore the river.
- UnitCombat retains pursued units within the configurable aggro leash and excludes ground targets on the opposite bank for ground attackers. Route movement resumes when pursuit ends.
- C# runtime and editor assemblies were compiled with the installed Unity references. The batch editor could not open Arena because the project was already open. Run Arcane Towers > Set Up River and Bridges in the open editor to save the scene and materials.

## River setup lookup fix

- RiverAndBridgesSetup now resolves the field under Arena and finds LaneRoute components on RouteLeft and RouteRight within the Arena scene.
- C# runtime and editor assemblies built with 0 errors using Unity references. Play Mode was not tested.

## Колізії наземних і повітряних юнітів
- Додано UnitCollisionLayers для призначення шарів GroundUnits і AirUnits та налаштування матриці фізики.
- UnitFactory призначає шар після спавну за isFlying.
- UnitCollisionLayersSetup додає шари за потреби, налаштовує матрицю та префаби з UnitData. За відсутності фізичного колайдера додає капсулу за межами моделі. Додає Rigidbody за потреби та обмежує обертання X/Z.
- C# runtime та Editor збірки скомпільовано з посиланнями Unity 6000.6.12f1 без помилок.
- Пакетний запуск Unity завершився до виконання меню через проблему запуску редактора/служби ліцензування. Для застосування до проєкту запустіть Arcane Towers → Set Up Unit Collision Layers у відкритому Unity. Play Mode не перевірено.

## Arena art and audio

- Додано ArenaArtSetup для шахової поверхні, берегів, мостів, моделей веж та префабів юнітів. Мапінг Sentinel → Warrior, Prism → Wizard, Wisp → Bat, Sprite → Dragon, Stonekin → Slime.
- TeamTint накладає командний колір через MaterialPropertyBlock. UnitVisual підтримує Animator або процедурний рух.
- MatchAudio отримав слоти музики й звуків та плавний перехід в останню хвилину. MatchParticles повторно використовує системи частинок.
- C# runtime та Editor перевірено компілятором із бібліотеками Unity 6000.6.12f1. Пакетний запуск Unity не відкрив проєкт через блокування іншою копією редактора. Для збереження сцени й префабів запустіть Arcane Towers → Set Up Arena Art. Play Mode та Console потребують перевірки в редакторі.
- Окремі моделі снарядів, наведення візуалів і пул снарядів не підключено. Поточна логіка миттєвого завдання шкоди збережена.

## Поверхні арени

- Додано EditorWindow ArenaSurfaceSetup для створення одного шахового Quad, двох смуг берегів та візуальних моделей річки і мостів.
- Текстура 2×2 використовує Point і Repeat. Розмір клітинки задається у вікні, початкове значення — 1 одиниця Unity. Поточне розміщення карт неперервне.
- Скрипт перевіряє bounds моделей, вирівнює їх по осях і дозволяє додатковий поворот на 90°. Висота поверхонь задається у вікні.
- Колайдер Field, RiverCrossing і LaneRoute збережено. Меню Arcane Towers → Set Up Arena Surfaces відкриває налаштування й кнопку Apply to Arena. Повторний запуск Set Up River and Bridges перезапише візуали.
- Клас ArenaSurfaceSetup перевірено компілятором із бібліотеками Unity 6000.6.12f1. Застосування сцени та Play Mode у редакторі не перевірено.

## Виправлення повторного застосування поверхонь

- ArenaSurfaceSetup явно перевіряє MeshFilter і MeshRenderer через порівняння Unity з null та додає відсутні компоненти.
- На Arena Surface видаляється лише власний MeshCollider. Колайдер поля та інші колайдери захищені перевіркою.
- Повторне застосування використовує наявні об’єкти й асети. Компіляцію перевірено бібліотеками Unity, повторний запуск у відкритому редакторі потребує перевірки.

## Зменшення ширини арени

- ArenaSurfaceSetup обрізає візуальну сітку на дві клітинки з кожного боку від початкових меж колайдера. Повторний запуск не накопичує обрізання.
- Поверхня, річка та береги центровані по X = 0 і мають однакову ширину. UV прив’язані до світового X = 0.
- Перед застосуванням перевіряються точки маршрутів, ширина мостів і межі споруд. Позиції та колайдери залишаються незмінними.
- Межі зон розміщення і колайдер поля залишаються початковими. Для фізичного обмеження розміщення потрібна окрема зміна цих меж.

## Виправлення частинок

- MatchParticles зупиняє нову ParticleSystem перед налаштуванням duration.
- Повторно використані системи вже зупиняються та очищуються під час повернення до пулу.

## Візуали веж і снарядів

- Tower отримав поворот turret до цілі, muzzle і посилання на візуальний снаряд. Health, завдання шкоди та підрахунок результату залишено без змін.
- Додано ObjectPool і VisualProjectile. Снаряд летить по дузі, орієнтується за дотичною та повертається до пулу.
- AttackEffectListener запускає снаряд для веж і зберігає Beam для юнітів.
- TowerVisualSetup створює префаби Arrow і Cannonball, підключає моделі до шести споруд і додає TeamTint. Поворот моделей вирівнюється за +Z за зміщенням верхньої частини.
- Меню Unity — Arcane Towers → Set Up Tower Visuals and Projectiles. Натисніть Apply to Arena після збереження сцени.
- Runtime і Editor перевірено компілятором із бібліотеками Unity 6000.6.12f1. Застосування сцени, фактичну орієнтацію імпортованих моделей і Play Mode потрібно перевірити в редакторі.

## Фізика та перемикання цілей юнітів

- UnitFactory шукає вільну позицію по колу в межах PlacementZone. Якщо зона заповнена, використовує позицію з найменшим перекриттям. UnitData містить параметр spawnClearance, CardPlayService передає зону спавну.
- UnitMovement налаштовує кінематичний Rigidbody, фіксує обертання та обмежує швидкість депенетрації. UnitCollisionLayers вимикає фізичні поштовхи між юнітами, зберігаючи поділ GroundUnits і AirUnits.
- UnitCollisionLayersSetup оновлює налаштування Rigidbody префабів через меню Arcane Towers → Set Up Unit Collision Layers.
- UnitCombat скидає переслідування втраченої цілі та рухається до точки взаємодії вежі або Fortress. Використано наявний Health.InteractionPoint з Collider.ClosestPoint. UnitMovement очищує стан обходу під час повернення до маршруту.
- Runtime і Editor скомпільовано компілятором Unity 6000.6.12f1. Перевірка фізики та бою в Play Mode залишається потрібною.

## Розходження та маршрут наземних юнітів

- UnitMovement додає плавне розходження по X/Z без імпульсів PhysX. Separation Radius і Separation Strength налаштовуються в Inspector. Зміщення обмежене полем і враховує споруди та берег річки.
- LaneRoute обирає найближчу точку попереду. UnitMovement пропускає точки позаду та веде наземних юнітів по діагоналі до входу на міст. Повітряний рух залишено без змін.
- UnitFactory передає межі арени до UnitMovement. Перевірити розходження големів, боковий спавн і проходження мостів з обох сторін у Play Mode.

## Візуали юнітів

- UnitVisualSetup налаштовує моделі Warrior, Wizard, Bat, Dragon і Slime для префабів Sentinel, Prism, Wisp, Sprite і Stonekin відповідно. Body має рівномірний масштаб.
- TeamTint використовує силу 0.3 та підтримує окреме синє або червоне кільце. Для повітряних юнітів кільце розташоване біля землі.
- Матеріали Bat і Dragon освітлено. Для моделей із доступними нелегасі кліпами створено контролери зі станами Idle, Walk, Attack, Die та параметрами Speed, Attack, Die. За відсутності кліпу руху Walk використовує Idle.
- Запуск у Unity — Arcane Towers → Set Up Unit Visuals → Apply to Unit Prefabs.
- Ресурси згенеровано Unity 6000.6.12f1 у копії проєкту, компіляція успішна. Для перевірки у Play Mode розмістити юнітів обох сторін і перевірити кільця, орієнтацію, рух та атаку.

## Rename units and cards

- Added the `Arcane Towers/Rename Units and Cards` Editor command. It renames the five UnitData assets, five unit prefabs, and six CardData assets through `AssetDatabase.RenameAsset`, preserving GUID-based references, and updates their internal names and display labels.
- UnitData, prefab, and card names now use Knight, Wizard, Golem, Dragon, Bat, and Heal. Updated `UnitVisualSetup` and `CardPlacementSetup` to use the renamed prefab and Golem asset paths.
- Changed classes: `RenameUnitAndCardAssets`, `UnitVisualSetup`, and `CardPlacementSetup`.

## Placement zones follow the trimmed arena

- `ArenaBounds` provides the shared playable arena bounds from the Field collider with a configurable horizontal trim. ArenaSurfaceSetup and CardPlacementSetup create it on Field; placement indicators, card validation, and AI spawn bounds use it.
- CardPlacement indicators and `PlacementZone.GetBounds` now clamp to the playable arena width. Unit cards and spells cannot be played in the two trimmed cells at either side.
- `CardPlacementSetup` assigns the shared bounds component to card placement and both placement zones through the Editor. Run `Arcane Towers > Set Up Card Placement` to update the Arena scene.
- `CardPlacementSetup` now searches nested and inactive scene objects for `Field`, then accepts a collider on Field or any child.
- Changed classes: `ArenaBounds`, `CardPlacement`, `PlacementZone`, `ArenaSurfaceSetup`, and `CardPlacementSetup`.

## Unit movement and attack visuals

- `UnitVisual` keeps flying units in the `Walk` animation while they travel and uses procedural steps when a ground unit has no `Walk` state. Attacks add a short visual lunge.
- `UnitVisualSetup` enables looping on imported idle and movement clips, creates a `Walk` state only when the model has a movement clip, and assigns the existing model controllers through the Editor.
- To apply clip import settings, controllers, and prefab updates, exit Play Mode and run `Arcane Towers > Set Up Unit Visuals > Apply to Unit Prefabs`.
- `AttackEffectListener` and `MatchParticles` skip attack effects for Knight, Golem, and Dragon. `Unit` exposes this visual policy in one place.
- Changed classes: `UnitVisual`, `UnitVisualSetup`, `AttackEffectListener`, `MatchParticles`, and `Unit`.

## Golem size and health bar placement

- `UnitVisualSetup` sets the Golem's normalized visual height to 1.95 (1.5 times the previous 1.3 target) and scales its team ring by 1.5. Reapplying the setup uses these fixed targets and does not accumulate scale.
- `HealthIndicators` places bars above the combined renderer bounds, with collider bounds as fallback, and applies configurable vertical clearance and a small horizontal offset toward the main camera.
- Changed classes: `UnitVisualSetup` and `HealthIndicators`.

## Match audio coverage

- Expanded `MatchAudio` with Inspector slots for UI, Knight, Wizard, Golem, Dragon, Bat, tower shots and hits, Heal, destruction, match results, and battle/overtime music. Added distance-aware SFX voices, per-clip cooldowns, grouped unit attack limiting, volume controls, and overtime crossfade/stinger.
- Added `PlaceholderAudioGenerator` with the Arcane Towers > Generate Placeholder Audio menu. It writes deterministic 44.1 kHz, 16-bit mono WAV files and skips files that already exist. Overtime music uses a detected ArenaMusic tonic and mode and a 40-second loop with a short endpoint fade.
- Added `MatchAudioSetup` with the Arcane Towers > Assign MatchAudio Slots menu to assign available assets to MatchAudio through SerializedObject and save Arena.
- Added audio-only notifications for successful card plays and actual health gains. Connected cancel input and queue rotation to UI audio. Combat and placement outcomes are unchanged.
- Changed classes: `MatchAudio`, `MatchAudioSetup`, `PlaceholderAudioGenerator`, `CardPlayService`, `Health`, `MatchHud`, and `CardPlacement`.
- Play Mode and Unity Editor compilation have not been run in this session.
## Git attributes and workflow rules
- Updated `.gitattributes` to enforce LF for C# and Markdown while preserving the Unity YAML/JSON and LFS template rules.
- Rewrote `AGENTS.md` with the project workflow, serialization, runtime, and validation rules for future steps.
- Changed classes: none.

## Asset organization

- Moved arena checker and river mesh assets into `Art/Materials/Arena` and `Art/Meshes`, and split unit visuals between `Art/Materials/Units` and `Art/Animation` while preserving their GUIDs.
- Renamed card icons to match Knight, Wizard, Golem, Dragon, Bat, and Heal. Removed empty `Prefabs/UI`, `Prefabs/Structures`, `Scripts/World`, and `VFX` folders.
- Updated `ArenaSurfaceSetup` and `UnitVisualSetup` output paths. No gameplay C# logic or serialized card/spell data changed.
- Changed classes: `ArenaSurfaceSetup` and `UnitVisualSetup`.

## Unreferenced asset cleanup

- Removed unreferenced `FieldAlt.mat`, `tile.fbx`, `tile-dirt.fbx`, `tile-hill.fbx`, `sprite_0006.mat`, `footstep_snow_003.ogg`, `QueueBell.wav`, and `Resources/Audio/Break.wav`, `PlayCard.wav`, and `Select.wav`, together with their `.meta` files. `QueueBell.wav` was not assigned by GUID; `PlaceholderAudioGenerator` can regenerate it.
- Kept `Warrior_Sword_Texture.png`, `Wizard_Staff_Texture.png`, and `Resources/Audio/Restore.wav`.
- Changed classes: none.

## Runtime setup cleanup

- Confirmed `GroundUnits` and `AirUnits` are already defined at TagManager indices 8 and 9, and the Physics matrix already ignores Ground/Ground, Ground/Air, and Air/Air collisions. `GameManager` now checks this configuration once at match startup; unit spawning no longer reconfigures the matrix or shows the setup-menu exception.
- Removed `leftRoute`/`rightRoute` and their accessors from `CardPlacement` and `AIController`, and removed `ArenaBounds.Configure` and `PlacementZone.ConfigureArenaBounds`. Their only callers were Editor setup scripts.
- Deleted every script and `.meta` file under `Assets/ArcaneTowers/Editor`. Runtime scripts contain no UnityEditor or `ArcaneTowers.Editor` references.
- After Editor script removal, no name or GUID references to `ArenaBank.mat`, `BridgeWood.mat`, or `RiverWater.mat` remained. Removed all three material assets and their `.meta` files.
- `UnitFactory` now requires `Unit`, `UnitVisual`, and `UnitCombat` on each prefab and throws a descriptive exception if one is missing. The five prefabs were updated by the user; Knight and Wizard weapon attachments remain in place. The user reports a clean Console and a working Play Mode match.
- Changed classes: `GameManager`, `UnitCollisionLayers`, `UnitFactory`, `CardPlacement`, `AIController`, `ArenaBounds`, and `PlacementZone`.


## Data-driven attacks and explicit scene references

- Added `UnitData.attackSounds`, `useAttackBeam`, and optional `hitVfx`; moved the existing five unit attack sound lists out of `MatchAudio`. `AttackEffectListener` and `MatchParticles` now read the effect policy from `UnitData`; Knight, Golem, and Dragon keep their existing beam/impact suppression.
- `UnitCombat` now reads attack values and target masks from `UnitData`. All five masks already included `Buildings` (directly or with other targets), so removing the forced `Buildings` flag changes no unit targeting behavior.
- Added `TowerData` assets for Ballista and Cannon and moved range, interval, damage, projectile, sounds, and turn speed there. All six scene towers now reference the matching data asset; tower shot and hit sounds keep their prior clips.
- `GameManager` now references player and computer fortresses directly. `ArenaBounds.field` and each unit prefab's `UnitVisual.body` are serialized references; the existing Body objects, weapon attachments, and HealthIndicators height offsets were preserved. Removed the Field and Body runtime name lookups. Spell and unit spawning APIs now take `ArenaSide`.
- Changed classes: `UnitData`, `Unit`, `UnitCombat`, `UnitFactory`, `UnitVisual`, `TowerData`, `Tower`, `GameManager`, `AttackEffectListener`, `MatchParticles`, `MatchAudio`, `ArenaBounds`, `CardPlacement`, `SpellData`, `HealingSpellData`, and `HealingSpell`.
- Unity CLI status reported its Editor as unreachable. YAML references were updated by GUID and fileID. Compilation and Play Mode checks were not available in this session.
