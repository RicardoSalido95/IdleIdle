using System;
using IdleIdle.Core.Attributes;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento de uma habilidade passiva do arqueiro: em que nível do herói libera, até quantos pontos
    /// sobe, quanta chance cada ponto dá, quanto dano a flecha extra causa e quanto custa em ouro.
    /// Regra em <c>docs/regras/passivas.md</c>.
    /// </summary>
    [Serializable]
    public struct PassiveSkillConfig
    {
        /// <summary>Nível do herói a partir do qual dá para comprar pontos (antes disso fica trancada).</summary>
        public int UnlockLevel;

        /// <summary>Máximo de pontos. Com 0 a passiva não existe (nada para comprar).</summary>
        public int MaxRank;

        /// <summary>Chance somada por ponto (0,05 = +5 pontos percentuais). A chance nunca passa de 100%.</summary>
        public float ChancePerRank;

        /// <summary>Fração do dano da flecha original que a flecha extra (ou desviada) causa (0,5 = metade).</summary>
        public float DamageFactor;

        /// <summary>Preço em ouro de cada ponto (mesma fórmula dos atributos).</summary>
        public AttributeCostConfig Cost;
    }

    /// <summary>
    /// Balanceamento das três passivas do arqueiro: Tiro múltiplo, Flecha perfurante e Ricochete.
    /// Fórmulas em <see cref="Formulas.PassiveFormula"/> e em <c>docs/regras/passivas.md</c>.
    /// </summary>
    [Serializable]
    public struct PassiveConfig
    {
        /// <summary>Tiro múltiplo: chance de cada disparo soltar uma segunda flecha em outro monstro.</summary>
        public PassiveSkillConfig MultiShot;

        /// <summary>Flecha perfurante: chance de a flecha atravessar o monstro e acertar o de trás.</summary>
        public PassiveSkillConfig Piercing;

        /// <summary>Ricochete: chance de a flecha quicar para o monstro mais perto depois de acertar.</summary>
        public PassiveSkillConfig Ricochet;

        /// <summary>Distância máxima (unidades do mundo) entre o monstro atravessado e o de trás.</summary>
        public float PierceReach;

        /// <summary>Distância máxima (unidades do mundo) do quique do Ricochete.</summary>
        public float RicochetRadius;

        /// <summary>Quantas vezes uma flecha pode quicar, no máximo (cada quique sorteia a chance de novo).</summary>
        public int MaxRicochets;

        /// <summary>Se o atributo é uma das passivas (as demais são atributos comuns).</summary>
        public static bool IsPassive(HeroAttribute attribute)
        {
            return attribute == HeroAttribute.MultiShot
                || attribute == HeroAttribute.Piercing
                || attribute == HeroAttribute.Ricochet;
        }

        /// <summary>Balanceamento da passiva informada.</summary>
        public readonly PassiveSkillConfig For(HeroAttribute attribute)
        {
            switch (attribute)
            {
                case HeroAttribute.MultiShot: return MultiShot;
                case HeroAttribute.Piercing: return Piercing;
                case HeroAttribute.Ricochet: return Ricochet;
                default: throw new ArgumentOutOfRangeException(nameof(attribute), attribute, "não é uma passiva");
            }
        }
    }
}
