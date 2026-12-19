using System.Numerics;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Hero
{
    /// <summary>
    /// Estado do herói (o boneco do jogador) a cada tick.
    /// </summary>
    /// <remarks>
    /// Campos públicos de propósito: os sistemas (movimento, combate) leem e escrevem aqui em todo
    /// tick, e propriedades só adicionariam ruído. É classe porque existe um único herói; os
    /// inimigos, que são muitos, ficam em structs dentro de um array (ver <c>EnemyBuffer</c>).
    /// </remarks>
    public sealed class HeroState
    {
        /// <summary>Posição no mundo, em unidades do mundo.</summary>
        public Vector2 Position;

        /// <summary>Posição no tick anterior; a Presentation interpola entre as duas para o movimento ficar suave.</summary>
        public Vector2 PreviousPosition;

        /// <summary>Vida atual.</summary>
        public float Health;

        /// <summary>Nível atual.</summary>
        public int Level = HeroLevelFormula.FirstLevel;

        /// <summary>XP acumulado dentro do nível atual (zera, guardando a sobra, ao subir de nível).</summary>
        public double Experience;

        /// <summary>Pontos de atributo comprados pelo jogador.</summary>
        public readonly AttributePoints Attributes = new AttributePoints();

        /// <summary>Atributos de combate atuais (nível + pontos de atributo).</summary>
        public CombatStats Stats;

        /// <summary>Segundos até o próximo ataque. Zero ou menos = pronto para atacar.</summary>
        public float AttackCooldown;

        /// <summary>Se o herói está de pé.</summary>
        public bool IsAlive => Health > 0f;

        /// <summary>Enche a vida até o máximo.</summary>
        public void RestoreFullHealth()
        {
            Health = Stats.MaxHealth;
        }
    }
}
