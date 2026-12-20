namespace IdleIdle.Core.Achievements
{
    /// <summary>O que uma conquista mede. O valor numérico vai no balanceamento: não reordenar.</summary>
    public enum AchievementKind
    {
        /// <summary>Monstros derrotados no total (inclui chefes e os abates do ganho offline).</summary>
        MonstersDefeated = 0,

        /// <summary>Chefes derrotados no total.</summary>
        BossesDefeated = 1,

        /// <summary>Maior fase já alcançada, somando todas as jornadas.</summary>
        StageReached = 2,

        /// <summary>Maior nível do herói já alcançado, somando todas as jornadas.</summary>
        HeroLevel = 3,

        /// <summary>Quantas vezes o jogador renasceu.</summary>
        Rebirths = 4,
    }
}
