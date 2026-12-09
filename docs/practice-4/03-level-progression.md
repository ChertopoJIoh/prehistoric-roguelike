# LevelProgression

**Путь:** [Assets/Scripts/Player/LevelProgression.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/f2b34c5508bd7b869c536d91b183dd22e7628064/Assets/Scripts/Player/LevelProgression.cs).
**Пространство имён:** `PrehistoricRoguelike.Player`. Sealed C#-класс, реализующий IAttributeSource, не требует Unity-сцены.

## Назначение

Хранит уровень, накопленный XP, свободные очки и значения силы, ловкости, интеллекта. PlayerAttributes оборачивает модель и связывает её с Unity, интерфейсом и эволюцией. Новый объект начинает с Level = 1, нулевого XP и очков. Один уровень даёт одно свободное очко; очки атрибутов и оружия расходуются из общего бюджета.

## Публичный API

| Метод | Параметры | Возврат и эффект |
|---|---|---|
| static XpForLevel(int level) | level — текущий уровень | int: 50 + 25 × (max(1, level) − 1), порог XP; состояние не меняется |
| Get(AttributeType type) | Strength, Agility или Intelligence | int: значение атрибута; для неизвестного enum — 0 |
| AddXp(int amount) | amount — начисляемый XP | void; amount ≤ 0 игнорируется; при каждом достигнутом пороге уменьшает остаток, повышает Level и UnspentPoints, вызывает LeveledUp |
| TrySpendPoint(AttributeType type) | выбранный атрибут | bool: true при успешном расходе одного очка и увеличении атрибута; false если очков нет или тип неизвестен |
| TrySpendUpgradePoint() | — | bool: true при расходе очка на экипировку, false при отсутствии очков |

Свойства: Level, Xp, UnspentPoints, XpToNextLevel — читаются извне, но их изменение контролирует модель. Событие LeveledUp(int level) вызывается для каждого достигнутого уровня.

## Условия и особенности

- Проверять bool при тратах; не увеличивать UI-показатели до успешного результата.
- Один большой пакет XP может вызвать несколько событий LeveledUp за один AddXp. Остаток сохраняется; например, 126 XP с уровня 1 даёт уровень 3 и 1 XP.
- Не использовать LevelProgression для управления смертью героя, визуалом или сбросом текущей сцены. Эти обязанности у PlayerAttributes и GameBootstrap.
- PlayerAttributes.AddXp дополнительно проверяет смерть героя и вызывает Changed после обработки порогов.

## Пример: проверка прогрессии без сцены

```csharp
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Player;

var progress = new LevelProgression();
progress.AddXp(126);
bool spent = progress.TrySpendPoint(AttributeType.Strength);
// Level == 3, Xp == 1, UnspentPoints == 1,
// spent == true, Get(AttributeType.Strength) == 1.
```

В реальной игре PlayerAttributes использует эту модель, обновляет производные параметры героя и транслирует LeveledUp.

## Документирующие комментарии

У класса, XpForLevel, AddXp, TrySpendPoint и TrySpendUpgradePoint уже присутствуют XML summary; Get имеет `/// <inheritdoc />`, наследующий комментарий интерфейса [IAttributeSource](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Combat/IAttributeSource.cs). Изменения кода не требуются. См. также [LevelProgressionTests](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Tests/EditMode/LevelProgressionTests.cs).

[Обзор](01-architecture.md) · [UML](05-uml.md)
