using System;
using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    /// <summary>Здоровье персонажа или врага: урон, лечение, смерть, временная неуязвимость.</summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 100;

        private float invulnerableTimer;
        private int invulnerableLocks;

        /// <summary>Максимальное здоровье.</summary>
        public int Max => maxHealth;
        /// <summary>Текущее здоровье.</summary>
        public int Current { get; private set; }
        /// <summary>Мертв ли объект.</summary>
        public bool IsDead { get; private set; }
        /// <summary>Неуязвим ли объект сейчас (после удара или во время переката).</summary>
        public bool IsInvulnerable => invulnerableTimer > 0f || invulnerableLocks > 0;
        /// <summary>Сколько секунд длится неуязвимость после получения урона.</summary>
        public float HurtInvulnerability { get; set; }

        /// <summary>Получен урон (величина урона).</summary>
        public event Action<int> Damaged;
        /// <summary>Здоровье изменилось (текущее, максимальное).</summary>
        public event Action<int, int> Changed;
        /// <summary>Объект погиб.</summary>
        public event Action Died;

        private void Awake()
        {
            Current = maxHealth;
        }

        private void Update()
        {
            if (invulnerableTimer > 0f)
                invulnerableTimer -= Time.deltaTime;
        }

        /// <summary>Задает максимальное здоровье; при fill = true восполняет его полностью.</summary>
        public void SetMax(int value, bool fill)
        {
            maxHealth = Mathf.Max(1, value);
            Current = fill ? maxHealth : Mathf.Min(Current, maxHealth);
            Changed?.Invoke(Current, maxHealth);
        }

        /// <summary>Наносит урон. Возвращает true, если урон прошел.</summary>
        public bool TakeDamage(int amount)
        {
            if (IsDead || amount <= 0 || IsInvulnerable)
                return false;

            Current = Mathf.Max(0, Current - amount);
            Damaged?.Invoke(amount);
            Changed?.Invoke(Current, maxHealth);

            if (Current == 0)
                Die();
            else if (HurtInvulnerability > 0f)
                invulnerableTimer = HurtInvulnerability;

            return true;
        }

        /// <summary>Восстанавливает здоровье.</summary>
        public void Heal(int amount)
        {
            if (IsDead || amount <= 0)
                return;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke(Current, maxHealth);
        }

        /// <summary>Мгновенная смерть, игнорирует неуязвимость (например, падение в пропасть).</summary>
        public void Kill()
        {
            if (IsDead)
                return;
            Current = 0;
            Changed?.Invoke(Current, maxHealth);
            Die();
        }

        /// <summary>Возрождает объект с полным здоровьем.</summary>
        public void Revive()
        {
            IsDead = false;
            invulnerableTimer = 0f;
            Current = maxHealth;
            Changed?.Invoke(Current, maxHealth);
        }

        /// <summary>Включает неуязвимость до вызова <see cref="PopInvulnerable"/>.</summary>
        public void PushInvulnerable() => invulnerableLocks++;

        /// <summary>Даёт временную неуязвимость, не сокращая уже действующую защиту.</summary>
        public void GrantInvulnerability(float seconds) => invulnerableTimer = Mathf.Max(invulnerableTimer, seconds);

        /// <summary>Снимает неуязвимость, включенную <see cref="PushInvulnerable"/>.</summary>
        public void PopInvulnerable() => invulnerableLocks = Mathf.Max(0, invulnerableLocks - 1);

        private void Die()
        {
            IsDead = true;
            Died?.Invoke();
        }
    }
}
