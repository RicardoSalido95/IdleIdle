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

        /// <summary>Precisão: mais chance de acerto crítico.</summary>
        Precision = 4,

        /// <summary>Golpe fatal: crítico causa mais dano.</summary>
        CritDamage = 5,

        /// <summary>Roubo de vida: cura uma parte do dano causado.</summary>
        LifeSteal = 6,

        /// <summary>Ganância: mais ouro por monstro.</summary>
        Greed = 7,
        /// <summary>Passiva Tiro múltiplo: chance de soltar uma segunda flecha (ver <c>docs/regras/passivas.md</c>).</summary>
        MultiShot = 8,
        /// <summary>Passiva Flecha perfurante: chance de a flecha atravessar e acertar o monstro de trás.</summary>
        Piercing = 9,
        /// <summary>Passiva Ricochete: chance de a flecha quicar para outro monstro perto.</summary>
        Ricochet = 10,
    }

    /// <summary>Informações gerais sobre <see cref="HeroAttribute"/>.</summary>
    public static class HeroAttributes
    {
        /// <summary>Quantos atributos existem. Tamanho do array de pontos.</summary>
        public const int Count = 11;
    }
}
