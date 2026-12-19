namespace IdleIdle.Core.Attributes
{
    /// <summary>
    /// Atributos em que o jogador distribui pontos. O valor numérico é o índice no array de pontos
    /// (<see cref="AttributePoints"/>) e no save, então não mudar a ordem: só acrescentar no fim.
    /// Regra em <c>docs/regras/atributos.md</c>.
    /// </summary>
    public enum HeroAttribute
    {
        /// <summary>Força: aumenta o ataque.</summary>
        Strength = 0,

        /// <summary>Vida: aumenta a vida máxima.</summary>
        Vitality = 1,

        /// <summary>Defesa: reduz o dano recebido.</summary>
        Defense = 2,

        /// <summary>Velocidade de ataque: mais ataques por segundo.</summary>
        AttackSpeed = 3,
    }

    /// <summary>Informações gerais sobre <see cref="HeroAttribute"/>.</summary>
    public static class HeroAttributes
    {
        /// <summary>Quantos atributos existem. Tamanho do array de pontos.</summary>
        public const int Count = 4;
    }
}
