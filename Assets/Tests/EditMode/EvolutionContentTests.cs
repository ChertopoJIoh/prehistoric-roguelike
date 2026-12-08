using System.Linq;
using NUnit.Framework;
using PrehistoricRoguelike.Level;
using PrehistoricRoguelike.Weapons;
using UnityEngine;

namespace PrehistoricRoguelike.Tests
{
    public sealed class EvolutionContentTests
    {
        [Test]
        public void EveryWeaponChangesAbilityAtBothEvolutions()
        {
            WeaponData[] weapons = Resources.LoadAll<WeaponData>("Weapons");
            Assert.That(weapons, Is.Not.Empty);
            foreach (WeaponData weapon in weapons)
            {
                var abilities = new[] { weapon.ability, weapon.hunterAbility, weapon.shamanAbility };
                Assert.That(abilities.All(ability => ability != AbilityKind.None), Is.True, weapon.name);
                Assert.That(abilities.Distinct().Count(), Is.EqualTo(3), weapon.name);
                Assert.That(weapon.hunterAbilityName, Is.Not.Empty, weapon.name);
                Assert.That(weapon.shamanAbilityName, Is.Not.Empty, weapon.name);
            }

            var hammer = Resources.Load<WeaponData>("Weapons/StormBreaker");
            Assert.That(hammer, Is.Not.Null);
            Assert.That(hammer.ability, Is.EqualTo(AbilityKind.LightningZone));
            Assert.That(hammer.hunterAbility, Is.EqualTo(AbilityKind.LightningSweep));
            Assert.That(hammer.shamanAbility, Is.EqualTo(AbilityKind.Thunderstorm));
        }

        [Test]
        public void WeaponsHaveDifferentMovesAtEachStage()
        {
            WeaponData[] weapons = Resources.LoadAll<WeaponData>("Weapons");
            Assert.That(weapons, Is.Not.Empty);
            Assert.That(weapons.Select(weapon => weapon.ability).Distinct().Count(), Is.EqualTo(weapons.Length));
            Assert.That(weapons.Select(weapon => weapon.hunterAbility).Distinct().Count(), Is.EqualTo(weapons.Length));
            Assert.That(weapons.Select(weapon => weapon.shamanAbility).Distinct().Count(), Is.EqualTo(weapons.Length));
        }

        [Test]
        public void EveryEraHasItsOwnFullSkinForEachStage()
        {
            RunData run = Resources.Load<RunData>("Run");
            Assert.That(run, Is.Not.Null);
            Assert.That(run.eras, Is.Not.Empty);
            foreach (EraData era in run.eras)
            {
                Assert.That(era.playerSkins, Has.Length.EqualTo(3), era.name);
                Assert.That(era.playerSkins.All(skin => skin != null), Is.True, era.name);
            }
            Assert.That(run.eras.SelectMany(era => era.playerSkins).Distinct().Count(),
                Is.EqualTo(run.eras.Length * 3));
        }
    }
}
