# DamageCalculator

Файл: [Assets/Scripts/Combat/DamageCalculator.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Combat/DamageCalculator.cs)  
Namespace: `PrehistoricRoguelike.Combat`

Статический класс для расчёта урона. Сам по себе не наносит урон и не проверяет попадание. PlayerWeapon использует его для расчёта урона обычных атак и особых способностей.

## Формула урона

```text
damage = baseDamage * (1 + k1 * attr1 + k2 * attr2)
```

Здесь baseDamage — базовый урон, k1 и k2 — коэффициенты скейлинга, attr1 и attr2 — значения атрибутов. Результат округляется до целого числа и не может быть меньше 1.

## Методы

У класса две перегрузки Compute:

```csharp
public static int Compute(float baseDamage, float primaryScaling,
    int primaryValue, float secondaryScaling, int secondaryValue)
```

Принимает базовый урон, коэффициенты и значения двух атрибутов. Возвращает рассчитанный урон.

```csharp
public static int Compute(WeaponData weapon,
    IAttributeSource attributes, float damageMultiplier = 1f)
```

Принимает данные оружия, источник атрибутов и множитель урона (по умолчанию 1). В этом варианте значения берутся из WeaponData и IAttributeSource. Если у оружия нет вторичного атрибута, он не учитывается в формуле.

Обе перегрузки возвращают int. При использовании второй нужно убедиться, что weapon и attributes не равны null. Иначе будет NullReferenceException.

PlayerWeapon.DamageFor передаёт дополнительный множитель в зависимости от ранга: `1 + (rank - 1) * 0.18`.

## Пример

```csharp
int damage = DamageCalculator.Compute(10f, 0.1f, 4, 0f, 0);
// damage == 14
```

Если базовый урон равен 10, сила равна 4, а коэффициент силы равен 0.1, получим 14 урона.

В боевой системе можно передать данные оружия и атрибуты игрока напрямую:

```csharp
int damage = DamageCalculator.Compute(weapon, attributes, 1.18f);
bool hit = target.TakeDamage(damage);
```

Здесь weapon — WeaponData, attributes — IAttributeSource, target — Health цели. Множитель 1.18 соответствует второму рангу оружия. Если цель неуязвима, TakeDamage вернёт false.

Комментарии к обеим перегрузкам есть в [DamageCalculator.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Scripts/Combat/DamageCalculator.cs). Тесты: [DamageCalculatorTests.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/main/Assets/Tests/EditMode/DamageCalculatorTests.cs).

[Структура проекта](01-architecture.md) | [UML](05-uml.md)
