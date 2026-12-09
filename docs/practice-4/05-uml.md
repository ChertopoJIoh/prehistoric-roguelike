# UML-диаграммы и сценарий для защиты

Диаграммы отражают исходники на 09.12.2026. В классах показаны существенные для подсистемы поля и операции, не все служебные члены. Связи: сплошная стрелка — ассоциация/ссылка, пунктирная — зависимость, ромб — композиция, пунктир с треугольником — реализация интерфейса. Видимость: + public, − private, ~ internal. События представлены как именованные члены.

## 1. Диаграмма классов — бой и здоровье


![Диаграмма классов — бой и здоровье](diagrams/01-combat.svg)

[SVG в полном размере](diagrams/01-combat.svg)

[Редактируемый исходник](diagrams/01-combat.mmd).

PlayerWeapon хранит ссылку на контроллер, читает WeaponData и источник атрибутов, вызывает DamageCalculator, проверяет TerrainSight и вызывает Health.TakeDamage. Health отделяет принятие урона от расчёта. EnemyAgent использует Health для собственного состояния и нанесения урона герою.

## 2. Диаграмма классов — прогрессия и эволюция


![Диаграмма классов — прогрессия и эволюция](diagrams/02-progression.svg)

[SVG в полном размере](diagrams/02-progression.svg)

[Редактируемый исходник](diagrams/02-progression.mmd).

PlayerAttributes владеет одной моделью LevelProgression. Оба реализуют IAttributeSource. XpReward подписывается на Died, получает доступ к PlayerAttributes через GameBootstrap. PlayerEvolution реагирует на каждое событие LeveledUp; новый облик выбирается из доступных EvolutionStage.

## 3. Диаграмма последовательности

**Сценарий:** герой обычной ближней атакой поражает одного врага; при смертельном попадании получает XP и при достижении порога повышает уровень. Рассматривается одна цель из цикла ApplyHits, без дальнобойной ветки; предусловие — активный забег, ближнее оружие экипировано. Синхронный порядок событий внутри Health и модели XP сохранён.


![Диаграмма последовательности](diagrams/03-sequence.svg)

[SVG в полном размере](diagrams/03-sequence.svg)

[Редактируемый исходник](diagrams/03-sequence.mmd).

## 4. Диаграмма активности того же сценария

Начальный/конечный узлы, действия и ромбы условий. Ветвь «не достигнут кадр» означает отмену атаки, а не ожидание следующего Update; активность рассматривает конкретную цель. Для нескольких коллайдеров ApplyHits повторяет проверку, не допуская двойного попадания по одному Health.


![Диаграмма активности](diagrams/04-activity.svg)

[SVG в полном размере](diagrams/04-activity.svg)

[Редактируемый исходник](diagrams/04-activity.mmd).

## Как показать сценарий при сдаче

1. [PlayerController.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/PlayerController.cs): ввод приводит к AttackRequested.
2. [PlayerWeapon.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Weapons/PlayerWeapon.cs): TryAttack проверяет доступность; BeginAttackMotion запускает анимацию; на кадре удара PerformBasicAttack вызывает ветвь ближнего HitArea/ApplyHits. ApplyHits исключает себя и дубликаты, проверяет TerrainSight.CanReach и TakeDamage.
3. [Health.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Core/Health.cs): TakeDamage возвращает false при непринятом уроне; иначе снижает HP и вызывает Damaged, Changed, при нуле — Die и Died.
4. [EnemyAgent.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Enemies/EnemyAgent.cs): при создании противника XpReward.Init подписывается на Health.Died.
5. [XpReward.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Enemies/XpReward.cs): Grant проверяет доступ к герою, вызывает AddXp и показывает всплывающий XP.
6. [PlayerAttributes.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/PlayerAttributes.cs) и [LevelProgression.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/LevelProgression.cs): входные проверки, цикл порогов, начисление очков, события.
7. [PlayerEvolution.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/PlayerEvolution.cs): реакция на LeveledUp; стадии визуально соответствуют уровням 1, 3, 6.

**Пример переиспользования:** если участник делает новую ловушку, ему не нужно самостоятельно менять HP и реализовывать смерть. Он получает Health цели и вызывает TakeDamage, учитывая результат bool (см. [страницу класса](02-health.md)). Если true — можно запустить эффект попадания; если false — эффект принятого урона не нужен. Слушатели Died получают событие при смерти автоматически.

Диаграммы сверены текстово с C#; запуск Unity не производился.

Редактируемые исходники Mermaid (.mmd) доступны под каждой диаграммой. Для SVG также сохранены [скрипт построения](diagrams/render.py) и исходники Graphviz (.dot).

[Обзор](01-architecture.md) · [Оглавление](../README.md)
