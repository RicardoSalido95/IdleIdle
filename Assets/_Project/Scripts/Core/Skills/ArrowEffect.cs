namespace IdleIdle.Core.Skills
{
    /// <summary>
    /// O que uma flecha faz além do dano ao acertar. As flechas comuns não têm efeito; as das
    /// habilidades queimam ou congelam. A Presentation usa o valor para pintar a flecha.
    /// </summary>
    public enum ArrowEffect : byte
    {
        /// <summary>Flecha comum.</summary>
        None = 0,

        /// <summary>Flecha de fogo: deixa o monstro queimando.</summary>
        Fire = 1,

        /// <summary>Flecha de gelo: deixa o monstro lento.</summary>
        Frost = 2,
    }
}
