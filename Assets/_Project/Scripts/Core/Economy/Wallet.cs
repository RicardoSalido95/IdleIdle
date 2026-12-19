using System;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Economy
{
    /// <summary>
    /// Ouro do jogador. Todo ganho e gasto passa por aqui, e cada mudança dispara
    /// <see cref="GameEvents.GoldChanged"/>, para a UI atualizar só quando precisa.
    /// </summary>
    /// <remarks>
    /// Usa <c>double</c> por enquanto. Quando os valores passarem do que double aguenta com
    /// precisão, trocar por um tipo de número grande próprio (ver README, "Números grandes").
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
            return amount >= 0d && Gold >= amount;
        }

        /// <summary>Soma ouro. Valores zero ou negativos são ignorados.</summary>
        public void Add(double amount)
        {
            if (amount <= 0d)
            {
                return;
            }

            Gold += amount;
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

        /// <summary>Define o ouro direto (usado ao carregar o save). Negativo vira zero.</summary>
        internal void Restore(double gold)
        {
            Gold = Math.Max(0d, gold);
            _events.RaiseGoldChanged(Gold);
        }
    }
}
