namespace IdleIdle.Core.Attributes
{
    /// <summary>
    /// Quantidades especiais para comprar pontos de atributo em lote
    /// (<see cref="Hero.HeroProgression.TryBuyAttributePoints"/>). Regra em <c>docs/regras/atributos.md</c>.
    /// </summary>
    public static class AttributeSpendAmounts
    {
        /// <summary>
        /// Pede "o máximo possível": como a compra leva no máximo o que o ouro paga
        /// (<see cref="Formulas.AttributeCostFormula.ClampToAffordable"/>), o maior <c>int</c> compra tudo o que der.
        /// </summary>
        public const int All = int.MaxValue;
    }
}
