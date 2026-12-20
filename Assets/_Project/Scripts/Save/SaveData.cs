using System;

namespace IdleIdle.Save
{
    /// <summary>
    /// Formato do arquivo de save (gravado em JSON). Só dados, sem regra.
    /// </summary>
    /// <remarks>
    /// Ao mudar os campos, subir <see cref="SaveMapper.CurrentVersion"/> e tratar saves antigos
    /// no <see cref="SaveMapper"/>. Campo que não existe no arquivo chega com o valor padrão (0, false,
    /// nulo). Fluxo em <c>docs/fluxos/inicializacao-e-save.md</c>.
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

        /// <summary>Maior fase da jornada atual (desde a versão 4; 0 = deduzir da fase atual).</summary>
        public int HighestStage;

        /// <summary>Se a fase estava em modo treino (desde a versão 4).</summary>
        public bool IsFarming;

        /// <summary>Almas do Renascer (desde a versão 4).</summary>
        public double Souls;

        /// <summary>Quantas vezes renasceu (desde a versão 4).</summary>
        public int Rebirths;

        /// <summary>Monstros derrotados no total (desde a versão 4).</summary>
        public double MonstersDefeated;

        /// <summary>Chefes derrotados no total (desde a versão 4).</summary>
        public int BossesDefeated;

        /// <summary>Maior fase de todas as jornadas (desde a versão 4; 0 = deduzir).</summary>
        public int HighestStageEver;

        /// <summary>Maior nível de todas as jornadas (desde a versão 4; 0 = deduzir).</summary>
        public int HighestLevelEver;

        /// <summary>Conquistas desbloqueadas, na ordem do balanceamento (desde a versão 4).</summary>
        public bool[] Achievements;

        /// <summary>
        /// Se o uso automático das habilidades foi desligado. Sem o campo (saves anteriores às
        /// habilidades), o JsonUtility deixa falso: o automático começa ligado. Não mudou a versão.
        /// </summary>
        public bool SkillsManual;

        /// <summary>
        /// Velocidade do jogo (1 a 3). Sem o campo (saves anteriores), o JsonUtility deixa 0, que a
        /// simulação lê como 1x. Não mudou a versão.
        /// </summary>
        public int GameSpeed;

        /// <summary>Quando foi salvo, em ticks de <see cref="DateTime"/> UTC. Base do ganho offline.</summary>
        public long SavedAtUtcTicks;
    }
}
