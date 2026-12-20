using IdleIdle.Core.Attributes;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Passives
{
    /// <summary>Compra das passivas: trancadas até o nível, teto de pontos e saves antigos.</summary>
    public sealed class PassivePurchaseTests
    {
        private static GameSimulation Create(double gold)
        {
            var simulation = new GameSimulation(TestConfigs.Game(passives: TestConfigs.Passives()), 11);
            simulation.World.Wallet.Add(gold);
            return simulation;
        }

        [Test]
        public void Locked_BelowUnlockLevel_CannotBuy()
        {
            GameSimulation simulation = Create(1e6d);

            Assert.That(simulation.HeroProgression.IsUnlocked(HeroAttribute.MultiShot), Is.False);
            Assert.That(simulation.HeroProgression.CanBuyAttribute(HeroAttribute.MultiShot), Is.False);
            Assert.That(simulation.TryBuyAttributePoints(HeroAttribute.MultiShot, 1), Is.EqualTo(0));
            Assert.That(simulation.HeroProgression.UnlockLevel(HeroAttribute.MultiShot), Is.EqualTo(2));
        }

        [Test]
        public void Unlocked_BuysAndStopsAtMaxRank()
        {
            GameSimulation simulation = Create(1e6d);
            simulation.HeroProgression.SetLevel(2);

            int bought = simulation.TryBuyAttributePoints(HeroAttribute.MultiShot, AttributeSpendAmounts.All);

            Assert.That(bought, Is.EqualTo(4), "teto de 4 pontos");
            Assert.That(simulation.HeroProgression.IsMaxed(HeroAttribute.MultiShot), Is.True);
            Assert.That(simulation.TryBuyAttributePoints(HeroAttribute.MultiShot, 1), Is.EqualTo(0));
            // Preço 10 dobrando: 10 + 20 + 40 + 80.
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(1e6d - 150d).Within(0.001d));
        }

        [Test]
        public void CommonAttributes_StayUnlockedAndUncapped()
        {
            GameSimulation simulation = Create(1e6d);

            Assert.That(simulation.HeroProgression.IsUnlocked(HeroAttribute.Strength), Is.True);
            Assert.That(simulation.HeroProgression.IsMaxed(HeroAttribute.Strength), Is.False);
            Assert.That(simulation.TryBuyAttributePoints(HeroAttribute.Strength, 10), Is.EqualTo(10));
        }

        [Test]
        public void WithoutPassiveConfig_PassivesDoNotExist()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), 11);
            simulation.World.Wallet.Add(1e6d);
            simulation.HeroProgression.SetLevel(99);

            Assert.That(simulation.TryBuyAttributePoints(HeroAttribute.Ricochet, 1), Is.EqualTo(0));
        }

        [Test]
        public void OldSave_WithoutPassives_LoadsWithZeroRanks()
        {
            GameSimulation simulation = Create(0d);
            var oldPoints = new[] { 1, 2, 3, 4, 5, 6, 7, 8 }; // save de antes das passivas: 8 atributos

            simulation.HeroProgression.RestoreAttributes(oldPoints);

            Assert.That(simulation.World.Hero.Attributes.Get(HeroAttribute.Greed), Is.EqualTo(8));
            Assert.That(simulation.World.Hero.Attributes.Get(HeroAttribute.MultiShot), Is.EqualTo(0));
            Assert.That(simulation.World.Hero.Attributes.Get(HeroAttribute.Ricochet), Is.EqualTo(0));
        }
    }
}
