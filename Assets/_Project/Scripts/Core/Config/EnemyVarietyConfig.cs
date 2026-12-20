using System;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Um tipo de monstro: quando aparece, com que frequência e como muda os atributos do monstro comum
    /// da fase. Multiplicadores zero ou negativos valem 1 (sem mudança), para um campo esquecido no
    /// asset não criar monstro de vida zero. Regra em <c>docs/regras/inimigos.md</c>.
    /// </summary>
    [Serializable]
    public struct EnemyKindConfig
    {
        /// <summary>Peso no sorteio do tipo (relativo aos outros tipos liberados). Zero = nunca aparece.</summary>
        public float SpawnWeight;

        /// <summary>Primeira fase em que o tipo pode aparecer (1 = desde o começo).</summary>
        public int FirstStage;

        /// <summary>Multiplicador da vida (2,5 = 2,5× a vida do monstro comum da fase).</summary>
        public float HealthMultiplier;

        /// <summary>Multiplicador do ataque.</summary>
        public float AttackMultiplier;

        /// <summary>Multiplicador da velocidade de movimento.</summary>
        public float MoveSpeedMultiplier;

        /// <summary>Multiplicador dos ataques por segundo.</summary>
        public float AttackSpeedMultiplier;

        /// <summary>Alcance do ataque, em unidades do mundo. Zero = o alcance do monstro comum.</summary>
        public float AttackRange;

        /// <summary>
        /// Velocidade do projétil que o monstro arremessa. Zero = ataque corpo a corpo (dano na hora).
        /// Maior que zero = o dano só entra quando o projétil chega no herói.
        /// </summary>
        public float ProjectileSpeed;

        /// <summary>Multiplicador do ouro e do XP que o monstro dá ao morrer.</summary>
        public double RewardMultiplier;
    }

    /// <summary>
    /// Lista dos tipos de monstro, na ordem de <see cref="Enemies.EnemyKind"/>. Vazia = monstros sem
    /// comportamento próprio (o tipo só muda a aparência, sorteado entre <c>EnemyConfig.KindCount</c>).
    /// </summary>
    [Serializable]
    public struct EnemyVarietyConfig
    {
        /// <summary>Tipos de monstro; o índice é o tipo (<see cref="Enemies.EnemyKind"/>).</summary>
        public EnemyKindConfig[] Kinds;

        /// <summary>Quantos tipos com comportamento existem (0 se a lista não foi preenchida).</summary>
        public int Count => Kinds != null ? Kinds.Length : 0;
    }
}
