# UML-диаграммы

## 1. Диаграмма классов боевой системы

![Боевая система](diagrams/01-combat.svg)

[Открыть в полном размере](diagrams/01-combat.svg) | [Исходник](diagrams/01-combat.mmd)

PlayerController отвечает за управление персонажем, а PlayerWeapon — за его атаки. Данные оружия хранятся в WeaponData. Урон рассчитывается через DamageCalculator, после чего передаётся в Health противника. EnemyAgent также использует Health для обычных атак по игроку.

## 2. Диаграмма классов системы прокачки

![Система прокачки](diagrams/02-progression.svg)

[Открыть в полном размере](diagrams/02-progression.svg) | [Исходник](diagrams/02-progression.mmd)

В LevelProgression хранится уровень игрока, опыт и атрибуты. PlayerAttributes использует этот класс и связывает его с остальными компонентами игрока. При смерти врага XpReward начисляет опыт. PlayerEvolution подписывается на повышение уровня и при необходимости меняет облик персонажа.

## 3. Диаграмма последовательности

Сценарий: игрок атакует врага ближним оружием, убивает его, получает опыт и, если опыта достаточно, повышает свой уровень. На диаграмме показано попадание по одному врагу.

![Последовательность атаки и получения опыта](diagrams/03-sequence.svg)

[Открыть в полном размере](diagrams/03-sequence.svg) | [Исходник](diagrams/03-sequence.mmd)

## 4. Диаграмма активности

Тот же сценарий, но здесь показаны условия, при которых атака или начисление опыта могут не произойти, например если враг неуязвим или игрок уже мёртв.

![Активность атаки и получения опыта](diagrams/04-activity.svg)

[Открыть в полном размере](diagrams/04-activity.svg) | [Исходник](diagrams/04-activity.mmd)

## Где этот сценарий находится в коде

1. [PlayerController.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/PlayerController.cs) — при нажатии ЛКМ вызывается событие AttackRequested.
2. [PlayerWeapon.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Weapons/PlayerWeapon.cs) — TryAttack проверяет, можно ли атаковать. На кадре удара вызывается PerformBasicAttack, который для ближнего оружия ищет цели и через ApplyHits передаёт урон в Health. Дублирующиеся цели и цели за препятствиями пропускаются.
3. [Health.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Core/Health.cs) — TakeDamage проверяет возможность получить урон, снимает HP и вызывает события Damaged и Changed. Если HP стало равно 0, вызывается Died.
4. [EnemyAgent.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Enemies/EnemyAgent.cs) и [XpReward.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Enemies/XpReward.cs) — при создании врага награда привязывается к Died. После смерти врага Grant вызывает AddXp.
5. [PlayerAttributes.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/PlayerAttributes.cs) и [LevelProgression.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/LevelProgression.cs) — добавляют опыт, обновляют уровень и выдают очки прокачки.
6. [PlayerEvolution.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/PlayerEvolution.cs) — обрабатывает LeveledUp. На уровнях 3 и 6 персонаж меняет стадию эволюции.

## Использование общих классов

Например, при добавлении новой ловушки не нужно отдельно писать логику урона и смерти. Достаточно получить Health игрока и вызвать TakeDamage. По возвращаемому значению можно понять, прошёл ли урон. Если здоровье упадёт до нуля, Health сам вызовет событие Died.

[Описание Health](02-health.md) | [Структура проекта](01-architecture.md) | [Оглавление](../README.md)
