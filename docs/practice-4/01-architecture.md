# Практическая №4. Обзор технической архитектуры

Проект Unity/C# организован по игровым подсистемам. Точка входа — сцена [Boot.unity](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scenes/Boot.unity), работающая с GameBootstrap. Конфигурации хранятся в ScriptableObject-ресурсах. Исходная версия: [f2b34c5](https://github.com/ChertopoJIoh/prehistoric-roguelike/commit/f2b34c5508bd7b869c536d91b183dd22e7628064).

| Подсистема | Ответственность и основные классы | Код | Зависимости |
|---|---|---|---|
| Управление забегом | GameBootstrap: создание героя и эпох, переходы, пауза, завершение и рестарт; GameAudio, CameraFollow | [Core](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Core) | Уровни, игрок, враги, интерфейс |
| Управление героем | PlayerController, PlayerInputReader, PlayerStats: ввод, физика, прыжок, перекат, события атаки | [Player](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Player) | Unity Rigidbody2D, Health |
| Бой и здоровье | Health, DamageCalculator, IAttributeSource, Projectile, TerrainSight, PlayerWeapon, WeaponData: оружие, формула урона, попадания и смерть | [Combat](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Combat), [Weapons](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Weapons), [Health.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Core/Health.cs) | Ввод, атрибуты, физика, данные оружия |
| Враги и боссы | EnemyAgent, EnemyData, BossData, BossSpecial, XpReward: поведение, атаки, награды за смерть | [Enemies](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Enemies) | Health, атрибуты игрока, физика, GameBootstrap |
| Уровни и среда | RunData, EraData, LevelBuilder, RoomEncounter, LevelExit, TerrainTrap, HealingMushroom: построение комнат, спавн, закрытие/открытие прохода, ловушки и лечение | [Level](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Level) | Данные врагов, Health, GameBootstrap |
| Прогрессия и эволюция | LevelProgression (чистая модель), PlayerAttributes (адаптер Unity), PlayerEvolution, EvolutionStage: опыт, очки, атрибуты, стадии | [Player](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Player) | IAttributeSource, Health, PlayerController; события XpReward |
| Интерфейс | GameHud, LevelUpMenu, InterfaceStyle: состояние боя, оружия, очки, меню | [UI](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/UI) | GameBootstrap, PlayerAttributes, PlayerWeapon, Health |
| Контент | ScriptableObject и ресурсы: EraData, RunData, WeaponData, EnemyData, PlayerStats, EvolutionStage | [Resources](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Resources) | Unity Resources, потребляющие эти данные подсистемы |

## Взаимодействие

GameBootstrap создаёт PlayerController и компоненты героя, строит эпоху через LevelBuilder, создаёт врагов и выход. PlayerController передаёт запрос атаки в PlayerWeapon; тот рассчитывает урон через DamageCalculator и вызывает Health.TakeDamage у цели. Событие Health.Died приводит к награде XpReward, обновлению прогрессии и, в зависимости от объекта, открытию прохода, завершению этапа или забега. PlayerAttributes выдаёт очки и события изменения; PlayerEvolution и HUD реагируют на прогресс.

## Выбранные подсистемы и общие классы

Для UML выбраны **бой и здоровье**, а также **прогрессия и эволюция**: они связаны сценарием убийства врага и получения опыта. Общие классы:

- [Health](02-health.md) — герой, враги, ловушки, лечение и управление комнатами.
- [LevelProgression](03-level-progression.md) — модель уровней, атрибутов и общего бюджета очков; пригодна для тестов без сцены.
- [DamageCalculator](04-damage-calculator.md) — расчёт урона независимо от конкретного контроллера через IAttributeSource.

Изученные тесты: [Assets/Tests/EditMode](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Tests/EditMode) — DamageCalculatorTests, LevelProgressionTests, EvolutionContentTests, RoomTraversalTests. Тесты не запускались при подготовке документации.

[UML](05-uml.md) · [Оглавление](../README.md)
