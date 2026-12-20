using System;
using IdleIdle.Core.Common;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Cálculos das habilidades ativas, como funções puras. Documentado em <c>docs/regras/habilidades.md</c>.
    /// </summary>
    public static class SkillFormula
    {
        /// <summary>
        /// Ataque usado por uma habilidade antes da defesa e do crítico.
        /// <para>ataqueDaHabilidade = ataqueDoHerói × multiplicador</para>
        /// Calculado em double e saturado no maior float, como o resto do dano.
        /// </summary>
        public static float SkillAttack(float heroAttack, float multiplier)
        {
            double attack = (double)heroAttack * Math.Max(0f, multiplier);
            return (float)SaturatingMath.Finite(Math.Min(attack, float.MaxValue));
        }

        /// <summary>
        /// Intervalo entre ataques do herói com o Foco do caçador.
        /// <para>intervalo = intervaloNormal / (1 + bônusDeVelocidade)</para>
        /// Bônus zero ou negativo não muda nada (o Foco nunca deixa o herói mais lento).
        /// </summary>
        public static float FocusAttackInterval(float attackInterval, float attackSpeedBonus)
        {
            return attackSpeedBonus > 0f ? attackInterval / (1f + attackSpeedBonus) : attackInterval;
        }

        /// <summary>
        /// Chance de crítico com o Foco do caçador.
        /// <para>chance = min(chanceNormal + bônus, 1)</para>
        /// O Foco pode passar do teto da Precisão: é curto e é o momento de brilhar.
        /// </summary>
        public static float FocusCritChance(float critChance, float critChanceBonus)
        {
            return Math.Min(1f, critChance + Math.Max(0f, critChanceBonus));
        }

        /// <summary>
        /// Quanto da velocidade sobra num monstro lento.
        /// <para>fator = 1 − lentidão, limitado entre 0 e 1</para>
        /// Multiplica o movimento e a recarga do ataque do monstro.
        /// </summary>
        public static float SlowFactor(float slowFraction)
        {
            if (!(slowFraction > 0f))
            {
                return 1f; // "!(x > 0)" também pega NaN
            }

            return slowFraction >= 1f ? 0f : 1f - slowFraction;
        }

        /// <summary>
        /// Dano de um pulso da queimadura.
        /// <para>dano = danoPorSegundo × intervaloDoPulso</para>
        /// </summary>
        public static float BurnTickDamage(float damagePerSecond, float tickInterval)
        {
            double damage = (double)Math.Max(0f, damagePerSecond) * Math.Max(0f, tickInterval);
            return (float)SaturatingMath.Finite(Math.Min(damage, float.MaxValue));
        }

        /// <summary>
        /// Fração da recarga que ainda falta, para o relógio do botão (1 = acabou de usar, 0 = pronta).
        /// </summary>
        public static float CooldownFraction(float remaining, float cooldown)
        {
            if (!(cooldown > 0f) || !(remaining > 0f))
            {
                return 0f;
            }

            return remaining >= cooldown ? 1f : remaining / cooldown;
        }
    }
}
