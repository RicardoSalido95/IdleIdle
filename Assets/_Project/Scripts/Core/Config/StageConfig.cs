using System;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Regras das fases: quando avançar e como os inimigos aparecem.
    /// Ver <c>docs/regras/progressao.md</c> e <c>docs/regras/inimigos.md</c>.
    /// </summary>
    [Serializable]
    public struct StageConfig
    {
        /// <summary>Inimigos que o herói precisa derrotar para ir à próxima fase.</summary>
        public int KillsToAdvance;

        /// <summary>Máximo de inimigos vivos ao mesmo tempo. Também é a capacidade fixa do buffer de inimigos.</summary>
        public int MaxAliveEnemies;

        /// <summary>Segundos entre o nascimento de dois inimigos.</summary>
        public float SpawnIntervalSeconds;

        /// <summary>Distância à frente do herói (para a direita), em unidades do mundo, em que os inimigos nascem.</summary>
        public float SpawnDistance;

        /// <summary>Variação sorteada somada à distância de nascimento (0 a este valor), para os monstros não nascerem empilhados.</summary>
        public float SpawnSpread;

        /// <summary>Quantas fases seguidas usam o mesmo cenário. Ver <see cref="Formulas.BiomeFormula"/>.</summary>
        public int StagesPerBiome;
    }
}
