using System;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Lista de tamanho fixo com as flechas em voo. Mesma ideia do <c>EnemyBuffer</c>: indexador por
    /// <c>ref</c>, array criado uma vez (zero alocação no tick) e remoção trocando pelo último.
    /// </summary>
    public sealed class ProjectileBuffer
    {
        private readonly ProjectileState[] _items;

        /// <summary>Cria o buffer com capacidade fixa (no mínimo 1).</summary>
        public ProjectileBuffer(int capacity)
        {
            _items = new ProjectileState[Math.Max(1, capacity)];
        }

        /// <summary>Quantas flechas estão no ar.</summary>
        public int Count { get; private set; }

        /// <summary>Se não cabe mais nenhuma flecha.</summary>
        public bool IsFull => Count >= _items.Length;

        /// <summary>Acesso por referência à flecha no índice (0 até <see cref="Count"/> − 1).</summary>
        public ref ProjectileState this[int index]
        {
            get
            {
                if ((uint)index >= (uint)Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return ref _items[index];
            }
        }

        /// <summary>Adiciona uma flecha. Devolve <c>false</c> se o buffer estava cheio.</summary>
        public bool TryAdd(in ProjectileState projectile)
        {
            if (IsFull)
            {
                return false;
            }

            _items[Count] = projectile;
            Count++;
            return true;
        }

        /// <summary>Remove trocando pelo último. Dentro de laço, percorrer de trás para frente.</summary>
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
    }
}
