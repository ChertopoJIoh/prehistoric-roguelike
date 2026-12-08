using PrehistoricRoguelike.Combat;
using UnityEngine;

namespace PrehistoricRoguelike.Weapons
{
    /// <summary>Параметры оружия: урон, скейлинг от атрибутов, зона удара.
    /// Ассеты можно создавать через Assets → Create → Prehistoric Roguelike → Weapon и класть в Resources/Weapons.</summary>
    [CreateAssetMenu(menuName = "Prehistoric Roguelike/Weapon", fileName = "Weapon")]
    public class WeaponData : ScriptableObject
    {
        [Header("Общее")]
        public string displayName = "Оружие";
        [TextArea] public string description;
        /// <summary>Порядок в списке оружия.</summary>
        public int sortOrder;
        /// <summary>С какой эпохи оружие появляется в списке.</summary>
        [Min(1)] public int unlockEra = 1;

        [Header("Урон")]
        public float baseDamage = 10f;
        public AttributeType primaryAttribute = AttributeType.Strength;
        [Tooltip("Прибавка к урону за 1 очко основного атрибута (0.1 = +10%)")]
        public float primaryScaling = 0.1f;
        public bool hasSecondaryAttribute;
        public AttributeType secondaryAttribute = AttributeType.Agility;
        public float secondaryScaling = 0.05f;

        [Header("Атака")]
        public float attackCooldown = 0.45f;
        public Vector2 hitboxSize = new Vector2(1.6f, 1.2f);
        public float hitboxOffset = 1f;
        public float knockback = 4f;
        /// <summary>Скорость обычного снаряда. Ноль оставляет атаку ближнего боя.</summary>
        [Min(0f)] public float attackProjectileSpeed;
        /// <summary>Дальность обычного снаряда.</summary>
        [Min(0.1f)] public float attackProjectileRange = 7f;
        /// <summary>Радиус обычного снаряда.</summary>
        [Min(0.05f)] public float attackProjectileRadius = 0.13f;
        /// <summary>Спрайт обычного снаряда.</summary>
        public Sprite attackProjectileAppearance;

        [Header("Особая способность")]
        public string abilityName;
        public float abilityCooldown = 5f;
        public AbilityKind ability;
        /// <summary>Вариант способности после первой эволюции.</summary>
        public AbilityKind hunterAbility;
        public string hunterAbilityName;
        /// <summary>Вариант способности после второй эволюции.</summary>
        public AbilityKind shamanAbility;
        public string shamanAbilityName;
        public float abilityDamage = 10f;
        public float intelligenceScaling = 0.1f;
        public Vector2 abilityArea = new Vector2(3f, 2f);
        public float stunDuration = 1f;
        public float dashDistance = 3f;
        public float projectileSpeed = 10f;
        public float projectileRadius = 0.25f;
        public float projectileRange = 10f;
        /// <summary>Спрайт снаряда особой способности.</summary>
        public Sprite abilityProjectileAppearance;

        [Header("Вид")]
        public Color color = Color.white;
        /// <summary>Спрайт оружия в руке игрока.</summary>
        public Sprite appearance;

        internal AbilityKind AbilityForStage(int stage)
        {
            if (stage >= 2 && shamanAbility != AbilityKind.None)
                return shamanAbility;
            if (stage >= 1 && hunterAbility != AbilityKind.None)
                return hunterAbility;
            return ability;
        }

        internal string AbilityNameForStage(int stage)
        {
            if (stage >= 2 && shamanAbility != AbilityKind.None)
                return shamanAbilityName;
            if (stage >= 1 && hunterAbility != AbilityKind.None)
                return hunterAbilityName;
            return abilityName;
        }

        /// <summary>Строка вида «Сила 10%, Ловкость 3%» для интерфейса.</summary>
        public string ScalingText()
        {
            string text = $"{AttributeInfo.Name(primaryAttribute)} {primaryScaling * 100f:0}%";
            if (hasSecondaryAttribute)
                text += $", {AttributeInfo.Name(secondaryAttribute)} {secondaryScaling * 100f:0}%";
            return text;
        }
    }
}
