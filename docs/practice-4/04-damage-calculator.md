# DamageCalculator

**Путь:** [Assets/Scripts/Combat/DamageCalculator.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/f2b34c5508bd7b869c536d91b183dd22e7628064/Assets/Scripts/Combat/DamageCalculator.cs).
**Пространство имён:** `PrehistoricRoguelike.Combat`. Статический класс.

## Назначение

Общая формула расчёта урона. Отделяет численный расчёт от физики попадания, выбора оружия и изменения здоровья. Перегрузка принимает IAttributeSource, поэтому не требует конкретный Unity-компонент PlayerAttributes и может работать с LevelProgression или тестовой реализацией.

## Публичные методы

| Сигнатура | Параметры | Возврат |
|---|---|---|
| static int Compute(float baseDamage, float primaryScaling, int primaryValue, float secondaryScaling, int secondaryValue) | baseDamage — базовый урон; primaryScaling, secondaryScaling — коэффициенты; primaryValue, secondaryValue — значения атрибутов | max(1, Mathf.RoundToInt(baseDamage × (1 + primaryScaling × primaryValue + secondaryScaling × secondaryValue))) |
| static int Compute(WeaponData weapon, IAttributeSource attributes, float damageMultiplier = 1f) | weapon — конфигурация оружия; attributes — источник атрибутов; damageMultiplier — множитель (например, ранга) | Целый урон по той же формуле, с учётом множителя и наличия вторичного атрибута |

## Условия и особенности

- WeaponData и IAttributeSource должны быть ненулевыми: метод не защищает от null и может вызвать NullReferenceException.
- При hasSecondaryAttribute = false вторичный атрибут не участвует в расчёте.
- Результат ограничен снизу единицей; факт попадания и неуязвимость проверяются другими классами.
- Методы не изменяют оружие, атрибуты или здоровье; ожидаемые входы — конечные числа игровых конфигураций.
- PlayerWeapon.DamageFor передаёт множитель ранга 1 + (rank − 1) × 0.18.

## Пример: вычисление и применение

```csharp
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Weapons;

public static class DamageExample
{
    public static bool TryApply(Health target, WeaponData weapon,
                               IAttributeSource attributes)
    {
        if (target == null || weapon == null || attributes == null)
            return false;
        int damage = DamageCalculator.Compute(weapon, attributes, 1.18f);
        return target.TakeDamage(damage);
    }
}
```

Например, при базе 10, основном коэффициенте 0.1 и атрибуте 4, без вторичного скейлинга и ранга: Compute(10f, 0.1f, 4, 0f, 0) возвращает 14. Пример использует Health отдельно — калькулятор сам не наносит урон.

## Документирующие комментарии

В коде класс и обе перегрузки имеют XML summary с формулой, округлением и описанием оружейного расчёта. Исходники оставлены без изменений. См. [DamageCalculatorTests](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Tests/EditMode/DamageCalculatorTests.cs).

[Обзор](01-architecture.md) · [UML](05-uml.md)
