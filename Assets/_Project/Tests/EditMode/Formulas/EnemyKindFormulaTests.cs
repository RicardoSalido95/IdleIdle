using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Stats;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class EnemyKindFormulaTests
    {
        private const float Tolerance = 0.0001f;

        // Comum (peso 1, fase 1), tanque (peso 1, fase 3) e atirador (peso 2, fase 5).
        private static EnemyKindConfig[] Kinds() => new[]
        {
            new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1 },
            new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 3, HealthMultiplier = 3f, RewardMultiplier = 2d },
            new EnemyKindConfig { SpawnWeight = 2f, FirstStage = 5, HealthMultiplier = 0.5f, ProjectileSpeed = 8f, AttackRange = 4f },
        };

        [Test]
        public void PickKind_BeforeFirstStage_NeverPicksThatKind()
        {
            for (float roll = 0f; roll < 1f; roll += 0.05f)
            {
                Assert.That(EnemyKindFormula.PickKind(Kinds(), stage: 1, roll, meleeOnly: false), Is.EqualTo(0));
            }
        }

        [Test]
        public void PickKind_SplitsTheRollByWeight()
        {
            // Fase 5: pesos 1, 1 e 2 → faixas [0; 0,25), [0,25; 0,5) e [0,5; 1).
            Assert.That(EnemyKindFormula.PickKind(Kinds(), 5, 0.1f, false), Is.EqualTo(0));
            Assert.That(EnemyKindFormula.PickKind(Kinds(), 5, 0.3f, false), Is.EqualTo(1));
            Assert.That(EnemyKindFormula.PickKind(Kinds(), 5, 0.6f, false), Is.EqualTo(2));
            Assert.That(EnemyKindFormula.PickKind(Kinds(), 5, 0.9999f, false), Is.EqualTo(2));
        }

        [Test]
        public void PickKind_MeleeOnly_SkipsRangedKinds()
        {
            for (float roll = 0f; roll < 1f; roll += 0.05f)
            {
                Assert.That(EnemyKindFormula.PickKind(Kinds(), 5, roll, meleeOnly: true), Is.Not.EqualTo(2));
            }
        }

        [Test]
        public void PickKind_NoKindAvailable_ReturnsFallback()
        {
            var kinds = new[] { new EnemyKindConfig { SpawnWeight = 0f, FirstStage = 1 } };
            Assert.That(EnemyKindFormula.PickKind(kinds, 1, 0.5f, false), Is.EqualTo(EnemyKindFormula.FallbackKind));
            Assert.That(EnemyKindFormula.PickKind(null, 1, 0.5f, false), Is.EqualTo(EnemyKindFormula.FallbackKind));
        }

        [Test]
        public void ApplyToStats_MultipliesAndOverridesRange()
        {
            var stats = new CombatStats { MaxHealth = 100f, Attack = 10f, MoveSpeed = 2f, AttacksPerSecond = 1f, AttackRange = 2f };
            var kind = new EnemyKindConfig
            {
                HealthMultiplier = 2.5f, AttackMultiplier = 1.5f, MoveSpeedMultiplier = 0.5f,
                AttackSpeedMultiplier = 2f, AttackRange = 4.5f,
            };

            CombatStats result = EnemyKindFormula.ApplyToStats(stats, kind);

            Assert.That(result.MaxHealth, Is.EqualTo(250f).Within(Tolerance));
            Assert.That(result.Attack, Is.EqualTo(15f).Within(Tolerance));
            Assert.That(result.MoveSpeed, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(result.AttacksPerSecond, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(result.AttackRange, Is.EqualTo(4.5f).Within(Tolerance));
        }

        [Test]
        public void ApplyToStats_ZeroFieldsKeepTheCommonMonster()
        {
            var stats = new CombatStats { MaxHealth = 100f, Attack = 10f, MoveSpeed = 2f, AttacksPerSecond = 1f, AttackRange = 2f };

            CombatStats result = EnemyKindFormula.ApplyToStats(stats, default);

            Assert.That(result.MaxHealth, Is.EqualTo(100f).Within(Tolerance));
            Assert.That(result.Attack, Is.EqualTo(10f).Within(Tolerance));
            Assert.That(result.MoveSpeed, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(result.AttackRange, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(EnemyKindFormula.ApplyToReward(7d, default), Is.EqualTo(7d));
        }

        [Test]
        public void ApplyToStats_HugeHealth_Saturates()
        {
            var stats = new CombatStats { MaxHealth = float.MaxValue };
            CombatStats result = EnemyKindFormula.ApplyToStats(stats, new EnemyKindConfig { HealthMultiplier = 10f });
            Assert.That(float.IsInfinity(result.MaxHealth), Is.False);
        }

        [Test]
        public void ApplyToReward_Multiplies()
        {
            Assert.That(EnemyKindFormula.ApplyToReward(10d, new EnemyKindConfig { RewardMultiplier = 2d }), Is.EqualTo(20d));
        }

        [Test]
        public void AverageMultipliers_WeighsAvailableKinds()
        {
            // Fase 3: comum (1; vida 1, recompensa 1) e tanque (1; vida 3, recompensa 2).
            EnemyKindFormula.AverageMultipliers(Kinds(), 3, out double health, out double reward);
            Assert.That(health, Is.EqualTo(2d).Within(Tolerance));
            Assert.That(reward, Is.EqualTo(1.5d).Within(Tolerance));

            // Fase 5: + atirador (2; vida 0,5) → vida (1 + 3 + 1) / 4 = 1,25; recompensa (1 + 2 + 2) / 4 = 1,25.
            EnemyKindFormula.AverageMultipliers(Kinds(), 5, out health, out reward);
            Assert.That(health, Is.EqualTo(1.25d).Within(Tolerance));
            Assert.That(reward, Is.EqualTo(1.25d).Within(Tolerance));
        }

        [Test]
        public void AverageMultipliers_NoKinds_IsOne()
        {
            EnemyKindFormula.AverageMultipliers(null, 10, out double health, out double reward);
            Assert.That(health, Is.EqualTo(1d));
            Assert.That(reward, Is.EqualTo(1d));
        }
    }
}
