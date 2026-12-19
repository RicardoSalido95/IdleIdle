using System;
using IdleIdle.Core.Common;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Ouro ganho enquanto o jogo esteve fechado. Documentado em <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    public static class OfflineFormula
    {
        /// <summary>
        /// Calcula o ouro offline.
        /// <para>tempoEfetivo = min(tempoFora, limite)</para>
        /// <para>abates = piso(tempoEfetivo × dpsHerói / vidaInimigo)</para>
        /// <para>ouro = abates × ouroPorInimigo × eficiência</para>
        /// </summary>
        /// <remarks>
        /// Ignora o tempo andando até o inimigo e o dano recebido; a eficiência (menor que 1)
        /// compensa essa estimativa otimista. Tempo negativo (relógio do aparelho voltou) dá zero.
        /// </remarks>
        /// <param name="elapsedSeconds">Segundos desde o último save.</param>
        /// <param name="maxSeconds">Limite de segundos que contam.</param>
        /// <param name="efficiency">Fração do ganho ideal que o jogador recebe.</param>
        /// <param name="heroDamagePerSecond">Dano médio por segundo do herói contra o inimigo da fase.</param>
        /// <param name="enemyHealth">Vida do inimigo da fase atual.</param>
        /// <param name="goldPerKill">Ouro por inimigo da fase atual.</param>
        public static double CalculateGold(
            double elapsedSeconds,
            double maxSeconds,
            double efficiency,
            double heroDamagePerSecond,
            double enemyHealth,
            double goldPerKill)
        {
            if (elapsedSeconds <= 0d || heroDamagePerSecond <= 0d || enemyHealth <= 0d)
            {
                return 0d;
            }

            double effectiveSeconds = Math.Min(elapsedSeconds, maxSeconds);
            double kills = Math.Floor(effectiveSeconds * heroDamagePerSecond / enemyHealth);
            // Satura: muito tempo fora numa fase alta não pode virar ouro infinito.
            return SaturatingMath.Finite(kills * goldPerKill * efficiency);
        }
    }
}
