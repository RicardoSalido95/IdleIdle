using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Offline
{
    /// <summary>
    /// Reúne os dados do estado atual (herói, fase) e aplica a <see cref="OfflineFormula"/>.
    /// Regra em <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    public static class OfflineProgressCalculator
    {
        /// <summary>Ouro que o jogador ganharia em <paramref name="elapsedSeconds"/> fora do jogo.</summary>
        public static double CalculateGold(GameConfig config, GameWorld world, double elapsedSeconds)
        {
            int stage = world.Stage.Number;
            CombatStats enemy = EnemyScalingFormula.StatsForStage(config.Enemy, stage);
            float heroDamagePerSecond = DamageFormula.ExpectedDamagePerSecond(world.Hero.Stats, enemy.Defense);
            double goldPerKill = EnemyScalingFormula.GoldForStage(config.Enemy, stage);

            return OfflineFormula.CalculateGold(
                elapsedSeconds,
                config.Offline.MaxOfflineSeconds,
                config.Offline.Efficiency,
                heroDamagePerSecond,
                enemy.MaxHealth,
                goldPerKill);
        }
    }
}
