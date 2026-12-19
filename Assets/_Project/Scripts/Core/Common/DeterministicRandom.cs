namespace IdleIdle.Core.Common
{
    /// <summary>
    /// Gerador de números pseudoaleatórios determinístico (algoritmo xorshift32).
    /// </summary>
    /// <remarks>
    /// O Core não usa <c>UnityEngine.Random</c> nem <c>System.Random</c>: com a mesma semente a
    /// sequência é sempre a mesma, o que deixa os testes reproduzíveis. É uma classe (e não um
    /// struct) para que todos os sistemas compartilhem o mesmo estado sem cópias acidentais.
    /// Não aloca memória ao gerar números.
    /// </remarks>
    public sealed class DeterministicRandom
    {
        // Semente usada quando recebemos 0: o xorshift fica preso em 0 para sempre se começar nele.
        private const uint FallbackSeed = 0x9E3779B9u;

        // NextFloat usa os 24 bits mais altos: é a precisão exata de um float na faixa [0, 1).
        private const int FloatBits = 24;
        private const float FloatScale = 1f / (1 << FloatBits);

        private uint _state;

        /// <summary>Cria o gerador com a semente informada.</summary>
        /// <param name="seed">Semente. Zero é trocado por uma semente fixa interna.</param>
        public DeterministicRandom(uint seed)
        {
            _state = seed == 0 ? FallbackSeed : seed;
        }

        /// <summary>Próximo número inteiro sem sinal, cobrindo toda a faixa de <c>uint</c>.</summary>
        public uint NextUInt()
        {
            // Deslocamentos 13, 17 e 5: trio clássico do xorshift32 (Marsaglia, 2003), período 2^32 − 1.
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Próximo número decimal na faixa [0, 1).</summary>
        public float NextFloat()
        {
            return (NextUInt() >> (32 - FloatBits)) * FloatScale;
        }

        /// <summary>Próximo inteiro na faixa [0, <paramref name="maxExclusive"/>). Devolve 0 se o limite for 1 ou menos.</summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 1)
            {
                return 0;
            }

            // Módulo tem um viés mínimo (2^32 não é múltiplo do limite), irrelevante para poucos valores.
            return (int)(NextUInt() % (uint)maxExclusive);
        }

        /// <summary>Próximo número decimal na faixa [<paramref name="min"/>, <paramref name="max"/>).</summary>
        public float Range(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }
    }
}
