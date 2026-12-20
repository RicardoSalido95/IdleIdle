using System;
using IdleIdle.Core.Achievements;

namespace IdleIdle.Core.Config
{
    /// <summary>Uma conquista: o que medir, a meta e o bônus permanente que ela dá.</summary>
    [Serializable]
    public struct AchievementDefinition
    {
        /// <summary>O que a conquista mede (abates, chefes, fase, nível, renascimentos).</summary>
        public AchievementKind Kind;

        /// <summary>Valor que o contador precisa alcançar.</summary>
        public double Target;

        /// <summary>Bônus de dano e ouro dado para sempre ao desbloquear, em fração (0,02 = +2%).</summary>
        public double Bonus;
    }

    /// <summary>
    /// Lista de conquistas do jogo. A ordem é a do save (o índice identifica a conquista): acrescentar
    /// sempre no fim. Regra em <c>docs/regras/conquistas.md</c>.
    /// </summary>
    [Serializable]
    public struct AchievementConfig
    {
        /// <summary>Conquistas, na ordem em que aparecem e são salvas.</summary>
        public AchievementDefinition[] Definitions;

        /// <summary>Quantas conquistas existem (0 se a lista não foi preenchida).</summary>
        public readonly int Count => Definitions == null ? 0 : Definitions.Length;
    }
}
