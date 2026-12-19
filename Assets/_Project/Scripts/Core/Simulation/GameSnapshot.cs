namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Retrato do progresso que precisa ser salvo. A camada Save converte isto de/para o arquivo,
    /// sem precisar mexer nos detalhes internos da simulação.
    /// </summary>
    public readonly struct GameSnapshot
    {
        /// <summary>Cria o retrato.</summary>
        public GameSnapshot(int heroLevel, int stage, double gold)
        {
            HeroLevel = heroLevel;
            Stage = stage;
            Gold = gold;
        }

        /// <summary>Nível do herói.</summary>
        public int HeroLevel { get; }

        /// <summary>Fase atual.</summary>
        public int Stage { get; }

        /// <summary>Ouro.</summary>
        public double Gold { get; }
    }
}
