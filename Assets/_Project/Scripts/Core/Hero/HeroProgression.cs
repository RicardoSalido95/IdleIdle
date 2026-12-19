using IdleIdle.Core.Config;
using IdleIdle.Core.Economy;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Hero
{
    /// <summary>
    /// Evolução do herói: comprar níveis com ouro e aplicar os atributos de cada nível.
    /// Regra em <c>docs/regras/progressao.md</c>.
    /// </summary>
    public sealed class HeroProgression
    {
        private readonly HeroConfig _config;
        private readonly HeroState _hero;
        private readonly Wallet _wallet;
        private readonly GameEvents _events;

        /// <summary>Cria a progressão ligada ao herói e à carteira.</summary>
        public HeroProgression(HeroConfig config, HeroState hero, Wallet wallet, GameEvents events)
        {
            _config = config;
            _hero = hero;
            _wallet = wallet;
            _events = events;
        }

        /// <summary>Custo em ouro do próximo nível.</summary>
        public double NextLevelCost => HeroLevelFormula.LevelUpCost(_config, _hero.Level);

        /// <summary>Se o jogador tem ouro para o próximo nível.</summary>
        public bool CanLevelUp => _wallet.CanAfford(NextLevelCost);

        /// <summary>
        /// Tenta comprar um nível. Gasta o ouro, sobe o nível e atualiza os atributos.
        /// </summary>
        /// <returns><c>true</c> se comprou; <c>false</c> se faltou ouro.</returns>
        public bool TryLevelUp()
        {
            if (!_wallet.TrySpend(NextLevelCost))
            {
                return false;
            }

            SetLevel(_hero.Level + 1);
            return true;
        }

        /// <summary>
        /// Define o nível direto (usado ao carregar o save) e recalcula os atributos.
        /// </summary>
        internal void SetLevel(int level)
        {
            float previousMaxHealth = _hero.Stats.MaxHealth;
            _hero.Level = level < HeroLevelFormula.FirstLevel ? HeroLevelFormula.FirstLevel : level;
            _hero.Stats = HeroLevelFormula.StatsForLevel(_config, _hero.Level);

            // A vida ganha com o nível entra na vida atual também; assim subir de nível
            // no meio da luta ajuda na hora, em vez de só aumentar o teto.
            _hero.Health += _hero.Stats.MaxHealth - previousMaxHealth;
            _events.RaiseHeroLevelChanged(_hero.Level);
        }
    }
}
