# LevelProgression

Файл: [Assets/Scripts/Player/LevelProgression.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/LevelProgression.cs)  
Namespace: `PrehistoricRoguelike.Player`

Этот класс отвечает за опыт, уровень, атрибуты и свободные очки прокачки. В отличие от PlayerAttributes, он не наследуется от MonoBehaviour, поэтому его можно использовать и тестировать без сцены Unity. Реализует интерфейс IAttributeSource.

Игрок начинает с первого уровня и нулём очков. За новый уровень получает одно очко, которое можно потратить на атрибут или улучшение оружия.

## Методы

| Метод | Параметры | Что делает |
|---|---|---|
| `static int XpForLevel(int level)` | Текущий уровень | Возвращает нужное количество опыта: 50 + 25 × (max(1, level) − 1). |
| `int Get(AttributeType type)` | Strength, Agility или Intelligence | Возвращает значение атрибута (0 для неизвестного типа). |
| `void AddXp(int amount)` | Количество опыта | Добавляет опыт и повышает уровень при достижении порога. Нулевые и отрицательные значения игнорируются. |
| `bool TrySpendPoint(AttributeType type)` | Выбранный атрибут | Повышает атрибут на 1 и тратит очко. Возвращает false, если очков нет или указан неправильный тип. |
| `bool TrySpendUpgradePoint()` | — | Тратит одно очко на улучшение оружия. Возвращает false, если очков нет. |

## Свойства и события

- `Level` — уровень игрока.
- `Xp` — текущий опыт.
- `UnspentPoints` — свободные очки.
- `XpToNextLevel` — порог опыта для следующего уровня.

Событие `LeveledUp(int level)` срабатывает при каждом повышении уровня. Если одновременно начислить много опыта, можно сразу получить несколько уровней. Оставшийся опыт не пропадает.

При вызове методов TrySpendPoint и TrySpendUpgradePoint нужно проверять возвращаемое значение. Они расходуют очки из одного общего запаса.

## Пример

```csharp
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Player;

var progress = new LevelProgression();
progress.AddXp(126);
bool spent = progress.TrySpendPoint(AttributeType.Strength);
```

После выполнения уровень будет равен 3, останется 1 XP и одно свободное очко. spent будет true, а сила увеличится до 1.

В игре этим классом пользуется PlayerAttributes. Он начисляет опыт и обновляет параметры персонажа. Проверка того, жив ли игрок, находится именно в PlayerAttributes.AddXp.

XML-комментарии находятся в [LevelProgression.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Player/LevelProgression.cs), описание Get наследуется от [IAttributeSource](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Combat/IAttributeSource.cs). Тесты: [LevelProgressionTests.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Tests/EditMode/LevelProgressionTests.cs).

[Структура проекта](01-architecture.md) | [UML](05-uml.md)
