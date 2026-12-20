using System;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;

namespace IdleIdle.Core.Skills
{
    /// <summary>
    /// Aplica o efeito de uma flecha especial no monstro atingido (queimar ou deixar lento), venha ela
    /// voando (ProjectileSystem) ou entrando na hora (sem espaço para mais flechas no ar).
    /// </summary>
    internal static class SkillEffects
    {
        /// <summary>
        /// Coloca o efeito no monstro. Um efeito novo do mesmo tipo renova a duração e fica com o mais
        /// forte (não soma: dois tiros de fogo não queimam em dobro).
        /// </summary>
        /// <param name="target">Monstro atingido.</param>
        /// <param name="effect">Efeito da flecha.</param>
        /// <param name="config">Balanceamento das habilidades.</param>
        /// <param name="heroAttack">Ataque atual do herói (base do dano da queimadura).</param>
        public static void Apply(ref EnemyState target, ArrowEffect effect, in SkillConfig config, float heroAttack)
        {
            if (!target.IsAlive)
            {
                return;
            }

            switch (effect)
            {
                case ArrowEffect.Fire:
                    ApplyBurn(ref target, config, heroAttack);
                    break;
                case ArrowEffect.Frost:
                    ApplySlow(ref target, config);
                    break;
            }
        }

        private static void ApplyBurn(ref EnemyState target, in SkillConfig config, float heroAttack)
        {
            if (!(config.BurnDuration > 0f))
            {
                return;
            }

            // A queimadura passa pela defesa como um golpe comum, mas nunca é crítica.
            float attack = SkillFormula.SkillAttack(heroAttack, config.BurnDamagePerSecondMultiplier);
            float damagePerSecond = DamageFormula.Calculate(attack, target.Stats.Defense, false, 1f);
            if (!target.IsBurning)
            {
                target.BurnTickTimer = config.BurnTickInterval; // primeiro pulso um intervalo depois do impacto
            }

            target.BurnDamagePerSecond = Math.Max(target.IsBurning ? target.BurnDamagePerSecond : 0f, damagePerSecond);
            target.BurnRemaining = config.BurnDuration;
        }

        private static void ApplySlow(ref EnemyState target, in SkillConfig config)
        {
            if (!(config.SlowDuration > 0f))
            {
                return;
            }

            float factor = SkillFormula.SlowFactor(config.SlowFraction);
            target.SlowSpeedFactor = target.IsSlowed ? Math.Min(target.SlowSpeedFactor, factor) : factor;
            target.SlowRemaining = config.SlowDuration;
        }
    }
}
