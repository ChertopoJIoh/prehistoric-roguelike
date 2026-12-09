# Health

**Путь:** [Assets/Scripts/Core/Health.cs](https://github.com/ChertopoJIoh/prehistoric-roguelike/blob/f2b34c5508bd7b869c536d91b183dd22e7628064/Assets/Scripts/Core/Health.cs).
**Пространство имён:** `PrehistoricRoguelike.Core`. Класс наследует MonoBehaviour.

## Назначение

Единая модель здоровья героя и противников. Хранит текущее и максимальное HP, состояние смерти, таймер и счётчик блокировок неуязвимости. В Awake устанавливается Current = Max. Update уменьшает таймер на Time.deltaTime. Используется атаками, ловушками, грибами, наградой за убийство и логикой открытия комнат.

## Публичный API

| Метод | Параметры | Возврат и эффект |
|---|---|---|
| SetMax(int value, bool fill) | value — новый максимум; fill — заполнить HP | void; Max не ниже 1, Current заполняется или ограничивается новым Max; Changed |
| TakeDamage(int amount) | amount — величина урона | bool: false при смерти, неположительном уроне или неуязвимости; true при применении; HP не ниже 0, Damaged и Changed, затем Died при нуле или таймер защиты |
| Heal(int amount) | amount — величина лечения | void; игнорирует мёртвого и amount ≤ 0; иначе HP не выше Max, Changed |
| Kill() | — | void; смерть без учёта защиты, Changed и Died, повторный вызов для мёртвого ничего не делает |
| Revive() | — | void; IsDead = false, обнуляет таймер, Current = Max, Changed |
| PushInvulnerable() | — | void; увеличивает число активных блокировок |
| PopInvulnerable() | — | void; уменьшает число блокировок, не опуская ниже нуля |
| GrantInvulnerability(float seconds) | seconds — длительность в секундах | void; увеличивает таймер до max(текущий, seconds), не укорачивает защиту |

Свойства: Max, Current, IsDead, IsInvulnerable (только чтение); HurtInvulnerability (чтение/запись). События: Damaged(int amount), Changed(int current, int max), Died().

## Условия и особенности

- Компонент должен быть создан на GameObject и инициализирован Unity.
- Неположительный урон и урон по защищённой цели не проходят; вызывающей системе следует проверять bool.
- Damaged передаёт запрошенный amount, не фактическую потерю HP при избыточном уроне.
- TakeDamage вызывает Changed перед Die, а Died — после изменения IsDead.
- SetMax не снимает состояние смерти; для возрождения нужен Revive.
- Revive сбрасывает временный таймер, но не сбрасывает счётчик блокировок. Push/Pop следует вызывать сбалансированно.
- События синхронные; обработчики должны быть корректными, а подписки необходимо снимать при уничтожении объекта.

## Пример: атака по цели

```csharp
using PrehistoricRoguelike.Core;

public static class HitExample
{
    public static bool TryHit(Health target, int damage)
    {
        if (target == null)
            return false;
        // Эффекты попадания выполняются только при принятом уроне.
        return target.TakeDamage(damage);
    }
}
```

Аналогичная проверка используется в PlayerWeapon.ApplyHits вместе с TerrainSight.CanReach. Событие Died может слушать XpReward, не вмешиваясь в расчёт урона.

## Документирующие комментарии

В существующем исходнике класс и все восемь публичных методов имеют C# XML-комментарии `/// <summary>…</summary>`. Например: у TakeDamage указано, что true означает прошедший урон; у GrantInvulnerability — что уже действующая защита не сокращается. Требование уже выполнено, изменения исходника не нужны.

[Обзор](01-architecture.md) · [UML](05-uml.md)
