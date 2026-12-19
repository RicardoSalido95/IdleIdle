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
        public GameSnapshot(int heroLevel, int stage, double gold, int[] attributePoints = null)
        {
            HeroLevel = heroLevel;
            Stage = stage;
            Gold = gold;
            AttributePoints = attributePoints ?? new int[HeroAttributes.Count];
        }

        /// <summary>Nível do herói.</summary>
        public int HeroLevel { get; }

        /// <summary>Fase atual.</summary>
        public int Stage { get; }

        /// <summary>Ouro.</summary>
        public double Gold { get; }

        /// <summary>Pontos gastos em cada atributo, na ordem de <see cref="HeroAttribute"/>.</summary>
        public int[] AttributePoints { get; }
    }
}
