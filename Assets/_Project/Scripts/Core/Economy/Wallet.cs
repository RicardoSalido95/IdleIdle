using System;
using IdleIdle.Core.Common;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Economy
{
    /// <summary>
    /// Ouro do jogador. Todo ganho e gasto passa por aqui, e cada mudança dispara
    /// <see cref="GameEvents.GoldChanged"/>, para a UI atualizar só quando precisa.
    /// </summary>
    /// <remarks>
    /// Usa <c>double</c>. O ouro satura em <see cref="double.MaxValue"/> (cerca de 1,8 × 10^308) em vez
    /// de virar infinito: ouro infinito compraria pontos sem fim e viraria NaN ao gastar.
    /// Ver <c>docs/regras/numeros-grandes.md</c>.
    /// </remarks>
    public sealed class Wallet
    {
        private readonly GameEvents _events;

        /// <summary>Cria a carteira vazia.</summary>
        public Wallet(GameEvents events)
        {
            _events = events;
        }

        /// <summary>Ouro atual.</summary>
        public double Gold { get; private set; }

        /// <summary>Se há ouro suficiente para o valor informado.</summary>
        public bool CanAfford(double amount)
        {
            // Preço infinito ou NaN nunca é pagável (NaN falha em qualquer comparação).
            return amount >= 0d && amount <= double.MaxValue && Gold >= amount;
        }

        /// <summary>Soma ouro, saturando no máximo. Valores zero, negativos ou NaN são ignorados.</summary>
        public void Add(double amount)
        {
            // "!(> 0)" em vez de "<= 0": também recusa NaN, que falha em toda comparação.
            if (!(amount > 0d))
            {
                return;
            }

            Gold = SaturatingMath.Add(Gold, amount);
            _events.RaiseGoldChanged(Gold);
        }

        /// <summary>Gasta ouro, se houver o suficiente.</summary>
        /// <returns><c>true</c> se gastou; <c>false</c> se faltou ouro (nada muda).</returns>
        public bool TrySpend(double amount)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            Gold -= amount;
            _events.RaiseGoldChanged(Gold);
            return true;
        }

        /// <summary>
        /// Define o ouro direto (usado ao carregar o save). Negativo ou NaN vira zero; infinito vira o máximo.
        /// </summary>
        internal void Restore(double gold)
        {
            Gold = Math.Max(0d, SaturatingMath.Finite(gold));
            _events.RaiseGoldChanged(Gold);
        }
    }
}
