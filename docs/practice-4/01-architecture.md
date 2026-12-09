# Структура проекта

Все игровые скрипты находятся в Assets/Scripts. Игра запускается со сцены [Boot.unity](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scenes/Boot.unity). За запуск забега отвечает GameBootstrap. Настройки оружия, врагов, эпох и персонажа хранятся в ScriptableObject.

| Подсистема | За что отвечает и основные классы | Код | Зависимости |
|---|---|---|---|
| Управление забегом | GameBootstrap: создание героя и эпох, переходы, пауза, завершение и рестарт; GameAudio, CameraFollow | [Core](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Core) | Уровни, игрок, враги, интерфейс |
| Управление героем | PlayerController, PlayerInputReader, PlayerStats: ввод, физика, прыжок, перекат, события атаки | [Player](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Player) | Unity Rigidbody2D, Health |
| Бой и здоровье | Health, DamageCalculator, IAttributeSource, Projectile, TerrainSight, PlayerWeapon, WeaponData: оружие, формула урона, попадания и смерть | [Combat](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Combat), [Weapons](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Weapons), [Health.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Core/Health.cs) | Ввод, атрибуты, физика, данные оружия |
| Враги и боссы | EnemyAgent, EnemyData, BossData, BossSpecial, XpReward: поведение, атаки, награды за смерть | [Enemies](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Enemies) | Health, атрибуты игрока, физика, GameBootstrap |
| Уровни и среда | RunData, EraData, LevelBuilder, RoomEncounter, LevelExit, TerrainTrap, HealingMushroom: построение комнат, спавн, закрытие/открытие прохода, ловушки и лечение | [Level](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Level) | Данные врагов, Health, GameBootstrap |
| Прогрессия и эволюция | LevelProgression, PlayerAttributes, PlayerEvolution, EvolutionStage: опыт, очки, атрибуты, стадии | [Player](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/Player) | IAttributeSource, Health, PlayerController; события XpReward |
| Интерфейс | GameHud, LevelUpMenu, InterfaceStyle: состояние боя, оружия, очки, меню | [UI](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Scripts/UI) | GameBootstrap, PlayerAttributes, PlayerWeapon, Health |
| Контент | ScriptableObject и ресурсы: EraData, RunData, WeaponData, EnemyData, PlayerStats, EvolutionStage | [Resources](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Resources) | Unity Resources, игровые подсистемы |

## Как всё связано

GameBootstrap создаёт игрока, после чего LevelBuilder собирает уровень. Ввод игрока обрабатывает PlayerController, а непосредственно за атаки отвечает PlayerWeapon. Он рассчитывает урон через DamageCalculator и передаёт его в Health противника.

После смерти врага XpReward начисляет опыт игроку. PlayerAttributes обновляет уровень и очки прокачки, а PlayerEvolution меняет внешний вид персонажа, когда достигнут нужный уровень. За открытие прохода после зачистки комнаты отвечает RoomEncounter.

## Общие классы

- [Health](02-health.md) используется у игрока и врагов, в ловушках и лечении.
- [LevelProgression](03-level-progression.md) содержит всю логику уровней и очков. Его можно использовать отдельно от Unity-сцены.
- [DamageCalculator](04-damage-calculator.md) рассчитывает урон по параметрам оружия и атрибутам.

В [Assets/Tests/EditMode](https://github.com/ChertopoJIoh/prehistoric-roguelike/tree/main/Assets/Tests/EditMode) находятся тесты урона, прокачки, эволюции и прохождения комнат.

Для [UML-диаграмм](05-uml.md) взяли боевую систему и систему прокачки, так как они тесно связаны между собой.

[Оглавление](../README.md)
