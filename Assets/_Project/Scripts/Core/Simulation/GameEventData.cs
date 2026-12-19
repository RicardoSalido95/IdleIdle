namespace IdleIdle.Core.Simulation
{
    // Dados dos eventos de GameEvents. São readonly structs: disparar um evento não aloca memória
    // (Action<T> com struct não faz boxing) e quem recebe não consegue alterar o dado.

    /// <summary>Um inimigo acabou de nascer.</summary>
    public readonly struct EnemySpawnedEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemySpawnedEvent(int enemyId) { EnemyId = enemyId; }

        /// <summary>Identificador único do inimigo.</summary>
        public int EnemyId { get; }
    }

    /// <summary>O herói acertou um inimigo.</summary>
    public readonly struct EnemyHitEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyHitEvent(int enemyId, float damage, bool isCritical)
        {
            EnemyId = enemyId;
            Damage = damage;
            IsCritical = isCritical;
        }

        /// <summary>Inimigo atingido.</summary>
        public int EnemyId { get; }

        /// <summary>Dano causado.</summary>
        public float Damage { get; }

        /// <summary>Se o golpe foi crítico.</summary>
        public bool IsCritical { get; }
    }

    /// <summary>Um inimigo atingiu o herói.</summary>
    public readonly struct HeroHitEvent
    {
        /// <summary>Cria o evento.</summary>
        public HeroHitEvent(int attackerId, float damage, bool isCritical)
        {
            AttackerId = attackerId;
            Damage = damage;
            IsCritical = isCritical;
        }

        /// <summary>Inimigo que atacou.</summary>
        public int AttackerId { get; }

        /// <summary>Dano causado.</summary>
        public float Damage { get; }

        /// <summary>Se o golpe foi crítico.</summary>
        public bool IsCritical { get; }
    }

    /// <summary>Um inimigo foi derrotado e deu recompensa.</summary>
    public readonly struct EnemyDiedEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyDiedEvent(int enemyId, double goldReward)
        {
            EnemyId = enemyId;
            GoldReward = goldReward;
        }

        /// <summary>Inimigo derrotado.</summary>
        public int EnemyId { get; }

        /// <summary>Ouro ganho.</summary>
        public double GoldReward { get; }
    }

    /// <summary>Um inimigo saiu do mundo sem ser derrotado (ex.: o herói caiu e a fase reiniciou).</summary>
    public readonly struct EnemyDespawnedEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyDespawnedEvent(int enemyId) { EnemyId = enemyId; }

        /// <summary>Inimigo removido.</summary>
        public int EnemyId { get; }
    }
}
