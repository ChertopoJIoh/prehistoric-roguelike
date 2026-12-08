using UnityEngine;

namespace PrehistoricRoguelike.Enemies
{
    /// <summary>Настройки босса и усиления после потери здоровья.</summary>
    [CreateAssetMenu(menuName = "Prehistoric Roguelike/Boss")]
    public sealed class BossData : EnemyData
    {
        /// <summary>Доля здоровья, при которой начинается усиленная фаза.</summary>
        [Range(0f, 1f)] public float enragedThreshold = 0.5f;
        /// <summary>Множитель скорости движения во второй фазе.</summary>
        public float enragedSpeed = 1.35f;
        /// <summary>Множитель урона во второй фазе.</summary>
        public float enragedDamage = 1.4f;
        /// <summary>Множитель интервала атак во второй фазе.</summary>
        public float enragedInterval = 0.65f;
        /// <summary>Дальность, с которой босс может начать рывок.</summary>
        [Min(0f)] public float chargeRange = 7f;
        /// <summary>Скорость рывка.</summary>
        [Min(0f)] public float chargeSpeed = 11f;
        /// <summary>Длительность рывка после предупреждения.</summary>
        [Min(0f)] public float chargeDuration = 0.5f;
        /// <summary>Высота, выше которой прыжок позволяет избежать удара босса.</summary>
        [Min(0f)] public float attackHeight = 1.15f;
    }
}
