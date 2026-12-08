using System;
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Уровень, опыт и атрибуты персонажа (сила, ловкость, интеллект) и их влияние на параметры.</summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAttributes : MonoBehaviour, IAttributeSource
    {
        /// <summary>Здоровье за 1 очко силы.</summary>
        public const int HealthPerStrength = 10;
        /// <summary>Скорость атаки за 1 очко ловкости.</summary>
        public const float AttackSpeedPerAgility = 0.05f;
        /// <summary>Скорость переката за 1 очко ловкости.</summary>
        public const float RollSpeedPerAgility = 0.03f;
        /// <summary>Ускорение перезарядки способностей за 1 очко интеллекта.</summary>
        public const float CooldownPerIntelligence = 0.05f;

        private readonly LevelProgression progression = new LevelProgression();
        private PlayerController controller;
        private Health health;

        /// <summary>Текущий уровень.</summary>
        public int Level => progression.Level;
        /// <summary>Опыт, набранный на текущем уровне.</summary>
        public int Xp => progression.Xp;
        /// <summary>Нераспределенные очки атрибутов.</summary>
        public int UnspentPoints => progression.UnspentPoints;
        /// <summary>Опыт, нужный для следующего уровня.</summary>
        public int XpToNextLevel => progression.XpToNextLevel;
        /// <summary>Множитель скорости атаки.</summary>
        public float AttackSpeedMultiplier => 1f + AttackSpeedPerAgility * Get(AttributeType.Agility);
        /// <summary>Множитель времени перезарядки способностей (меньше 1 — быстрее).</summary>
        public float AbilityCooldownMultiplier => 1f / (1f + CooldownPerIntelligence * Get(AttributeType.Intelligence));

        /// <summary>Персонаж получил уровень (новый уровень).</summary>
        public event Action<int> LeveledUp;
        /// <summary>Изменились опыт, уровень или атрибуты.</summary>
        public event Action Changed;

        /// <summary>Опыт, нужный чтобы перейти с уровня level на следующий.</summary>
        public static int XpForLevel(int level) => LevelProgression.XpForLevel(level);

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            progression.LeveledUp += level => LeveledUp?.Invoke(level);
        }

        /// <inheritdoc />
        public int Get(AttributeType type) => progression.Get(type);

        /// <summary>Начисляет опыт; при достижении порога повышает уровень и дает очко атрибута.</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0 || health.IsDead)
                return;

            progression.AddXp(amount);
            Changed?.Invoke();
        }

        /// <summary>Тратит очко на атрибут. Возвращает false, если очков нет.</summary>
        public bool TrySpendPoint(AttributeType type)
        {
            if (!progression.TrySpendPoint(type))
                return false;

            ApplyDerivedStats();
            Changed?.Invoke();
            return true;
        }

        internal bool TrySpendUpgradePoint()
        {
            if (health.IsDead || !progression.TrySpendUpgradePoint())
                return false;

            Changed?.Invoke();
            return true;
        }

        private void ApplyDerivedStats()
        {
            int newMax = controller.Stats.maxHealth + HealthPerStrength * Get(AttributeType.Strength);
            int gained = newMax - health.Max;
            health.SetMax(newMax, false);
            if (gained > 0)
                health.Heal(gained);

            controller.RollSpeedMultiplier = 1f + RollSpeedPerAgility * Get(AttributeType.Agility);
        }
    }
}
