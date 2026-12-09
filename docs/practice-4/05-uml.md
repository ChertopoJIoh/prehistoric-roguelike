# UML-диаграммы и сценарий для защиты

Диаграммы отражают исходники на 09.12.2026. В классах показаны существенные для подсистемы поля и операции, не все служебные члены. Связи: сплошная стрелка — ассоциация/ссылка, пунктирная — зависимость, ромб — композиция, пунктир с треугольником — реализация интерфейса. Видимость: + public, − private, ~ internal. События представлены как именованные члены.

## 1. Диаграмма классов — бой и здоровье


```mermaid
classDiagram
direction TB
class PlayerController {
  +Health Health
  +bool IsRolling
  +event AttackRequested
  +event AbilityRequested
}
class PlayerWeapon {
  +WeaponData Current
  +int CurrentDamage
  +Equip(WeaponData weapon)
  ~DamageFor(WeaponData weapon) int
  -TryAttack()
  -PerformBasicAttack()
  -ApplyHits()
}
class WeaponData {
  +float baseDamage
  +AttributeType primaryAttribute
  +float primaryScaling
  +bool hasSecondaryAttribute
  +AttributeType secondaryAttribute
  +float secondaryScaling
  +float attackProjectileSpeed
}
class DamageCalculator {
  <<static>>
  +Compute(baseDamage, primaryScaling, primaryValue, secondaryScaling, secondaryValue) int$
  +Compute(WeaponData weapon, IAttributeSource attributes, float damageMultiplier) int$
}
class IAttributeSource {
  <<interface>>
  +Get(AttributeType type) int
}
class Health {
  -int maxHealth
  -int invulnerableLocks
  -float invulnerableTimer
  +int Current
  +bool IsDead
  +bool IsInvulnerable
  +TakeDamage(int amount) bool
  +Heal(int amount)
  +Kill()
  +Revive()
  +event Died
}
class EnemyAgent
class TerrainSight {
  +CanReach()
}
PlayerWeapon --> PlayerController : references / subscribes
PlayerWeapon --> WeaponData : equips
PlayerWeapon ..> DamageCalculator : computes
PlayerWeapon ..> Health : applies hit
PlayerWeapon --> TerrainSight : checks reach
DamageCalculator ..> WeaponData : reads
DamageCalculator ..> IAttributeSource : reads
PlayerController --> Health : controls
EnemyAgent --> Health : own and target
```

[Редактируемый исходник](diagrams/01-combat.mmd).

PlayerWeapon хранит ссылку на контроллер, читает WeaponData и источник атрибутов, вызывает DamageCalculator, проверяет TerrainSight и вызывает Health.TakeDamage. Health отделяет принятие урона от расчёта. EnemyAgent использует Health для собственного состояния и нанесения урона герою.

## 2. Диаграмма классов — прогрессия и эволюция


```mermaid
classDiagram
direction TB
class IAttributeSource {
  <<interface>>
  +Get(AttributeType type) int
}
class PlayerAttributes {
  +int Level
  +int Xp
  +int UnspentPoints
  +float AttackSpeedMultiplier
  +float AbilityCooldownMultiplier
  +AddXp(int amount)
  +Get(AttributeType type) int
  +TrySpendPoint(AttributeType type) bool
  ~TrySpendUpgradePoint() bool
  +event LeveledUp
  +event Changed
}
class LevelProgression {
  -int strength
  -int agility
  -int intelligence
  +int Level
  +int Xp
  +int UnspentPoints
  +int XpToNextLevel
  +XpForLevel(int level) int$
  +AddXp(int amount)
  +Get(AttributeType type) int
  +TrySpendPoint(AttributeType type) bool
  +TrySpendUpgradePoint() bool
  +event LeveledUp
}
class PlayerEvolution {
  ~EvolutionStage Current
  ~int StageIndex
  ~Init(PlayerAttributes stats, SpriteRenderer renderer)
  -OnLeveledUp(int level)
  -UpdateStage(int level)
}
class EvolutionStage {
  +int requiredLevel
}
class XpReward {
  -int amount
  +Init(Health target, int xp)
  -Grant()
}
class Health {
  +bool IsDead
  +SetMax(int value, bool fill)
  +Heal(int amount)
  +event Died
}
class GameBootstrap {
  +PlayerAttributes PlayerAttributes
}
IAttributeSource <|.. PlayerAttributes
IAttributeSource <|.. LevelProgression
PlayerAttributes *-- "1" LevelProgression : owns
PlayerAttributes --> Health : derived stats
PlayerEvolution --> PlayerAttributes : subscribes
PlayerEvolution --> "0..*" EvolutionStage : reads
XpReward --> Health : subscribes
XpReward ..> GameBootstrap : Instance
GameBootstrap --> PlayerAttributes : holds
XpReward ..> PlayerAttributes : AddXp
```

[Редактируемый исходник](diagrams/02-progression.mmd).

PlayerAttributes владеет одной моделью LevelProgression. Оба реализуют IAttributeSource. XpReward подписывается на Died, получает доступ к PlayerAttributes через GameBootstrap. PlayerEvolution реагирует на каждое событие LeveledUp; новый облик выбирается из доступных EvolutionStage.

## 3. Диаграмма последовательности

**Сценарий:** герой обычной ближней атакой поражает одного врага; при смертельном попадании получает XP и при достижении порога повышает уровень. Рассматривается одна цель из цикла ApplyHits, без дальнобойной ветки; предусловие — активный забег, ближнее оружие экипировано. Синхронный порядок событий внутри Health и модели XP сохранён.


```mermaid
sequenceDiagram
actor P as Игрок
participant C as PlayerController
participant W as PlayerWeapon
participant H as Health (враг)
participant R as XpReward
participant A as PlayerAttributes
participant L as LevelProgression
participant E as PlayerEvolution
P->>C: ЛКМ
C->>W: AttackRequested → TryAttack()
alt Атака разрешена, ближнее оружие
  W->>W: BeginAttackMotion()
  Note over W: На кадре удара, если не прервано
  W->>W: PerformBasicAttack() → ApplyHits()
  Note over W: Допустимая цель, TerrainSight.CanReach
  W->>H: TakeDamage(damage)
  alt Урон не принят
    H-->>W: false
  else Урон принят
    H->>H: Current = max(0, Current - amount)
    H->>H: Damaged, Changed
    alt Current == 0
      H->>H: Die(): IsDead = true
      H->>R: Died → Grant()
      alt GameBootstrap и PlayerAttributes существуют
        R->>A: AddXp(amount)
        alt Герой жив, amount > 0
          A->>L: AddXp(amount)
          loop XP достиг порога очередного уровня
            L->>L: Level++, UnspentPoints++, обновить XP
            L->>A: LeveledUp(level)
            A->>E: LeveledUp → OnLeveledUp(level)
            E->>E: UpdateStage(level), звук/эффект
          end
          L-->>A: Остаток XP сохранён
          A->>A: Changed
        end
        R->>R: DamagePopups.Spawn(+XP)
      end
      Note over H,R: Другие подписчики Died: враг, комната и др.
    else Цель жива
      H->>H: Неуязвимость после урона, если задана
    end
    H-->>W: true
    W->>W: Эффекты попадания
  end
else Атака не разрешена
  Note over C,W: TryAttack возвращает управление
end
```

[Редактируемый исходник](diagrams/03-sequence.mmd).

## 4. Диаграмма активности того же сценария

Начальный/конечный узлы, действия и ромбы условий. Ветвь «не достигнут кадр» означает отмену атаки, а не ожидание следующего Update; активность рассматривает конкретную цель. Для нескольких коллайдеров ApplyHits повторяет проверку, не допуская двойного попадания по одному Health.


```mermaid
flowchart TD
    Start((●)) --> Click[Игрок нажимает ЛКМ]
    Click --> Ready{Атака разрешена?}
    Ready -- Нет --> End((◎))
    Ready -- Да --> Motion[Начать анимацию атаки]
    Motion --> Strike{Кадр удара достигнут без прерывания?}
    Strike -- Нет / отменена --> End
    Strike -- Да --> Target{Допустимая цель в области и достижима?}
    Target -- Нет --> End
    Target -- Да --> Accept{Цель жива, урон положительный, нет защиты?}
    Accept -- Нет --> False[Вернуть false / пропустить цель]
    False --> End
    Accept -- Да --> HP[Уменьшить HP; Damaged и Changed]
    HP --> Dead{HP = 0?}
    Dead -- Нет --> Inv[При необходимости включить таймер защиты]
    Dead -- Да --> Die[IsDead = true; событие Died]
    Die --> Context{GameBootstrap и PlayerAttributes существуют?}
    Context -- Нет --> Other[Продолжить обработку Died]
    Context -- Да --> XP{Герой жив и награда больше нуля?}
    XP -- Нет --> Popup[Показать +XP]
    XP -- Да --> Add[Добавить XP к остатку]
    Add --> Threshold{Достигнут порог XP?}
    Threshold -- Да --> Level[Вычесть порог; уровень +1; очко +1]
    Level --> Evolve[LeveledUp: обновить стадию и эффект]
    Evolve --> Threshold
    Threshold -- Нет --> Changed[Сохранить остаток XP; Changed]
    Changed --> Popup
    Popup --> Other
    Other --> True[Вернуть true; эффекты попадания]
    Inv --> True
    True --> End
```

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

[Обзор](01-architecture.md) · [Оглавление](../README.md)
