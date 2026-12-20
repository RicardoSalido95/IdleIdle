using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Aplica o Roubo de vida depois de um acerto do herói, venha ele da flecha (ProjectileSystem) ou do
    /// golpe instantâneo (CombatSystem), para os dois caminhos curarem igual.
    /// </summary>
    internal static class LifeStealRule
    {
        /// <summary>
        /// Cura o herói pela fração do dano causado e avisa a UI. Herói caído não volta a viver por uma
        /// flecha que ainda estava no ar.
        /// </summary>
        /// <param name="hero">Herói que acertou.</param>
        /// <param name="damageDealt">Dano que tirou vida do monstro (sem o excesso além da vida dele).</param>
        /// <param name="events">Eventos da simulação, para disparar <see cref="GameEvents.HeroHealed"/>.</param>
        public static void Apply(HeroState hero, float damageDealt, GameEvents events)
        {
            if (!hero.IsAlive)
            {
                return;
            }

            float heal = LifeStealFormula.Heal(damageDealt, hero.Stats.LifeSteal, hero.Health, hero.Stats.MaxHealth);
            if (heal <= 0f)
            {
                return;
            }

            hero.Health += heal;
            events.RaiseHeroHealed(heal);
        }
    }
}
