using System.Collections.Generic;
using NUnit.Framework;
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Player;

namespace PrehistoricRoguelike.Tests
{
    public sealed class LevelProgressionTests
    {
        [Test]
        public void ExcessExperienceCrossesMultipleThresholds()
        {
            var progress = new LevelProgression();
            var reached = new List<int>();
            progress.LeveledUp += reached.Add;
            progress.AddXp(126);

            Assert.That(progress.Level, Is.EqualTo(3));
            Assert.That(progress.Xp, Is.EqualTo(1));
            Assert.That(progress.UnspentPoints, Is.EqualTo(2));
            Assert.That(reached, Is.EqualTo(new[] { 2, 3 }));
        }

        [Test]
        public void PointCanOnlyBeSpentOnceAndOnValidAttribute()
        {
            var progress = new LevelProgression();
            progress.AddXp(50);

            Assert.That(progress.TrySpendPoint((AttributeType)99), Is.False);
            Assert.That(progress.TrySpendPoint(AttributeType.Agility), Is.True);
            Assert.That(progress.TrySpendPoint(AttributeType.Strength), Is.False);
            Assert.That(progress.Get(AttributeType.Agility), Is.EqualTo(1));
            Assert.That(progress.UnspentPoints, Is.Zero);
        }

        [Test]
        public void EquipmentAndAttributesShareTheSamePointBudget()
        {
            var progress = new LevelProgression();
            progress.AddXp(125);

            Assert.That(progress.TrySpendPoint(AttributeType.Strength), Is.True);
            Assert.That(progress.TrySpendUpgradePoint(), Is.True);
            Assert.That(progress.TrySpendUpgradePoint(), Is.False);
            Assert.That(progress.UnspentPoints, Is.Zero);
            Assert.That(progress.Get(AttributeType.Strength), Is.EqualTo(1));
        }

        [Test]
        public void NewProgressionStartsAtLevelOne()
        {
            var oldRun = new LevelProgression();
            oldRun.AddXp(70);
            oldRun.TrySpendPoint(AttributeType.Strength);

            var newRun = new LevelProgression();
            newRun.AddXp(-5);
            Assert.That(newRun.Level, Is.EqualTo(1));
            Assert.That(newRun.Xp, Is.Zero);
            Assert.That(newRun.UnspentPoints, Is.Zero);
            Assert.That(newRun.Get(AttributeType.Strength), Is.Zero);
        }
    }
}
