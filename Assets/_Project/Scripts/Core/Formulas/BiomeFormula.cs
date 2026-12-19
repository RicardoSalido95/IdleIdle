namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Qual cenário (bioma) aparece em cada fase. Documentado em <c>docs/regras/cenario.md</c>.
    /// </summary>
    public static class BiomeFormula
    {
        /// <summary>
        /// Índice do bioma da fase, girando entre os biomas disponíveis.
        /// <para>bioma = piso((fase − 1) / fasesPorBioma) mod quantidadeDeBiomas</para>
        /// </summary>
        /// <param name="stage">Fase atual (começa em 1).</param>
        /// <param name="stagesPerBiome">Quantas fases seguidas usam o mesmo bioma (mínimo 1).</param>
        /// <param name="biomeCount">Quantos biomas existem (mínimo 1). Vem da arte disponível.</param>
        public static int BiomeForStage(int stage, int stagesPerBiome, int biomeCount)
        {
            if (biomeCount <= 1)
            {
                return 0;
            }

            int perBiome = stagesPerBiome < 1 ? 1 : stagesPerBiome;
            int stageIndex = stage < 1 ? 0 : stage - 1;
            return stageIndex / perBiome % biomeCount;
        }
    }
}
