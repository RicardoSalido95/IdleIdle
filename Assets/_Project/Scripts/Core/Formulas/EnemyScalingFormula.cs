using System;
using IdleIdle.Core.Common;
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
        /// <remarks>
        /// Satura no maior valor finito (<see cref="SaturatingMath"/>): numa fase alta demais o valor
        /// passaria do que o tipo aguenta e viraria infinito, deixando o monstro impossível de matar.
        /// </remarks>
        public static float Scale(float baseValue, float growthPerStage, int stage)
        {
            return SaturatingMath.Finite(baseValue * MathF.Pow(growthPerStage, stage - 1));
        }

        /// <inheritdoc cref="Scale(float, float, int)"/>
        public static double Scale(double baseValue, double growthPerStage, int stage)
        {
            return SaturatingMath.Finite(baseValue * Math.Pow(growthPerStage, stage - 1));
        }

        /// <summary>
        /// Atributos de um inimigo na fase informada. Só vida e ataque crescem (e, nas primeiras fases,
        /// são reduzidos por <see cref="EarlyStageFactor"/>);
        /// velocidade, alcance e o resto ficam como na fase 1.
        /// </summary>
        public static CombatStats StatsForStage(in EnemyConfig config, int stage)
        {
            CombatStats stats = config.BaseStats;
            float early = EarlyStageFactor(stage, config.EarlyStagesEnd, config.EarlyStageWeakness);
            stats.MaxHealth = Scale(config.BaseStats.MaxHealth, config.HealthGrowthPerStage, stage) * early;
            stats.Attack = Scale(config.BaseStats.Attack, config.AttackGrowthPerStage, stage) * early;
            return stats;
        }

        /// <summary>
        /// Multiplicador de vida e ataque das primeiras fases, para o começo ser mais leve:
        /// <c>fator = 1 − fraqueza × (fim − fase) / (fim − 1)</c> antes da fase <paramref name="endStage"/>,
        /// e 1 dali em diante. Com fraqueza 0,4 e fim 8: fase 1 = 0,6; fase 4 ≈ 0,77; fase 8 = 1.
        /// </summary>
        /// <param name="stage">Fase atual (começa em 1).</param>
        /// <param name="endStage">Fase em que a força volta ao normal (1 ou menos desliga).</param>
        /// <param name="weakness">Quanto cai na fase 1, de 0 a 1 (0 desliga).</param>
        public static float EarlyStageFactor(int stage, int endStage, float weakness)
        {
            if (endStage <= 1 || stage >= endStage || !(weakness > 0f))
            {
                return 1f;
            }

            float clampedWeakness = MathF.Min(weakness, 1f);
            float remaining = (float)(endStage - Math.Max(stage, 1)) / (endStage - 1);
            return 1f - clampedWeakness * remaining;
        }

        /// <summary>
        /// Ouro dado por um inimigo derrotado na fase informada.
        /// <para>ouro(fase) = ouroBase × crescimentoOuro^(fase − 1)</para>
        /// </summary>
        public static double GoldForStage(in EnemyConfig config, int stage)
        {
            return Scale(config.BaseGoldReward, config.GoldGrowthPerStage, stage);
        }

        /// <summary>
        /// XP dado por um inimigo derrotado na fase informada.
        /// <para>xp(fase) = xpBase × crescimentoXp^(fase − 1)</para>
        /// </summary>
        public static double ExperienceForStage(in EnemyConfig config, int stage)
        {
            return Scale(config.BaseExperienceReward, config.ExperienceGrowthPerStage, stage);
        }
    }
}
