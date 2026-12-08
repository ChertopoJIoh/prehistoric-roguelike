using NUnit.Framework;
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Player;
using PrehistoricRoguelike.Weapons;
using UnityEngine;

namespace PrehistoricRoguelike.Tests
{
    public sealed class DamageCalculatorTests
    {
        [TestCase(10f, 0.2f, 3, 0.1f, 2, 18)]
        [TestCase(10f, 0.2f, 0, 0.1f, 0, 10)]
        [TestCase(11f, 0.05f, 1, 0f, 0, 12)]
        [TestCase(0f, 0f, 0, 0f, 0, 1)]
        public void ScalingRoundsAndClamps(float baseDamage, float first, int firstValue,
            float second, int secondValue, int expected)
        {
            Assert.That(DamageCalculator.Compute(baseDamage, first, firstValue, second, secondValue),
                Is.EqualTo(expected));
        }

        [Test]
        public void WeaponSelectsAttributesAndIgnoresDisabledSecondary()
        {
            var stats = new LevelProgression();
            stats.AddXp(125);
            stats.TrySpendPoint(AttributeType.Agility);
            stats.TrySpendPoint(AttributeType.Strength);
            var weapon = ScriptableObject.CreateInstance<WeaponData>();
            try
            {
                weapon.baseDamage = 10;
                weapon.primaryAttribute = AttributeType.Agility;
                weapon.primaryScaling = 0.2f;
                weapon.secondaryAttribute = AttributeType.Strength;
                weapon.secondaryScaling = 0.3f;
                Assert.That(DamageCalculator.Compute(weapon, stats), Is.EqualTo(12));
                weapon.hasSecondaryAttribute = true;
                Assert.That(DamageCalculator.Compute(weapon, stats), Is.EqualTo(15));
                Assert.That(DamageCalculator.Compute(weapon, stats, 1.18f), Is.EqualTo(18));
            }
            finally
            {
                Object.DestroyImmediate(weapon);
            }
        }
    }
}
