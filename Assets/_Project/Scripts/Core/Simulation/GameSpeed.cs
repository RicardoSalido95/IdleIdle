namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Velocidade do jogo escolhida pelo jogador (1x, 2x ou 3x): quantas vezes mais rápido o tempo da
    /// simulação corre em relação ao tempo real. Regra em <c>docs/regras/velocidade-do-jogo.md</c>.
    /// </summary>
    /// <remarks>
    /// Só o tempo do jogo aberto acelera. O ganho offline é medido no relógio real e não muda com a
    /// velocidade, para o jogo não render três vezes mais fechado.
    /// </remarks>
    public static class GameSpeed
    {
        /// <summary>Velocidade normal (1x). Também é o valor de saves sem o campo.</summary>
        public const int Normal = 1;

        /// <summary>Maior velocidade (3x).</summary>
        public const int Max = 3;

        /// <summary>Velocidade válida mais próxima: abaixo de 1 vira 1, acima do máximo vira o máximo.</summary>
        /// <param name="speed">Velocidade pedida (pode vir de um save antigo, com zero).</param>
        public static int Clamp(int speed)
        {
            return speed < Normal ? Normal : speed > Max ? Max : speed;
        }

        /// <summary>Próxima velocidade do botão, em ciclo: 1x → 2x → 3x → 1x.</summary>
        /// <param name="speed">Velocidade atual.</param>
        public static int Next(int speed)
        {
            int clamped = Clamp(speed);
            return clamped >= Max ? Normal : clamped + 1;
        }
    }
}
