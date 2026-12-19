using System;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento do herói: atributos iniciais, XP para subir de nível e bônus de cada nível.
    /// Fórmulas em <see cref="Formulas.HeroLevelFormula"/> e em <c>docs/regras/progressao.md</c>.
    /// </summary>
    [Serializable]
    public struct HeroConfig
    {
        /// <summary>Atributos do herói no nível 1.</summary>
        public CombatStats BaseStats;

        /// <summary>XP para subir do nível 1 para o 2.</summary>
        public double ExperienceBaseRequired;

        /// <summary>Quanto o XP necessário é multiplicado a cada nível (1,2 = +20% por nível).</summary>
        public double ExperienceGrowth;

        /// <summary>Fração somada ao ataque a cada nível acima do 1 (0,02 = +2% por nível).</summary>
        public float AttackBonusPerLevel;

        /// <summary>Fração somada à vida máxima a cada nível acima do 1 (0,02 = +2% por nível).</summary>
        public float HealthBonusPerLevel;

        /// <summary>
        /// Velocidade da flecha, em unidades do mundo por segundo. Zero = golpe instantâneo (sem projétil).
        /// Ver <see cref="Combat.ProjectileSystem"/> e <c>docs/regras/combate.md</c>.
        /// </summary>
        public float ProjectileSpeed;
    }
}
