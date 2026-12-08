using PrehistoricRoguelike.Enemies;
using UnityEngine;

namespace PrehistoricRoguelike.Level
{
    /// <summary>Комнаты и противники одной эпохи.</summary>
    [CreateAssetMenu(menuName = "Prehistoric Roguelike/Era")]
    public sealed class EraData : ScriptableObject
    {
        /// <summary>Название эпохи в интерфейсе.</summary>
        public string displayName;
        /// <summary>Шаблон первой комнаты с точкой P.</summary>
        public TextAsset startRoom;
        /// <summary>Шаблоны для случайного выбора боевых комнат.</summary>
        public TextAsset[] combatRooms;
        /// <summary>Шаблон последней комнаты с точками B и X.</summary>
        public TextAsset bossRoom;
        /// <summary>Типы противников в порядке назначения точкам E.</summary>
        public EnemyData[] enemies;
        /// <summary>Параметры босса эпохи.</summary>
        public BossData boss;
        /// <summary>Число боевых комнат между стартом и боссом.</summary>
        [Min(1)] public int combatRoomCount = 3;
        /// <summary>Прибавка к базовому здоровью за каждую предыдущую боевую комнату.</summary>
        [Min(0f)] public float enemyHealthStep = 0.12f;
        /// <summary>Прибавка к базовому урону за каждую предыдущую боевую комнату.</summary>
        [Min(0f)] public float enemyDamageStep = 0.08f;
        /// <summary>Прибавка к опыту за врага за каждую предыдущую боевую комнату.</summary>
        [Min(0f)] public float enemyXpStep = 0.45f;
        /// <summary>Сколько здоровья восстанавливает один гриб.</summary>
        [Min(1)] public int mushroomHealing = 25;
        /// <summary>Цвет тайлов стен и пола.</summary>
        public Color wallColor;
    }
}
