using System;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento dos inimigos: atributos na fase 1 e quanto crescem a cada fase.
    /// Fórmulas em <see cref="Formulas.EnemyScalingFormula"/> e em <c>docs/regras/inimigos.md</c>.
    /// </summary>
    [Serializable]
    public struct EnemyConfig
    {
        /// <summary>Atributos do inimigo na fase 1.</summary>
        public CombatStats BaseStats;

        /// <summary>Multiplicador da vida a cada fase (1,15 = +15% por fase).</summary>
        public float HealthGrowthPerStage;

        /// <summary>Multiplicador do ataque a cada fase.</summary>
        public float AttackGrowthPerStage;

        /// <summary>Ouro dado ao morrer, na fase 1.</summary>
        public double BaseGoldReward;

        /// <summary>Multiplicador do ouro a cada fase.</summary>
        public double GoldGrowthPerStage;

        /// <summary>XP dado ao morrer, na fase 1.</summary>
        public double BaseExperienceReward;

        /// <summary>Multiplicador do XP a cada fase.</summary>
        public double ExperienceGrowthPerStage;

        /// <summary>
        /// Quantos tipos (visuais) de monstro existem. Cada inimigo nasce com um tipo sorteado de 0 a
        /// KindCount − 1; a Presentation escolhe a aparência pelo tipo. Mínimo 1.
        /// </summary>
        public int KindCount;
    }
}
