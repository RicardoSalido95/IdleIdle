using System;
using IdleIdle.Core.Common;

namespace IdleIdle.Core.Prestige
{
    /// <summary>
    /// O que o Renascer guarda para sempre: Almas e quantas vezes o jogador renasceu.
    /// Regra em <c>docs/regras/renascer.md</c>.
    /// </summary>
    public sealed class PrestigeState
    {
        /// <summary>Almas guardadas. Cada uma dá bônus permanente de dano e ouro.</summary>
        public double Souls { get; private set; }

        /// <summary>Quantas vezes o jogador renasceu.</summary>
        public int Rebirths { get; private set; }

        /// <summary>Soma as Almas de um Renascer e conta mais um renascimento.</summary>
        internal void RegisterRebirth(double soulsGained)
        {
            Souls = SaturatingMath.Add(Souls, Math.Max(0d, soulsGained));
            if (Rebirths < int.MaxValue)
            {
                Rebirths++;
            }
        }

        /// <summary>Define o estado direto (usado ao carregar o save). Negativos viram zero.</summary>
        internal void Restore(double souls, int rebirths)
        {
            Souls = Math.Max(0d, SaturatingMath.Finite(souls));
            Rebirths = Math.Max(0, rebirths);
        }
    }
}
