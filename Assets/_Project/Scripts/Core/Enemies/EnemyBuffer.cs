using System;

namespace IdleIdle.Core.Enemies
{
    /// <summary>
    /// Lista de tamanho fixo com os inimigos vivos.
    /// </summary>
    /// <remarks>
    /// Por que não <c>List&lt;EnemyState&gt;</c>: o indexador de List devolve uma cópia do struct,
    /// então não dá para alterar o inimigo no lugar. Aqui o indexador devolve <c>ref</c>.
    /// O array é criado uma vez com a capacidade máxima e nunca cresce: zero alocação no tick.
    /// Remover troca o item pelo último (O(1)), então a ordem dos inimigos não é preservada.
    /// </remarks>
    public sealed class EnemyBuffer
    {
        private readonly EnemyState[] _items;

        /// <summary>Cria o buffer com capacidade fixa.</summary>
        /// <param name="capacity">Máximo de inimigos ao mesmo tempo (no mínimo 1).</param>
        public EnemyBuffer(int capacity)
        {
            _items = new EnemyState[Math.Max(1, capacity)];
        }

        /// <summary>Quantos inimigos existem agora.</summary>
        public int Count { get; private set; }

        /// <summary>Máximo de inimigos que cabem.</summary>
        public int Capacity => _items.Length;

        /// <summary>Se não cabe mais nenhum inimigo.</summary>
        public bool IsFull => Count >= _items.Length;

        /// <summary>Acesso por referência ao inimigo no índice informado (0 até <see cref="Count"/> − 1).</summary>
        public ref EnemyState this[int index]
        {
            get
            {
                // Cast para uint cobre índice negativo e índice grande numa comparação só.
                if ((uint)index >= (uint)Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return ref _items[index];
            }
        }

        /// <summary>Adiciona um inimigo.</summary>
        /// <returns><c>false</c> se o buffer estava cheio.</returns>
        public bool TryAdd(in EnemyState enemy)
        {
            if (IsFull)
            {
                return false;
            }

            _items[Count] = enemy;
            Count++;
            return true;
        }

        /// <summary>
        /// Remove o inimigo do índice trocando-o pelo último. Cuidado ao remover dentro de um laço:
        /// percorra de trás para frente.
        /// </summary>
        public void RemoveAt(int index)
        {
            if ((uint)index >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            Count--;
            _items[index] = _items[Count];
            _items[Count] = default;
        }

        /// <summary>Remove todos os inimigos.</summary>
        public void Clear()
        {
            Array.Clear(_items, 0, Count);
            Count = 0;
        }
    }
}
