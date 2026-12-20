using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Atributos e recompensa do chefe de fase, a partir do monstro comum da mesma fase.
    /// Regra em <c>docs/regras/chefes.md</c>.
    /// </summary>
    public static class BossFormula
    {
        /// <summary>
        /// Atributos do chefe da fase.
        /// <para>vidaChefe = vidaMonstro(fase) × multiplicadorVida</para>
        /// <para>ataqueChefe = ataqueMonstro(fase) × multiplicadorAtaque</para>
        /// O resto (velocidade, alcance, defesa) fica igual ao do monstro comum.
        /// </summary>
        /// <remarks>Saturado: numa fase gigante a vida do monstro já está no maior float.</remarks>
        public static CombatStats StatsForStage(in EnemyConfig enemy, in BossConfig boss, int stage)
        {
            CombatStats stats = EnemyScalingFormula.StatsForStage(enemy, stage);
            stats.MaxHealth = SaturatingMath.Finite(stats.MaxHealth * boss.HealthMultiplier);
            stats.Attack = SaturatingMath.Finite(stats.Attack * boss.AttackMultiplier);
            return stats;
        }

        /// <summary>
        /// Recompensa do chefe (vale para ouro e XP).
        /// <para>recompensaChefe = recompensaMonstro(fase) × multiplicadorRecompensa</para>
        /// </summary>
        public static double Reward(double normalReward, in BossConfig boss)
        {
            return SaturatingMath.Finite(normalReward * boss.RewardMultiplier);
        }
    }
}
