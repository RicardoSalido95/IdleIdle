namespace IdleIdle.Core.Enemies
{
    /// <summary>
    /// Tipos de monstro com comportamento próprio. O valor é o índice do tipo na lista
    /// <c>EnemyVarietyConfig.Kinds</c> e também o índice da aparência na Presentation (lista
    /// <c>_looks</c> do prefab <c>Enemy</c>). Regra em <c>docs/regras/inimigos.md</c>.
    /// </summary>
    public enum EnemyKind
    {
        /// <summary>Monstro comum (Orc): atributos base, ataca de perto.</summary>
        Common = 0,

        /// <summary>Tanque (Ogro): muita vida, lento, bate forte e devagar, vale mais.</summary>
        Tank = 1,

        /// <summary>Rápido (Goblin): pouca vida, corre e ataca depressa.</summary>
        Fast = 2,

        /// <summary>Atirador (Orc lançador): fica longe e arremessa projéteis no herói.</summary>
        Ranged = 3,
    }
}
