using UnityEngine;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Базовые параметры персонажа. Ассет можно создать через Assets → Create → Prehistoric Roguelike → Player Stats
    /// и положить в папку Resources с именем PlayerStats; иначе используются значения по умолчанию.</summary>
    [CreateAssetMenu(menuName = "Prehistoric Roguelike/Player Stats", fileName = "PlayerStats")]
    public class PlayerStats : ScriptableObject
    {
        [Header("Движение")]
        public float moveSpeed = 7f;
        public float groundAcceleration = 70f;
        public float airAcceleration = 40f;

        [Header("Прыжок")]
        public float jumpVelocity = 14f;
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.45f;
        public float coyoteTime = 0.1f;
        public float jumpBufferTime = 0.12f;
        public float gravityScale = 3.5f;
        public float fallGravityMultiplier = 1.4f;
        public float maxFallSpeed = 22f;

        [Header("Перекат")]
        public float rollSpeed = 15f;
        public float rollDuration = 0.28f;
        public float rollCooldown = 0.6f;

        [Header("Здоровье")]
        public int maxHealth = 100;
        public float hurtInvulnerability = 0.6f;

        /// <summary>Загружает ассет Resources/PlayerStats или создает параметры по умолчанию.</summary>
        public static PlayerStats LoadOrDefault()
        {
            PlayerStats stats = Resources.Load<PlayerStats>("PlayerStats");
            return stats != null ? stats : CreateInstance<PlayerStats>();
        }
    }
}
