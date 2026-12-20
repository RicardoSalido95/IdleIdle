using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Offline
{
    /// <summary>
    /// Reúne os dados do estado atual (herói, fase, bônus permanente) e aplica a <see cref="OfflineFormula"/>.
    /// Regra em <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    public static class OfflineProgressCalculator
    {
        /// <summary>Estimativa do ganho do tempo fora do jogo (ainda não creditada).</summary>
        public readonly struct Estimate
        {
            /// <summary>Cria a estimativa.</summary>
            public Estimate(double effectiveSeconds, double kills, double gold, double experience)
            {
                EffectiveSeconds = effectiveSeconds;
                Kills = kills;
                Gold = gold;
                Experience = experience;
            }

            /// <summary>Segundos que contaram.</summary>
            public double EffectiveSeconds { get; }

            /// <summary>Abates estimados.</summary>
            public double Kills { get; }

            /// <summary>Ouro.</summary>
            public double Gold { get; }

            /// <summary>XP.</summary>
            public double Experience { get; }
        }

        /// <summary>Calcula o que o jogador ganharia em <paramref name="elapsedSeconds"/> fora do jogo.</summary>
        public static Estimate Calculate(GameConfig config, GameWorld world, double elapsedSeconds)
        {
            int stage = world.Stage.Number;
            OfflineConfig offline = config.Offline;
            CombatStats enemy = EnemyScalingFormula.StatsForStage(config.Enemy, stage);
            float heroDamagePerSecond = DamageFormula.ExpectedDamagePerSecond(world.Hero.Stats, enemy.Defense);

            // Monstro "médio" da fase: a mistura de tipos liberados muda a vida e a recompensa médias.
            EnemyKindFormula.AverageMultipliers(config.EnemyVariety.Kinds, stage, out double healthFactor, out double rewardFactor);
            double averageHealth = enemy.MaxHealth * healthFactor;

            double kills = OfflineFormula.CalculateKills(elapsedSeconds, offline.MaxOfflineSeconds, heroDamagePerSecond, averageHealth);
            double goldMultiplier = world.BonusMultiplier * AttributeFormula.GoldMultiplier(world.Hero.Attributes, config.Attributes);
            double goldPerKill = SaturatingMath.Finite(BonusFormula.ApplyToGold(EnemyScalingFormula.GoldForStage(config.Enemy, stage), goldMultiplier) * rewardFactor);
            double experiencePerKill = SaturatingMath.Finite(EnemyScalingFormula.ExperienceForStage(config.Enemy, stage) * rewardFactor);

            return new Estimate(
                OfflineFormula.EffectiveSeconds(elapsedSeconds, offline.MaxOfflineSeconds),
                kills,
                OfflineFormula.CalculateReward(kills, goldPerKill, offline.Efficiency),
                OfflineFormula.CalculateReward(kills, experiencePerKill, offline.Efficiency));
        }

        /// <summary>Ouro que o jogador ganharia em <paramref name="elapsedSeconds"/> fora do jogo.</summary>
        public static double CalculateGold(GameConfig config, GameWorld world, double elapsedSeconds)
        {
            return Calculate(config, world, elapsedSeconds).Gold;
        }
    }
}
