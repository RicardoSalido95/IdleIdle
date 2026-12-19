using System;
using IdleIdle.Core.Config;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Preço em ouro dos pontos de atributo. Cada atributo tem o seu preço, que cresce a cada ponto
    /// comprado nele (progressão geométrica). Funções puras. Documentado em <c>docs/regras/atributos.md</c>.
    /// </summary>
    public static class AttributeCostFormula
    {
        /// <summary>
        /// Preço do próximo ponto, tendo <paramref name="owned"/> pontos no atributo.
        /// <para>preço(n) = preçoBase × crescimento^n</para>
        /// </summary>
        public static double NextCost(in AttributeCostConfig config, int owned)
        {
            return config.BaseCost * Math.Pow(config.Growth, Math.Max(0, owned));
        }

        /// <summary>
        /// Preço de comprar <paramref name="count"/> pontos seguidos, tendo <paramref name="owned"/>.
        /// Soma da progressão geométrica:
        /// <para>total = preço(n) × (crescimento^k − 1) / (crescimento − 1)</para>
        /// <para>(com crescimento = 1: total = preço(n) × k)</para>
        /// </summary>
        /// <remarks>Fórmula fechada em vez de laço: "+100" ou "Máx" custam o mesmo que "+1" para calcular.</remarks>
        public static double TotalCost(in AttributeCostConfig config, int owned, int count)
        {
            if (count <= 0)
            {
                return 0d;
            }

            double first = NextCost(config, owned);
            if (IsFlat(config.Growth))
            {
                return first * count;
            }

            return first * (Math.Pow(config.Growth, count) - 1d) / (config.Growth - 1d);
        }

        /// <summary>
        /// Quantos pontos dá para comprar com o ouro informado. Inverte a soma geométrica:
        /// <para>k = piso(log(1 + ouro × (crescimento − 1) / preço(n)) / log(crescimento))</para>
        /// </summary>
        /// <remarks>
        /// O logaritmo em ponto flutuante pode errar por um na borda (ouro exatamente igual ao total);
        /// por isso o resultado é conferido com <see cref="TotalCost"/> e ajustado em ±1.
        /// </remarks>
        public static int MaxAffordable(in AttributeCostConfig config, int owned, double gold)
        {
            double first = NextCost(config, owned);
            if (gold <= 0d || first <= 0d || double.IsNaN(first) || double.IsInfinity(first))
            {
                return 0;
            }

            double estimate = IsFlat(config.Growth)
                ? Math.Floor(gold / first)
                : Math.Floor(Math.Log(1d + gold * (config.Growth - 1d) / first) / Math.Log(config.Growth));
            int count = (int)Math.Clamp(estimate, 0d, int.MaxValue - 1d);

            while (count > 0 && TotalCost(config, owned, count) > gold)
            {
                count--;
            }

            while (count < int.MaxValue - 1 && TotalCost(config, owned, count + 1) <= gold)
            {
                count++;
            }

            return count;
        }

        /// <summary>
        /// Quantos pontos uma compra leva de fato: o pedido, limitado ao que o ouro paga.
        /// <para>comprados = limitar(pedido, 0, podePagar)</para>
        /// </summary>
        /// <remarks>
        /// Pedir mais do que dá para pagar compra o que dá (pedir +10 podendo pagar 3 compra 3), em vez de
        /// recusar: os botões +10/+100 nunca travam, e "Máx" é só um pedido grande
        /// (<see cref="Attributes.AttributeSpendAmounts.All"/>).
        /// </remarks>
        public static int ClampToAffordable(int requested, int affordable)
        {
            if (requested <= 0 || affordable <= 0)
            {
                return 0;
            }

            return Math.Min(requested, affordable);
        }

        // Crescimento 1 (ou quase) é preço fixo: a fórmula geométrica dividiria por zero.
        private static bool IsFlat(double growth)
        {
            const double FlatTolerance = 1e-9;
            return Math.Abs(growth - 1d) < FlatTolerance;
        }
    }
}
