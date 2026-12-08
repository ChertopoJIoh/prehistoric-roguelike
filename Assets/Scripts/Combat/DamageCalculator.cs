using PrehistoricRoguelike.Weapons;
using UnityEngine;

namespace PrehistoricRoguelike.Combat
{
    /// <summary>Расчет урона оружия от атрибутов: damage = base * (1 + k1 * attr1 + k2 * attr2).</summary>
    public static class DamageCalculator
    {
        /// <summary>Урон по формуле, округленный до целого, не меньше 1.</summary>
        public static int Compute(float baseDamage, float primaryScaling, int primaryValue, float secondaryScaling, int secondaryValue)
        {
            float value = baseDamage * (1f + primaryScaling * primaryValue + secondaryScaling * secondaryValue);
            return Mathf.Max(1, Mathf.RoundToInt(value));
        }

        /// <summary>Урон оружия с учетом атрибутов персонажа.</summary>
        public static int Compute(WeaponData weapon, IAttributeSource attributes, float damageMultiplier = 1f)
        {
            int primary = attributes.Get(weapon.primaryAttribute);
            int secondary = weapon.hasSecondaryAttribute ? attributes.Get(weapon.secondaryAttribute) : 0;
            float secondaryScaling = weapon.hasSecondaryAttribute ? weapon.secondaryScaling : 0f;
            return Compute(weapon.baseDamage * damageMultiplier, weapon.primaryScaling, primary, secondaryScaling, secondary);
        }
    }
}
