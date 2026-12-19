using IdleIdle.Core.Attributes;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Retrato do progresso que precisa ser salvo. A camada Save converte isto de/para o arquivo,
    /// sem precisar mexer nos detalhes internos da simulação.
    /// </summary>
    public readonly struct GameSnapshot
    {
        /// <summary>Cria o retrato.</summary>
        /// <param name="attributePoints">Pontos por atributo, na ordem de <see cref="HeroAttribute"/>. Nulo = nenhum.</param>
        /// <param name="experience">XP acumulado dentro do nível atual.</param>
        public GameSnapshot(int heroLevel, int stage, double gold, int[] attributePoints = null, double experience = 0d)
        {
            HeroLevel = heroLevel;
            Stage = stage;
            Gold = gold;
            AttributePoints = attributePoints ?? new int[HeroAttributes.Count];
            Experience = experience;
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
    }
}
