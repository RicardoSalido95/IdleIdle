using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Achievements
{
    /// <summary>
    /// Confere as conquistas quando algum contador muda e desbloqueia as que bateram a meta.
    /// Regra em <c>docs/regras/conquistas.md</c>.
    /// </summary>
    public sealed class AchievementSystem
    {
        private readonly GameWorld _world;
        private readonly GameEvents _events;

        /// <summary>Cria o sistema.</summary>
        public AchievementSystem(GameWorld world, GameEvents events)
        {
            _world = world;
            _events = events;
        }

        /// <summary>
        /// Confere as conquistas se algum contador mudou desde a última vez. Lista pequena, percorrida
        /// sem alocar; só roda quando há mudança (marca "sujo" dos contadores).
        /// </summary>
        /// <returns>Quantas conquistas foram desbloqueadas agora.</returns>
        public int Check()
        {
            LifetimeStats stats = _world.Lifetime;
            if (!stats.IsDirty)
            {
                return 0;
            }

            stats.ClearDirty();
            AchievementProgress progress = _world.Achievements;
            int rebirths = _world.Prestige.Rebirths;
            int unlockedNow = 0;
            for (int i = 0; i < progress.Count; i++)
            {
                if (progress.IsUnlocked(i))
                {
                    continue;
                }

                var definition = progress.Definition(i);
                if (stats.ValueFor(definition.Kind, rebirths) >= definition.Target && progress.Unlock(i))
                {
                    unlockedNow++;
                    _events.RaiseAchievementUnlocked(i);
                }
            }

            return unlockedNow;
        }
    }
}
