using UnityEngine;

namespace PrehistoricRoguelike.Enemies
{
    /// <summary>Параметры движения, атаки и награды противника.</summary>
    [CreateAssetMenu(menuName = "Prehistoric Roguelike/Enemy")]
    public class EnemyData : ScriptableObject
    {
        /// <summary>Название противника.</summary>
        public string displayName;
        /// <summary>Максимальное здоровье.</summary>
        public int maxHealth = 40;
        /// <summary>Опыт за победу.</summary>
        public int xp = 25;
        /// <summary>Скорость преследования.</summary>
        public float speed = 3f;
        /// <summary>Дистанция обнаружения игрока.</summary>
        public float detectionRange = 7f;
        /// <summary>Дальность начала и попадания атаки.</summary>
        public float attackRange = 1.3f;
        /// <summary>Длительность предупреждения перед атакой.</summary>
        public float attackWindup = 0.45f;
        /// <summary>Интервал между атаками.</summary>
        public float attackCooldown = 1.1f;
        /// <summary>Базовый урон атаки.</summary>
        public int damage = 10;
        /// <summary>Скорость снаряда. Ноль задаёт ближний бой.</summary>
        public float projectileSpeed;
        /// <summary>Радиус снаряда.</summary>
        public float projectileRadius = 0.18f;
        /// <summary>Размер коллайдера и спрайта.</summary>
        public Vector2 size = new Vector2(0.85f, 1.35f);
        /// <summary>Основной цвет спрайта.</summary>
        public Color color = Color.red;
        /// <summary>Спрайт противника.</summary>
        public Sprite appearance;
    }
}
