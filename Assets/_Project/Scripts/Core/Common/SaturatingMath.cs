using System;

namespace IdleIdle.Core.Common
{
    /// <summary>
    /// Contas que nunca viram infinito nem NaN: o resultado "satura" no maior valor finito do tipo.
    /// Protege o jogo quando os números de um idle ficam gigantes (vida do monstro numa fase muito
    /// alta, ouro acumulado por anos). Regra em <c>docs/regras/numeros-grandes.md</c>.
    /// </summary>
    /// <remarks>
    /// Por que saturar em vez de deixar o infinito passar: infinito menos infinito dá NaN, e NaN
    /// contamina tudo o que toca (ouro NaN, vida NaN, monstro que nunca morre nem pode ser alvo).
    /// Saturar mantém as comparações funcionando e o jogo sempre jogável. As funções são baratas
    /// (comparações, sem alocação) e podem rodar dentro do tick.
    /// </remarks>
    public static class SaturatingMath
    {
        /// <summary>
        /// Prende o valor na faixa finita do float: infinito vira ±<see cref="float.MaxValue"/>
        /// e NaN vira zero.
        /// </summary>
        public static float Finite(float value)
        {
            if (float.IsNaN(value))
            {
                return 0f;
            }

            return Math.Clamp(value, -float.MaxValue, float.MaxValue);
        }

        /// <inheritdoc cref="Finite(float)"/>
        public static double Finite(double value)
        {
            if (double.IsNaN(value))
            {
                return 0d;
            }

            return Math.Clamp(value, -double.MaxValue, double.MaxValue);
        }

        /// <summary>Soma que satura no maior valor finito em vez de virar infinito.</summary>
        public static float Add(float a, float b)
        {
            return Finite(a + b);
        }

        /// <inheritdoc cref="Add(float, float)"/>
        public static double Add(double a, double b)
        {
            return Finite(a + b);
        }
    }
}
