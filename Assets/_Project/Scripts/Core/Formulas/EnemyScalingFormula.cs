using System;
using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Quanto os inimigos ficam mais fortes e dão mais ouro a cada fase.
    /// Crescimento exponencial, documentado em <c>docs/regras/inimigos.md</c>.
    /// </summary>
    public static class EnemyScalingFormula
    {
        /// <summary>
        /// Escala um valor pela fase.
        /// <para>valor(fase) = base × crescimento^(fase − 1)</para>
        /// </summary>
        public static float Scale(float baseValue, float growthPerStage, int stage)
        {
            return baseValue * MathF.Pow(growthPerStage, stage - 1);
        }

        /// <inheritdoc cref="Scale(float, float, int)"/>
        public static double Scale(double baseValue, double growthPerStage, int stage)
        {
            return baseValue * Math.Pow(growthPerStage, stage - 1);
        }

        /// <summary>
        /// Atributos de um inimigo na fase informada. Só vida e ataque crescem;
        /// velocidade, alcance e o resto ficam como na fase 1.
        /// </summary>
        public static CombatStats StatsForStage(in EnemyConfig config, int stage)
        {
            CombatStats stats = config.BaseStats;
            stats.MaxHealth = Scale(config.BaseStats.MaxHealth, config.HealthGrowthPerStage, stage);
            stats.Attack = Scale(config.BaseStats.Attack, config.AttackGrowthPerStage, stage);
            return stats;
        }

        /// <summary>
        /// Ouro dado por um inimigo derrotado na fase informada.
        /// <para>ouro(fase) = ouroBase × crescimentoOuro^(fase − 1)</para>
        /// </summary>
        public static double GoldForStage(in EnemyConfig config, int stage)
        {
            return Scale(config.BaseGoldReward, config.GoldGrowthPerStage, stage);
        }
    }
}
