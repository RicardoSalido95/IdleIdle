using System;

namespace IdleIdle.Save
{
    /// <summary>
    /// Formato do arquivo de save (gravado em JSON). Só dados, sem regra.
    /// </summary>
    /// <remarks>
    /// Ao mudar os campos, subir <see cref="SaveMapper.CurrentVersion"/> e tratar saves antigos
    /// no <see cref="SaveMapper"/>. Fluxo em <c>docs/fluxos/inicializacao-e-save.md</c>.
    /// </remarks>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>Versão do formato, para migrar saves antigos.</summary>
        public int Version;

        /// <summary>Nível do herói.</summary>
        public int HeroLevel;

        /// <summary>Fase atual.</summary>
        public int Stage;

        /// <summary>Ouro.</summary>
        public double Gold;

        /// <summary>
        /// Pontos comprados em cada atributo, na ordem de <c>HeroAttribute</c> (desde a versão 2).
        /// Saves da versão 1 não têm o campo: chega nulo e vira "nenhum ponto".
        /// </summary>
        public int[] AttributePoints;

        /// <summary>
        /// XP acumulado dentro do nível atual (desde a versão 3). Saves antigos não têm o campo: chega 0.
        /// </summary>
        public double Experience;

        /// <summary>Quando foi salvo, em ticks de <see cref="DateTime"/> UTC. Base do ganho offline.</summary>
        public long SavedAtUtcTicks;
    }
}
