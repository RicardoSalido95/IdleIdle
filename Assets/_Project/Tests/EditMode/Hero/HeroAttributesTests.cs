using IdleIdle.Core.Attributes;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Hero
{
    /// <summary>Compra de pontos de atributo com ouro, pela API pública da simulação (o que a UI usa).</summary>
    public sealed class HeroAttributesTests
    {
        private const float Tolerance = 0.0001f;
        private const double GoldTolerance = 1e-6;
        private const uint Seed = 1;

        private static GameSimulation WithGold(double gold, int level = 1, int[] points = null)
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(level, 1, gold, points));
            return simulation;
        }

        [Test]
        public void WithoutGold_BuysNothing()
        {
            var simulation = WithGold(9d); // o primeiro ponto custa 10
            int changes = 0;
            simulation.Events.AttributesChanged += () => changes++;

            Assert.That(simulation.TryBuyAttributePoints(HeroAttribute.Strength, 1), Is.EqualTo(0));
            Assert.That(simulation.HeroProgression.CanBuyAttribute(HeroAttribute.Strength), Is.False);
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(9d).Within(GoldTolerance));
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void BuyOne_SpendsGoldAndRaisesAttack()
        {
            var simulation = WithGold(25d);
            float attackBefore = simulation.World.Hero.Stats.Attack;
            int changes = 0;
            simulation.Events.AttributesChanged += () => changes++;

            Assert.That(simulation.TryBuyAttributePoints(HeroAttribute.Strength, 1), Is.EqualTo(1));

            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(15d).Within(GoldTolerance));
            Assert.That(simulation.World.Hero.Stats.Attack, Is.EqualTo(attackBefore + 5f).Within(Tolerance));
            Assert.That(simulation.World.Hero.Attributes.Get(HeroAttribute.Strength), Is.EqualTo(1));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void PriceGrowsPerAttribute_NotShared()
        {
            var simulation = WithGold(1000d, points: new[] { 3, 0, 0, 0 }); // Força já tem 3 pontos

            // Próximo ponto de Força custa 80 (10 × 2³); o primeiro de Vida continua 10.
            Assert.That(simulation.HeroProgression.PurchaseCost(HeroAttribute.Strength, 1, out _), Is.EqualTo(80d).Within(GoldTolerance));
            Assert.That(simulation.HeroProgression.PurchaseCost(HeroAttribute.Vitality, 1, out _), Is.EqualTo(10d).Within(GoldTolerance));
        }

        [Test]
        public void BuyTen_PaysTheWholeBatchAtOnce()
        {
            var simulation = WithGold(1000d);
            int changes = 0;
            simulation.Events.AttributesChanged += () => changes++;

            int bought = simulation.TryBuyAttributePoints(HeroAttribute.Defense, 10); // preço fixo 10

            Assert.That(bought, Is.EqualTo(10));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(900d).Within(GoldTolerance));
            Assert.That(simulation.World.Hero.Stats.Defense, Is.EqualTo(10 * 3f).Within(Tolerance));
            Assert.That(changes, Is.EqualTo(1)); // um evento para o lote, não um por ponto
        }

        [Test]
        public void BuyMoreThanAffordable_BuysWhatGoldPays()
        {
            var simulation = WithGold(75d); // 10 + 20 + 40 = 70 paga 3 pontos de Força

            int bought = simulation.TryBuyAttributePoints(HeroAttribute.Strength, 100);

            Assert.That(bought, Is.EqualTo(3));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(5d).Within(GoldTolerance));
        }

        [Test]
        public void BuyMax_SpendsAsMuchAsPossible()
        {
            var simulation = WithGold(150d); // 10+20+40+80 = 150: exatamente 4

            int bought = simulation.TryBuyAttributePoints(HeroAttribute.Vitality, AttributeSpendAmounts.All);

            Assert.That(bought, Is.EqualTo(4));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(0d).Within(GoldTolerance));
            Assert.That(simulation.World.Hero.Attributes.Get(HeroAttribute.Vitality), Is.EqualTo(4));
        }

        [Test]
        public void PurchaseCost_ReportsCountAndPrice()
        {
            var simulation = WithGold(75d);
            var progression = simulation.HeroProgression;

            Assert.That(progression.PurchaseCost(HeroAttribute.Strength, AttributeSpendAmounts.All, out int max), Is.EqualTo(70d).Within(GoldTolerance));
            Assert.That(max, Is.EqualTo(3));

            // Sem ouro para o lote inteiro de 10: mostra o que dá para comprar (3) e o preço disso.
            Assert.That(progression.PurchaseCost(HeroAttribute.Strength, 10, out int ten), Is.EqualTo(70d).Within(GoldTolerance));
            Assert.That(ten, Is.EqualTo(3));
        }

        [Test]
        public void PurchaseCost_WithoutGold_ShowsPriceOfRequest()
        {
            var progression = WithGold(0d).HeroProgression;

            Assert.That(progression.PurchaseCost(HeroAttribute.Strength, 1, out int one), Is.EqualTo(10d).Within(GoldTolerance));
            Assert.That(one, Is.EqualTo(0));
            Assert.That(progression.PurchaseCost(HeroAttribute.Strength, 3, out _), Is.EqualTo(70d).Within(GoldTolerance));
            Assert.That(progression.PurchaseCost(HeroAttribute.Strength, AttributeSpendAmounts.All, out _), Is.EqualTo(10d).Within(GoldTolerance));
        }

        [Test]
        public void BuyVitality_AlsoHealsByTheGain()
        {
            var simulation = WithGold(10d);
            var hero = simulation.World.Hero;
            hero.Health = 50f;

            simulation.TryBuyAttributePoints(HeroAttribute.Vitality, 1);

            Assert.That(hero.Health, Is.EqualTo(60f).Within(Tolerance));
        }

        [Test]
        public void PointsAreNotLimitedByLevel()
        {
            var simulation = WithGold(1000d, level: 1);

            Assert.That(simulation.TryBuyAttributePoints(HeroAttribute.Defense, 50), Is.EqualTo(50));
        }

        [Test]
        public void LevelBonusAppliesOnTopOfPoints()
        {
            // Nível 3 = +20%: 10 × 1,5² × 1,2 = 27 (cada ponto de Força multiplica o ataque por 1,5).
            var simulation = WithGold(0d, level: 3, points: new[] { 2, 0, 0, 0 });

            Assert.That(simulation.World.Hero.Stats.Attack, Is.EqualTo(27f).Within(Tolerance));
        }

        [Test]
        public void Restore_KeepsPointsAndSnapshotReturnsThem()
        {
            var simulation = WithGold(0d, level: 2, points: new[] { 5, 5, 5, 5 });

            Assert.That(simulation.World.Hero.Attributes.TotalSpent, Is.EqualTo(20)); // sem limite por nível
            // O snapshot sempre tem um valor por atributo; os que não vieram ficam em zero.
            Assert.That(simulation.CreateSnapshot().AttributePoints, Is.EqualTo(new[] { 5, 5, 5, 5, 0, 0, 0, 0, 0, 0, 0 }));
        }
    }
}
