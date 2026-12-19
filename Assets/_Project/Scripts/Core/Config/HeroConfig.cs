using System;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento do herói: atributos iniciais, ganho por nível e custo de subir de nível.
    /// Fórmulas em <see cref="Formulas.HeroLevelFormula"/> e em <c>docs/regras/progressao.md</c>.
    /// </summary>
    [Serializable]
    public struct HeroConfig
    {
        /// <summary>Atributos do herói no nível 1.</summary>
        public CombatStats BaseStats;

        /// <summary>Ataque somado a cada nível acima do 1.</summary>
        public float AttackPerLevel;

        /// <summary>Vida máxima somada a cada nível acima do 1.</summary>
        public float HealthPerLevel;

        /// <summary>Custo em ouro para subir do nível 1 para o 2.</summary>
        public double LevelUpBaseCost;

        /// <summary>Quanto o custo é multiplicado a cada nível (1,15 = +15% por nível).</summary>
        public double LevelUpCostGrowth;

        /// <summary>
        /// Velocidade da flecha, em unidades do mundo por segundo. Zero = golpe instantâneo (sem projétil).
        /// Ver <see cref="Combat.ProjectileSystem"/> e <c>docs/regras/combate.md</c>.
        /// </summary>
        public float ProjectileSpeed;
    }
}
