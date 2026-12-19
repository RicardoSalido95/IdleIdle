using IdleIdle.Core.Attributes;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Hero
{
    /// <summary>Pontos de atributo pela API pública da simulação (o que a UI usa).</summary>
    public sealed class HeroAttributesTests
    {
        private const float Tolerance = 0.0001f;
        private const uint Seed = 1;

        private static GameSimulation AtLevel(int level, int[] points = null)
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(level, 1, 0d, points));
            return simulation;
        }

        [Test]
        public void NewHero_HasNoPoints()
        {
            var simulation = AtLevel(1);
            Assert.That(simulation.HeroProgression.AvailableAttributePoints, Is.EqualTo(0));
            Assert.That(simulation.TrySpendAttributePoint(HeroAttribute.Strength), Is.False);
        }

        [Test]
        public void SpendStrength_RaisesAttackAndUsesPoint()
        {
            var simulation = AtLevel(3); // 2 níveis × 2 pontos = 4
            float attackBefore = simulation.World.Hero.Stats.Attack;
            int changes = 0;
            simulation.Events.AttributesChanged += () => changes++;

            Assert.That(simulation.TrySpendAttributePoint(HeroAttribute.Strength), Is.True);

            Assert.That(simulation.World.Hero.Stats.Attack, Is.EqualTo(attackBefore + 5f).Within(Tolerance));
            Assert.That(simulation.HeroProgression.AvailableAttributePoints, Is.EqualTo(3));
            Assert.That(simulation.World.Hero.Attributes.Get(HeroAttribute.Strength), Is.EqualTo(1));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void SpendVitality_AlsoHealsByTheGain()
        {
            var simulation = AtLevel(2);
            var hero = simulation.World.Hero;
            hero.Health = 50f;

            simulation.TrySpendAttributePoint(HeroAttribute.Vitality);

            Assert.That(hero.Health, Is.EqualTo(60f).Within(Tolerance));
        }

        [Test]
        public void Spend_StopsWhenPointsRunOut()
        {
            var simulation = AtLevel(2); // 2 pontos
            Assert.That(simulation.TrySpendAttributePoint(HeroAttribute.Defense), Is.True);
            Assert.That(simulation.TrySpendAttributePoint(HeroAttribute.Defense), Is.True);
            Assert.That(simulation.TrySpendAttributePoint(HeroAttribute.Defense), Is.False);
            Assert.That(simulation.World.Hero.Stats.Defense, Is.EqualTo(6f).Within(Tolerance));
        }

        [Test]
        public void LevelUp_GivesMorePoints()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(1, 1, 100d));

            simulation.TryLevelUpHero();

            Assert.That(simulation.HeroProgression.AvailableAttributePoints, Is.EqualTo(2));
        }

        [Test]
        public void Restore_KeepsPointsAndSnapshotReturnsThem()
        {
            var simulation = AtLevel(3, new[] { 1, 2, 0, 1 });

            Assert.That(simulation.HeroProgression.AvailableAttributePoints, Is.EqualTo(0));
            Assert.That(simulation.CreateSnapshot().AttributePoints, Is.EqualTo(new[] { 1, 2, 0, 1 }));
        }

        [Test]
        public void Restore_MorePointsThanLevelAllows_RefundsEverything()
        {
            var simulation = AtLevel(2, new[] { 5, 5, 5, 5 }); // nível 2 dá só 2 pontos

            Assert.That(simulation.World.Hero.Attributes.TotalSpent, Is.EqualTo(0));
            Assert.That(simulation.HeroProgression.AvailableAttributePoints, Is.EqualTo(2));
        }
    }
}
