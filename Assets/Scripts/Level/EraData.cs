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
        /// <summary>Цвет тайлов стен и пола.</summary>
        public Color wallColor;
    }
}
