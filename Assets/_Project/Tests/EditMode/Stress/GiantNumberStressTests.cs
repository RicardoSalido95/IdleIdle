using System;
using System.Diagnostics;
using System.Text;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Config;
using IdleIdle.Core.Economy;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Progression;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Stats;
using IdleIdle.UI.Formatting;
using NUnit.Framework;

namespace IdleIdle.Tests.Stress
{
    /// <summary>
    /// Estresse com números gigantes: fases, ouro, XP e pontos muito além do que se alcança jogando
    /// hoje. Nada pode virar infinito ou NaN, estourar um <c>int</c> ou travar o tick. Limites e
    /// motivos em <c>docs/regras/numeros-grandes.md</c>.
    /// </summary>
    [Category("Stress")]
    public sealed class GiantNumberStressTests
    {
        // Um laço que demore mais que isso indica algo errado (laço sem fim limitado só pela trava).
        private const long MaxMilliseconds = 2000;

        [TestCase(1)]
        [TestCase(611)]   // última fase com vida de monstro em float sem saturar
        [TestCase(612)]   // aqui o float estouraria
        [TestCase(7000)]  // aqui o ouro (double) estouraria
        [TestCase(1000000)]
        [TestCase(int.MaxValue)]
        public void EnemyAtAnyStage_HasFiniteStatsAndRewards(int stage)
        {
            EnemyConfig config = StressConfigs.Production().Enemy;

            CombatStats stats = EnemyScalingFormula.StatsForStage(config, stage);

            Assert.That(float.IsFinite(stats.MaxHealth) && stats.MaxHealth > 0f, $"vida {stats.MaxHealth}");
            Assert.That(float.IsFinite(stats.Attack) && stats.Attack > 0f, $"ataque {stats.Attack}");
            Assert.That(double.IsFinite(EnemyScalingFormula.GoldForStage(config, stage)));
            Assert.That(double.IsFinite(EnemyScalingFormula.ExperienceForStage(config, stage)));
        }

        [TestCase(650)]
        [TestCase(7000)]
        [TestCase(int.MaxValue)]
        public void GiantStage_SimulationKeepsRunningWithoutNaN(int stage)
        {
            const double Hours = 0.25d;
            int[] strongPoints = { 100_000_000, 100_000_000, 0, 1000 };
            GameSimulation simulation = StressConfigs.Simulation(stage, strongPoints);

            var stopwatch = Stopwatch.StartNew();
            StressConfigs.Run(simulation, StressConfigs.TicksFor(Hours));

            Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(MaxMilliseconds * 10), "tick lento demais em fase gigante");
            GameWorld world = simulation.World;
            Assert.That(float.IsFinite(world.Hero.Health), $"vida do herói {world.Hero.Health}");
            Assert.That(double.IsFinite(world.Wallet.Gold), $"ouro {world.Wallet.Gold}");
            Assert.That(double.IsFinite(world.Hero.Experience), $"XP {world.Hero.Experience}");
            Assert.That(world.Stage.Number, Is.GreaterThanOrEqualTo(stage), "a fase andou para trás ou estourou");
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                Assert.That(float.IsNaN(world.Enemies[i].Health), Is.False);
                Assert.That(world.Enemies[i].IncomingDamage, Is.GreaterThanOrEqualTo(0f));
            }
        }

        [Test]
        public void GiantHeroVsGiantMonster_MonsterDiesWithoutNaN()
        {
            // Dano e vida no maior float: infinito − infinito daria NaN e o monstro nunca morreria.
            CombatStats hero = TestConfigs.HeroStats();
            hero.Attack = float.MaxValue;
            hero.CritChance = 1f;
            hero.AttackRange = 10f;
            CombatStats enemy = TestConfigs.EnemyStats();
            enemy.MaxHealth = float.MaxValue;
            enemy.Attack = 0f;
            HeroConfig heroConfig = TestConfigs.Hero(hero);
            heroConfig.ProjectileSpeed = 20f; // com flecha, para testar o dano reservado no alvo
            var simulation = new GameSimulation(TestConfigs.Game(heroConfig, TestConfigs.Enemy(enemy)), StressConfigs.Seed);
            int kills = 0;
            simulation.Events.EnemyDied += _ => kills++;

            StressConfigs.Run(simulation, StressConfigs.TicksFor(1d / 60d));

            Assert.That(kills, Is.GreaterThan(0), "o monstro gigante nunca morreu");
            Assert.That(double.IsFinite(simulation.World.Wallet.Gold));
        }

        [TestCase(double.MaxValue)]
        [TestCase(double.PositiveInfinity)]
        public void Wallet_GiantGold_SaturatesInsteadOfInfinity(double amount)
        {
            var wallet = new Wallet(new GameEvents());
            wallet.Add(double.MaxValue);

            wallet.Add(amount);

            Assert.That(wallet.Gold, Is.EqualTo(double.MaxValue));
            Assert.That(wallet.CanAfford(double.PositiveInfinity), Is.False);
            Assert.That(wallet.TrySpend(double.MaxValue), Is.True);
            Assert.That(wallet.Gold, Is.EqualTo(0d));
        }

        [Test]
        public void Wallet_AddNaN_IsIgnored()
        {
            var wallet = new Wallet(new GameEvents());
            wallet.Add(10d);

            wallet.Add(double.NaN);

            Assert.That(wallet.Gold, Is.EqualTo(10d));
        }

        [TestCase(double.PositiveInfinity, double.MaxValue)]
        [TestCase(double.NaN, 0d)]
        [TestCase(double.NegativeInfinity, 0d)]
        public void Restore_InvalidGoldFromSave_BecomesValid(double saved, double expected)
        {
            var simulation = new GameSimulation(StressConfigs.Production(), StressConfigs.Seed);

            simulation.Restore(new GameSnapshot(1, 1, saved));

            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(expected));
        }

        [Test]
        public void BuyMax_WithMaxGold_RealCosts_StaysFinite()
        {
            GameSimulation simulation = StressConfigs.Simulation(gold: double.MaxValue);

            for (int a = 0; a < HeroAttributes.Count; a++)
            {
                simulation.TryBuyAttributePoints((HeroAttribute)a, AttributeSpendAmounts.All);
            }

            AssertPointsAndGoldValid(simulation);
            Assert.That(simulation.World.Hero.Attributes.TotalSpent, Is.GreaterThan(0));
        }

        [Test]
        public void BuyMax_WithMaxGold_FlatCost_NeverOverflowsPoints()
        {
            // Preço fixo (Defesa em TestConfigs) com ouro máximo: o "Máx" pediria ~10^307 pontos.
            var simulation = new GameSimulation(TestConfigs.Game(), StressConfigs.Seed);
            simulation.Restore(new GameSnapshot(1, 1, double.MaxValue));

            for (int i = 0; i < 3; i++)
            {
                simulation.TryBuyAttributePoints(HeroAttribute.Defense, AttributeSpendAmounts.All);
            }

            AssertPointsAndGoldValid(simulation);
            Assert.That(simulation.World.Hero.Attributes.Get(HeroAttribute.Defense), Is.EqualTo(AttributePoints.MaxPerAttribute));
        }

        [Test]
        public void Restore_PointsAboveMaximum_AreClamped()
        {
            var simulation = new GameSimulation(StressConfigs.Production(), StressConfigs.Seed);
            int[] points = { int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue };

            simulation.Restore(new GameSnapshot(1, 1, 0d, points));

            AssertPointsAndGoldValid(simulation);
            Assert.That(float.IsFinite(simulation.World.Hero.Stats.Attack));
            Assert.That(float.IsFinite(simulation.World.Hero.Stats.MaxHealth));
        }

        [TestCase(1e50)]
        [TestCase(1e300)]
        [TestCase(double.MaxValue)]
        [TestCase(double.PositiveInfinity)]
        public void AddExperience_Giant_NeverNaNAndFinishesFast(double experience)
        {
            const int Kills = 2000;
            var simulation = new GameSimulation(StressConfigs.Production(), StressConfigs.Seed);
            HeroProgression progression = simulation.HeroProgression;

            var stopwatch = Stopwatch.StartNew();
            for (int k = 0; k < Kills; k++)
            {
                progression.AddExperience(experience);
            }

            Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(MaxMilliseconds));
            Assert.That(double.IsFinite(simulation.World.Hero.Experience), $"XP {simulation.World.Hero.Experience}");
            Assert.That(progression.ExperienceFraction, Is.InRange(0f, 1f));
            Assert.That(simulation.World.Hero.Level, Is.GreaterThan(1));
        }

        [Test]
        public void AddExperience_FlatGrowth_LevelStopsAtMaximum()
        {
            // XP necessário fixo: cada abate sobe até 1000 níveis; perto do máximo, "nível + 1" estouraria.
            HeroConfig hero = TestConfigs.Hero();
            hero.ExperienceGrowth = 1d;
            var simulation = new GameSimulation(TestConfigs.Game(hero), StressConfigs.Seed);
            simulation.HeroProgression.SetLevel(HeroLevelFormula.MaxLevel - 5);

            simulation.HeroProgression.AddExperience(double.MaxValue);

            Assert.That(simulation.World.Hero.Level, Is.EqualTo(HeroLevelFormula.MaxLevel));
            Assert.That(float.IsFinite(simulation.World.Hero.Stats.Attack));
        }

        [Test]
        public void Stage_AtIntMaximum_DoesNotOverflow()
        {
            const int KillsToAdvance = 2;
            var stage = new StageProgress();
            stage.Restore(int.MaxValue, int.MaxValue, false, KillsToAdvance);

            for (int i = 0; i < KillsToAdvance * 3; i++)
            {
                stage.RegisterKill(KillsToAdvance);
                if (stage.IsBossReady(KillsToAdvance))
                {
                    stage.StartBoss(1f);
                    stage.CompleteBoss(); // na última fase o chefe não avança: Number++ estouraria
                }
            }

            Assert.That(stage.Number, Is.EqualTo(int.MaxValue));
            Assert.That(stage.HighestStage, Is.EqualTo(int.MaxValue));
            Assert.That(stage.KillsInStage, Is.InRange(0, KillsToAdvance));
        }

        [TestCase(5000)]
        [TestCase(int.MaxValue)]
        public void OfflineProgress_GiantStageAndTime_IsFinite(int stage)
        {
            const double TenYearsInSeconds = 10d * 365d * 24d * 3600d;
            GameSimulation simulation = StressConfigs.Simulation(stage, new[] { AttributePoints.MaxPerAttribute, 0, 0, 0 });

            double gold = simulation.ApplyOfflineProgress(TenYearsInSeconds).Gold;

            Assert.That(double.IsFinite(gold) && gold >= 0d, $"ouro offline {gold}");
            Assert.That(double.IsFinite(simulation.World.Wallet.Gold));
        }

        [Test]
        public void OfflineFormula_GiantGoldPerKill_SaturatesInsteadOfInfinity()
        {
            double gold = OfflineFormula.CalculateGold(1e9, 1e9, 1d, 1e30, 1d, double.MaxValue);

            Assert.That(gold, Is.EqualTo(double.MaxValue));
        }

        [Test]
        public void Damage_GiantAttackAndCrit_IsFinite()
        {
            float damage = DamageFormula.Calculate(float.MaxValue, 0f, true, 10f);

            Assert.That(damage, Is.EqualTo(float.MaxValue));
        }

        [Test]
        public void NumberFormatter_EveryPowerOfTenUpToDoubleMax_IsShortAndValid()
        {
            // Até o maior double, o texto abreviado cabe no botão: 3 algarismos + ponto + 2 letras.
            const int MaxLength = 6;
            const int MaxDoubleExponent = 308;
            var builder = new StringBuilder();
            for (int exponent = 0; exponent <= MaxDoubleExponent; exponent++)
            {
                builder.Clear();
                NumberFormatter.AppendAbbreviated(builder, Math.Pow(10d, exponent));
                Assert.That(builder.Length, Is.LessThanOrEqualTo(MaxLength), $"10^{exponent} → {builder}");
                Assert.That(builder.ToString(), Does.Not.Contain("-"), $"10^{exponent} → {builder}");
            }

            builder.Clear();
            NumberFormatter.AppendAbbreviated(builder, double.MaxValue);
            Assert.That(builder.ToString(), Is.EqualTo("179dt"));
        }

        private static void AssertPointsAndGoldValid(GameSimulation simulation)
        {
            AttributePoints points = simulation.World.Hero.Attributes;
            for (int a = 0; a < HeroAttributes.Count; a++)
            {
                int value = points.Get((HeroAttribute)a);
                Assert.That(value, Is.InRange(0, AttributePoints.MaxPerAttribute), $"atributo {(HeroAttribute)a}");
            }

            Assert.That(points.TotalSpent, Is.GreaterThanOrEqualTo(0), "total de pontos estourou o int");
            double gold = simulation.World.Wallet.Gold;
            Assert.That(double.IsFinite(gold) && gold >= 0d, $"ouro {gold}");
        }
    }
}
