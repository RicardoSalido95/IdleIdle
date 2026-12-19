using System;

namespace IdleIdle.Core.Attributes
{
    /// <summary>
    /// Pontos que o jogador já colocou em cada atributo do herói. Quantos pontos existem para gastar
    /// é calculado pelo nível (ver <see cref="Formulas.AttributeFormula"/>); aqui fica só o que foi gasto.
    /// </summary>
    public sealed class AttributePoints
    {
        /// <summary>
        /// Máximo de pontos num atributo. Dividido pelo número de atributos para que o
        /// <see cref="TotalSpent"/> (soma de todos) também caiba num <c>int</c> sem estourar.
        /// </summary>
        public const int MaxPerAttribute = int.MaxValue / HeroAttributes.Count;

        private readonly int[] _spent = new int[HeroAttributes.Count];

        /// <summary>Total de pontos gastos em todos os atributos.</summary>
        public int TotalSpent { get; private set; }

        /// <summary>Pontos gastos no atributo informado.</summary>
        public int Get(HeroAttribute attribute)
        {
            return _spent[(int)attribute];
        }

        /// <summary>Quantos pontos ainda cabem no atributo antes de <see cref="MaxPerAttribute"/>.</summary>
        public int RemainingCapacity(HeroAttribute attribute)
        {
            return MaxPerAttribute - _spent[(int)attribute];
        }

        /// <summary>
        /// Soma pontos no atributo, até <see cref="MaxPerAttribute"/>. A checagem de ouro (e de
        /// quantidade positiva) é de quem chama.
        /// </summary>
        internal void Add(HeroAttribute attribute, int amount)
        {
            int added = Math.Min(amount, RemainingCapacity(attribute));
            _spent[(int)attribute] += added;
            TotalSpent += added;
        }

        /// <summary>Zera todos os atributos.</summary>
        internal void Clear()
        {
            Array.Clear(_spent, 0, _spent.Length);
            TotalSpent = 0;
        }

        /// <summary>
        /// Define os pontos a partir do save. Valores negativos viram zero e acima do máximo viram
        /// <see cref="MaxPerAttribute"/>; um array menor (save
        /// antigo, antes de um atributo existir) deixa os atributos que faltam em zero.
        /// </summary>
        internal void Restore(int[] points)
        {
            Clear();
            if (points == null)
            {
                return;
            }

            int count = Math.Min(points.Length, _spent.Length);
            for (int i = 0; i < count; i++)
            {
                int value = Math.Clamp(points[i], 0, MaxPerAttribute);
                _spent[i] = value;
                TotalSpent += value;
            }
        }

        /// <summary>Cópia dos pontos, na ordem de <see cref="HeroAttribute"/>, para o save.</summary>
        public int[] ToArray()
        {
            return (int[])_spent.Clone();
        }
    }
}
