namespace IdleIdle.Core.Skills
{
    /// <summary>
    /// Habilidades ativas do arqueiro. O valor numérico é o índice nos arrays de recarga e a ordem dos
    /// botões na tela (e das teclas 1 a 4 no PC), então só acrescentar no fim.
    /// Regra em <c>docs/regras/habilidades.md</c>.
    /// </summary>
    public enum SkillId
    {
        /// <summary>Chuva de flechas: dano em área em volta do monstro mais próximo.</summary>
        ArrowRain = 0,

        /// <summary>Flecha de fogo: dano forte e o monstro fica queimando por alguns segundos.</summary>
        FireArrow = 1,

        /// <summary>Flecha de gelo: dano e o monstro fica lento (anda e ataca mais devagar).</summary>
        FrostArrow = 2,

        /// <summary>Foco do caçador: por alguns segundos o herói ataca mais rápido e acerta mais críticos.</summary>
        HunterFocus = 3,
    }

    /// <summary>Constantes da lista de habilidades.</summary>
    public static class HeroSkills
    {
        /// <summary>Quantas habilidades existem (tamanho dos arrays indexados por <see cref="SkillId"/>).</summary>
        public const int Count = 4;
    }
}
