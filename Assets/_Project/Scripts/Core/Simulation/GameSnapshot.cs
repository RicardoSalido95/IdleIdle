using IdleIdle.Core.Attributes;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Retrato do progresso que precisa ser salvo. A camada Save converte isto de/para o arquivo,
    /// sem precisar mexer nos detalhes internos da simulação.
    /// </summary>
    /// <remarks>
    /// Os parâmetros opcionais vieram depois (chefes, Renascer, conquistas): zero ou nulo quer dizer
    /// "save antigo, sem o dado", e o <see cref="GameSimulation.Restore"/> deduz o valor mínimo coerente.
    /// </remarks>
    public readonly struct GameSnapshot
    {
        /// <summary>Cria o retrato.</summary>
        /// <param name="attributePoints">Pontos por atributo, na ordem de <see cref="HeroAttribute"/>. Nulo = nenhum.</param>
        /// <param name="experience">XP acumulado dentro do nível atual.</param>
        /// <param name="highestStage">Maior fase da jornada atual (0 = igual à fase atual).</param>
        /// <param name="isFarming">Se a fase estava em modo treino.</param>
        /// <param name="souls">Almas do Renascer.</param>
        /// <param name="rebirths">Quantas vezes renasceu.</param>
        /// <param name="monstersDefeated">Monstros derrotados no total.</param>
        /// <param name="bossesDefeated">Chefes derrotados no total.</param>
        /// <param name="highestStageEver">Maior fase de todas as jornadas (0 = deduzir).</param>
        /// <param name="highestLevelEver">Maior nível de todas as jornadas (0 = deduzir).</param>
        /// <param name="achievements">Conquistas desbloqueadas, na ordem do balanceamento. Nulo = nenhuma.</param>
        public GameSnapshot(
            int heroLevel,
            int stage,
            double gold,
            int[] attributePoints = null,
            double experience = 0d,
            int highestStage = 0,
            bool isFarming = false,
            double souls = 0d,
            int rebirths = 0,
            double monstersDefeated = 0d,
            int bossesDefeated = 0,
            int highestStageEver = 0,
            int highestLevelEver = 0,
            bool[] achievements = null)
        {
            HeroLevel = heroLevel;
            Stage = stage;
            Gold = gold;
            AttributePoints = attributePoints ?? new int[HeroAttributes.Count];
            Experience = experience;
            HighestStage = highestStage;
            IsFarming = isFarming;
            Souls = souls;
            Rebirths = rebirths;
            MonstersDefeated = monstersDefeated;
            BossesDefeated = bossesDefeated;
            HighestStageEver = highestStageEver;
            HighestLevelEver = highestLevelEver;
            Achievements = achievements ?? new bool[0];
        }

        /// <summary>Nível do herói.</summary>
        public int HeroLevel { get; }

        /// <summary>Fase atual.</summary>
        public int Stage { get; }

        /// <summary>Ouro.</summary>
        public double Gold { get; }

        /// <summary>Pontos comprados em cada atributo, na ordem de <see cref="HeroAttribute"/>.</summary>
        public int[] AttributePoints { get; }

        /// <summary>XP acumulado dentro do nível atual.</summary>
        public double Experience { get; }

        /// <summary>Maior fase alcançada na jornada atual (base das Almas). 0 = save antigo.</summary>
        public int HighestStage { get; }

        /// <summary>Se a fase estava em modo treino (chefe não é chamado).</summary>
        public bool IsFarming { get; }

        /// <summary>Almas do Renascer.</summary>
        public double Souls { get; }

        /// <summary>Quantas vezes o jogador renasceu.</summary>
        public int Rebirths { get; }

        /// <summary>Monstros derrotados no total.</summary>
        public double MonstersDefeated { get; }

        /// <summary>Chefes derrotados no total.</summary>
        public int BossesDefeated { get; }

        /// <summary>Maior fase de todas as jornadas. 0 = save antigo.</summary>
        public int HighestStageEver { get; }

        /// <summary>Maior nível de todas as jornadas. 0 = save antigo.</summary>
        public int HighestLevelEver { get; }

        /// <summary>Conquistas desbloqueadas, na ordem do balanceamento.</summary>
        public bool[] Achievements { get; }
    }
}
