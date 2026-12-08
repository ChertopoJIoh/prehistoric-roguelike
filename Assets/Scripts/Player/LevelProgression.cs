using System;
using PrehistoricRoguelike.Combat;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Опыт, уровни и распределение очков в пределах забега.</summary>
    public sealed class LevelProgression : IAttributeSource
    {
        private int strength;
        private int agility;
        private int intelligence;

        /// <summary>Текущий уровень.</summary>
        public int Level { get; private set; } = 1;
        /// <summary>Опыт на текущем уровне.</summary>
        public int Xp { get; private set; }
        /// <summary>Очки для распределения.</summary>
        public int UnspentPoints { get; private set; }
        /// <summary>Порог перехода на следующий уровень.</summary>
        public int XpToNextLevel => XpForLevel(Level);
        /// <summary>Событие каждого достигнутого уровня.</summary>
        public event Action<int> LeveledUp;

        /// <summary>Опыт, необходимый для перехода с указанного уровня.</summary>
        public static int XpForLevel(int level) => 50 + 25 * (Math.Max(1, level) - 1);

        /// <inheritdoc />
        public int Get(AttributeType type) => type switch
        {
            AttributeType.Strength => strength,
            AttributeType.Agility => agility,
            AttributeType.Intelligence => intelligence,
            _ => 0
        };

        /// <summary>Добавляет опыт, сохраняя остаток после повышения уровня.</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0)
                return;

            long available = (long)Xp + amount;
            while (available >= XpToNextLevel)
            {
                available -= XpToNextLevel;
                Level++;
                UnspentPoints++;
                Xp = (int)Math.Min(int.MaxValue, available);
                LeveledUp?.Invoke(Level);
            }
            Xp = (int)available;
        }

        /// <summary>Тратит одно свободное очко на улучшение экипировки.</summary>
        public bool TrySpendUpgradePoint()
        {
            if (UnspentPoints <= 0)
                return false;

            UnspentPoints--;
            return true;
        }

        /// <summary>Тратит одно очко на допустимый атрибут.</summary>
        public bool TrySpendPoint(AttributeType type)
        {
            if (UnspentPoints <= 0)
                return false;

            switch (type)
            {
                case AttributeType.Strength: strength++; break;
                case AttributeType.Agility: agility++; break;
                case AttributeType.Intelligence: intelligence++; break;
                default: return false;
            }
            UnspentPoints--;
            return true;
        }
    }
}
