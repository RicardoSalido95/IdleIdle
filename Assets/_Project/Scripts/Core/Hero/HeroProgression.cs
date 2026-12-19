using IdleIdle.Core.Attributes;
using IdleIdle.Core.Config;
using IdleIdle.Core.Economy;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Hero
{
    /// <summary>
    /// Evolução do herói: comprar níveis com ouro, distribuir pontos de atributo e recalcular os
    /// atributos de combate. Regras em <c>docs/regras/progressao.md</c> e <c>docs/regras/atributos.md</c>.
    /// </summary>
    public sealed class HeroProgression
    {
        private readonly HeroConfig _config;
        private readonly AttributeConfig _attributeConfig;
        private readonly HeroState _hero;
        private readonly Wallet _wallet;
        private readonly GameEvents _events;

        /// <summary>Cria a progressão ligada ao herói e à carteira.</summary>
        public HeroProgression(HeroConfig config, AttributeConfig attributeConfig, HeroState hero, Wallet wallet, GameEvents events)
        {
            _config = config;
            _attributeConfig = attributeConfig;
            _hero = hero;
            _wallet = wallet;
            _events = events;
        }

        /// <summary>Custo em ouro do próximo nível.</summary>
        public double NextLevelCost => HeroLevelFormula.LevelUpCost(_config, _hero.Level);

        /// <summary>Se o jogador tem ouro para o próximo nível.</summary>
        public bool CanLevelUp => _wallet.CanAfford(NextLevelCost);

        /// <summary>Pontos de atributo ganhos e ainda não gastos.</summary>
        public int AvailableAttributePoints =>
            AttributeFormula.TotalPoints(_attributeConfig, _hero.Level) - _hero.Attributes.TotalSpent;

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

        /// <summary>Tenta colocar um ponto no atributo informado.</summary>
        /// <returns><c>true</c> se gastou; <c>false</c> se não havia ponto livre.</returns>
        public bool TrySpendAttributePoint(HeroAttribute attribute)
        {
            if (AvailableAttributePoints <= 0)
            {
                return false;
            }

            _hero.Attributes.Add(attribute);
            RecalculateStats();
            _events.RaiseAttributesChanged();
            return true;
        }

        /// <summary>
        /// Define o nível direto (usado ao carregar o save) e recalcula os atributos.
        /// </summary>
        internal void SetLevel(int level)
        {
            _hero.Level = level < HeroLevelFormula.FirstLevel ? HeroLevelFormula.FirstLevel : level;
            RecalculateStats();
            _events.RaiseHeroLevelChanged(_hero.Level);
            _events.RaiseAttributesChanged(); // nível novo = pontos novos
        }

        /// <summary>
        /// Define os pontos gastos a partir do save. Se o save tiver mais pontos do que o nível dá
        /// (balanceamento mudou), todos os pontos são devolvidos para o jogador redistribuir.
        /// </summary>
        internal void RestoreAttributes(int[] points)
        {
            _hero.Attributes.Restore(points);
            if (AvailableAttributePoints < 0)
            {
                _hero.Attributes.Clear();
            }

            RecalculateStats();
            _events.RaiseAttributesChanged();
        }

        private void RecalculateStats()
        {
            float previousMaxHealth = _hero.Stats.MaxHealth;
            var levelStats = HeroLevelFormula.StatsForLevel(_config, _hero.Level);
            _hero.Stats = AttributeFormula.Apply(levelStats, _hero.Attributes, _attributeConfig);

            // A vida ganha (nível ou ponto em Vida) entra na vida atual também; assim melhorar o
            // herói no meio da luta ajuda na hora, em vez de só aumentar o teto.
            _hero.Health += _hero.Stats.MaxHealth - previousMaxHealth;
        }
    }
}
