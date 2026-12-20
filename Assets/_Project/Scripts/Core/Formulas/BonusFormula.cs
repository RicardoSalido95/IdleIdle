using IdleIdle.Core.Common;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Bônus permanente total (Almas do Renascer × conquistas) e onde ele entra: dano do herói e ouro
    /// dos monstros. Regras em <c>docs/regras/renascer.md</c> e <c>docs/regras/conquistas.md</c>.
    /// </summary>
    public static class BonusFormula
    {
        /// <summary>Multiplicador neutro (sem bônus).</summary>
        public const double None = 1d;

        /// <summary>
        /// Junta os bônus permanentes.
        /// <para>multiplicador = multiplicadorAlmas × (1 + somaBônusConquistas)</para>
        /// Multiplica (em vez de somar) para as duas fontes valerem a pena juntas.
        /// </summary>
        public static double Total(double soulMultiplier, double achievementBonus)
        {
            double achievements = achievementBonus > 0d ? achievementBonus : 0d;
            return SaturatingMath.Finite(soulMultiplier * (1d + achievements));
        }

        /// <summary>Aplica o bônus ao ataque do herói (o resto dos atributos não muda).</summary>
        public static CombatStats ApplyToHero(in CombatStats stats, double multiplier)
        {
            CombatStats result = stats;
            result.Attack = SaturatingMath.Finite((float)(result.Attack * multiplier));
            return result;
        }

        /// <summary>Aplica o bônus a uma quantia de ouro.</summary>
        public static double ApplyToGold(double gold, double multiplier)
        {
            return SaturatingMath.Finite(gold * multiplier);
        }
    }
}
