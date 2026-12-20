using System;

namespace IdleIdle.Core.Common
{
    /// <summary>
    /// Lista de tamanho fixo de structs, com acesso por referência. Mesma ideia do <c>EnemyBuffer</c> e
    /// do <c>ProjectileBuffer</c>, em versão genérica para estados novos (ex.: projéteis dos monstros).
    /// </summary>
    /// <remarks>
    /// O array é criado uma vez com a capacidade máxima e nunca cresce: zero alocação no tick.
    /// Remover troca o item pelo último (O(1)), então a ordem não é preservada; dentro de laço,
    /// percorrer de trás para frente.
    /// </remarks>
    /// <typeparam name="T">Struct guardado.</typeparam>
    public sealed class FixedBuffer<T> where T : struct
    {
        private readonly T[] _items;

        /// <summary>Cria o buffer com capacidade fixa (no mínimo 1).</summary>
        public FixedBuffer(int capacity)
        {
            _items = new T[Math.Max(1, capacity)];
        }

        /// <summary>Quantos itens existem agora.</summary>
        public int Count { get; private set; }

        /// <summary>Máximo de itens que cabem.</summary>
        public int Capacity => _items.Length;

        /// <summary>Se não cabe mais nenhum item.</summary>
        public bool IsFull => Count >= _items.Length;

        /// <summary>Acesso por referência ao item do índice (0 até <see cref="Count"/> − 1).</summary>
        public ref T this[int index]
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

        /// <summary>Adiciona um item. Devolve <c>false</c> se o buffer estava cheio.</summary>
        public bool TryAdd(in T item)
        {
            if (IsFull)
            {
                return false;
            }

            _items[Count] = item;
            Count++;
            return true;
        }

        /// <summary>Remove trocando pelo último.</summary>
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

        /// <summary>Remove todos os itens.</summary>
        public void Clear()
        {
            Array.Clear(_items, 0, Count);
            Count = 0;
        }
    }
}
