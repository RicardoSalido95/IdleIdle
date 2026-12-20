using System;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento do chefe de fase: quanto ele é mais forte e mais valioso que um monstro comum da
    /// mesma fase, e quanto tempo o herói tem para derrotá-lo.
    /// Fórmulas em <see cref="Formulas.BossFormula"/> e regra em <c>docs/regras/chefes.md</c>.
    /// </summary>
    [Serializable]
    public struct BossConfig
    {
        /// <summary>Quantas vezes a vida do chefe é maior que a do monstro comum da fase (8 = 8×).</summary>
        public float HealthMultiplier;

        /// <summary>Quantas vezes o ataque do chefe é maior que o do monstro comum da fase.</summary>
        public float AttackMultiplier;

        /// <summary>Quantas vezes o ouro e o XP do chefe são maiores que os do monstro comum da fase.</summary>
        public double RewardMultiplier;

        /// <summary>Segundos que o herói tem para derrotar o chefe depois que ele aparece.</summary>
        public float TimeLimitSeconds;
    }
}
