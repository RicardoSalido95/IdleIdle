using System;
using IdleIdle.Core.Skills;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento das habilidades ativas: nível em que cada uma libera, recarga e força.
    /// Os danos são multiplicadores do ataque atual do herói (2 = duas vezes o ataque), então as
    /// habilidades crescem sozinhas junto com o herói.
    /// Fórmulas em <see cref="Formulas.SkillFormula"/> e regra em <c>docs/regras/habilidades.md</c>.
    /// </summary>
    [Serializable]
    public struct SkillConfig
    {
        /// <summary>Nível do herói em que a Chuva de flechas libera.</summary>
        public int ArrowRainUnlockLevel;

        /// <summary>Segundos de recarga da Chuva de flechas.</summary>
        public float ArrowRainCooldown;

        /// <summary>Dano da Chuva em cada monstro atingido, em vezes o ataque do herói.</summary>
        public float ArrowRainDamageMultiplier;

        /// <summary>Raio da Chuva em volta do monstro mais próximo, em unidades do mundo.</summary>
        public float ArrowRainRadius;

        /// <summary>Nível do herói em que a Flecha de fogo libera.</summary>
        public int FireArrowUnlockLevel;

        /// <summary>Segundos de recarga da Flecha de fogo.</summary>
        public float FireArrowCooldown;

        /// <summary>Dano do impacto da Flecha de fogo, em vezes o ataque do herói.</summary>
        public float FireArrowDamageMultiplier;

        /// <summary>Dano por segundo da queimadura, em vezes o ataque do herói.</summary>
        public float BurnDamagePerSecondMultiplier;

        /// <summary>Segundos que o monstro fica queimando.</summary>
        public float BurnDuration;

        /// <summary>Intervalo entre os danos da queimadura (cada um mostra um número na tela).</summary>
        public float BurnTickInterval;

        /// <summary>Nível do herói em que a Flecha de gelo libera.</summary>
        public int FrostArrowUnlockLevel;

        /// <summary>Segundos de recarga da Flecha de gelo.</summary>
        public float FrostArrowCooldown;

        /// <summary>Dano do impacto da Flecha de gelo, em vezes o ataque do herói.</summary>
        public float FrostArrowDamageMultiplier;

        /// <summary>Quanto o gelo tira da velocidade do monstro (0,5 = anda e ataca na metade da velocidade).</summary>
        public float SlowFraction;

        /// <summary>Segundos que o monstro fica lento.</summary>
        public float SlowDuration;

        /// <summary>Nível do herói em que o Foco do caçador libera.</summary>
        public int HunterFocusUnlockLevel;

        /// <summary>Segundos de recarga do Foco do caçador (contados a partir do uso).</summary>
        public float HunterFocusCooldown;

        /// <summary>Segundos que o Foco dura.</summary>
        public float HunterFocusDuration;

        /// <summary>Ataques por segundo a mais durante o Foco, em fração (1 = o dobro).</summary>
        public float HunterFocusAttackSpeedBonus;

        /// <summary>Chance de crítico somada durante o Foco (0,25 = +25 pontos percentuais).</summary>
        public float HunterFocusCritChanceBonus;

        /// <summary>Nível do herói em que a habilidade libera.</summary>
        public readonly int UnlockLevelFor(SkillId skill)
        {
            switch (skill)
            {
                case SkillId.ArrowRain: return ArrowRainUnlockLevel;
                case SkillId.FireArrow: return FireArrowUnlockLevel;
                case SkillId.FrostArrow: return FrostArrowUnlockLevel;
                case SkillId.HunterFocus: return HunterFocusUnlockLevel;
                default: throw new ArgumentOutOfRangeException(nameof(skill), skill, null);
            }
        }

        /// <summary>Segundos de recarga da habilidade.</summary>
        public readonly float CooldownFor(SkillId skill)
        {
            switch (skill)
            {
                case SkillId.ArrowRain: return ArrowRainCooldown;
                case SkillId.FireArrow: return FireArrowCooldown;
                case SkillId.FrostArrow: return FrostArrowCooldown;
                case SkillId.HunterFocus: return HunterFocusCooldown;
                default: throw new ArgumentOutOfRangeException(nameof(skill), skill, null);
            }
        }
    }
}
