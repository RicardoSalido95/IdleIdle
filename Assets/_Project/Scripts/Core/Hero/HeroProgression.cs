using System;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Economy;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Hero
{
    /// <summary>
    /// Evolução do herói: XP dos abates sobe o nível, ouro compra pontos de atributo, e os atributos
    /// de combate são recalculados. Regras em <c>docs/regras/progressao.md</c> e <c>docs/regras/atributos.md</c>.
    /// </summary>
    public sealed class HeroProgression
    {
        // Proteção contra um XP absurdo (ou XP necessário zerado no balanceamento) travar o tick
        // subindo de nível para sempre. Bem acima do que um abate normal dá.
        private const int MaxLevelsPerGain = 1000;

        private readonly HeroConfig _config;
        private readonly AttributeConfig _attributeConfig;
        private readonly PassiveConfig _passives;
        private readonly HeroState _hero;
        private readonly Wallet _wallet;
        private readonly GameEvents _events;

        // Bônus permanente (Almas × conquistas) que multiplica o ataque. Ver BonusFormula.
        private double _bonusMultiplier = BonusFormula.None;

        /// <summary>Cria a progressão ligada ao herói e à carteira.</summary>
        /// <param name="passives">Passivas do arqueiro (preço, nível que libera e máximo de pontos). Padrão: nenhuma.</param>
        public HeroProgression(HeroConfig config, AttributeConfig attributeConfig, HeroState hero, Wallet wallet, GameEvents events, PassiveConfig passives = default)
        {
            _config = config;
            _attributeConfig = attributeConfig;
            _passives = passives;
            _hero = hero;
            _wallet = wallet;
            _events = events;
        }

        /// <summary>XP necessário para sair do nível atual.</summary>
        public double ExperienceToNextLevel => HeroLevelFormula.ExperienceToNextLevel(_config, _hero.Level);

        /// <summary>Quanto da barra de XP está cheio, de 0 a 1.</summary>
        public float ExperienceFraction
        {
            get
            {
                double required = ExperienceToNextLevel;
                return required > 0d ? (float)Math.Clamp(_hero.Experience / required, 0d, 1d) : 0f;
            }
        }

        /// <summary>
        /// Soma XP e sobe de nível quantas vezes a barra encher; a sobra fica no nível novo.
        /// Valores zero ou negativos são ignorados.
        /// </summary>
        /// <returns>Quantos níveis subiu.</returns>
        public int AddExperience(double amount)
        {
            if (!(amount > 0d))
            {
                return 0;
            }

            // Saturada: XP infinito faria "infinito − infinito" ao subir de nível e o XP viraria NaN.
            _hero.Experience = SaturatingMath.Add(_hero.Experience, amount);
            int levelsGained = 0;
            double required = ExperienceToNextLevel;
            // XP necessário infinito (nível altíssimo) = barra que não enche mais; o nível para ali.
            while (required > 0d && required <= double.MaxValue && _hero.Experience >= required
                   && levelsGained < MaxLevelsPerGain && _hero.Level < HeroLevelFormula.MaxLevel)
            {
                _hero.Experience -= required;
                _hero.Level++;
                levelsGained++;
                required = ExperienceToNextLevel;
            }

            if (levelsGained > 0)
            {
                RecalculateStats();
                _events.RaiseHeroLevelChanged(_hero.Level);
                _events.RaiseAttributesChanged(); // o bônus do nível muda os valores da aba
            }

            _events.RaiseExperienceChanged();
            return levelsGained;
        }

        /// <summary>
        /// Preço em ouro de comprar <paramref name="requested"/> pontos no atributo agora, já limitado
        /// ao que o ouro paga (para <see cref="AttributeSpendAmounts.All"/>, o preço do máximo possível).
        /// Se não der para pagar nem um ponto, devolve o preço do próximo ponto (para mostrar no botão).
        /// </summary>
        /// <param name="count">Quantos pontos esse preço compra (0 se não dá para pagar nenhum).</param>
        public double PurchaseCost(HeroAttribute attribute, int requested, out int count)
        {
            AttributeCostConfig cost = CostFor(attribute);
            int owned = _hero.Attributes.Get(attribute);
            // Limitado também ao que cabe no atributo: com ouro gigante (ou preço fixo) o "Máx"
            // compraria mais pontos do que um int guarda. Passiva trancada ou no máximo: nada cabe.
            int affordable = Math.Min(
                AttributeCostFormula.MaxAffordable(cost, owned, _wallet.Gold),
                RemainingCapacity(attribute));
            count = AttributeCostFormula.ClampToAffordable(requested, affordable);
            if (count == 0)
            {
                // Pedido fixo (+10, +100) mostra o preço do lote; "Máx" sem ouro mostra o de 1 ponto.
                int shown = requested == AttributeSpendAmounts.All ? 1 : Math.Max(1, requested);
                return AttributeCostFormula.TotalCost(cost, owned, shown);
            }

            return AttributeCostFormula.TotalCost(cost, owned, count);
        }

        /// <summary>Se o ouro paga pelo menos um ponto no atributo.</summary>
        public bool CanBuyAttribute(HeroAttribute attribute)
        {
            AttributeCostConfig cost = CostFor(attribute);
            return RemainingCapacity(attribute) > 0
                && _wallet.CanAfford(AttributeCostFormula.NextCost(cost, _hero.Attributes.Get(attribute)));
        }

        /// <summary>
        /// Se o atributo pode receber pontos agora. Atributos comuns: sempre. Passivas: só a partir do nível que
        /// as libera (e se existem no balanceamento).
        /// </summary>
        public bool IsUnlocked(HeroAttribute attribute)
        {
            return !PassiveConfig.IsPassive(attribute) || PassiveFormula.IsUnlocked(_passives.For(attribute), _hero.Level);
        }

        /// <summary>Nível do herói que libera o atributo (1 para os atributos comuns).</summary>
        public int UnlockLevel(HeroAttribute attribute)
        {
            return PassiveConfig.IsPassive(attribute) ? _passives.For(attribute).UnlockLevel : HeroLevelFormula.FirstLevel;
        }

        /// <summary>Se o atributo tem teto de pontos e já chegou nele (só as passivas têm teto).</summary>
        public bool IsMaxed(HeroAttribute attribute)
        {
            return PassiveConfig.IsPassive(attribute)
                && _hero.Attributes.Get(attribute) >= _passives.For(attribute).MaxRank;
        }

        // Preço: atributos comuns no AttributeConfig; passivas no PassiveConfig.
        private AttributeCostConfig CostFor(HeroAttribute attribute)
        {
            return PassiveConfig.IsPassive(attribute) ? _passives.For(attribute).Cost : _attributeConfig.CostFor(attribute);
        }

        // Quantos pontos ainda cabem: o limite do int para todos e, nas passivas, o teto e o nível que libera.
        private int RemainingCapacity(HeroAttribute attribute)
        {
            int capacity = _hero.Attributes.RemainingCapacity(attribute);
            if (!PassiveConfig.IsPassive(attribute))
            {
                return capacity;
            }

            int ranks = PassiveFormula.RemainingRanks(_passives.For(attribute), _hero.Attributes.Get(attribute), _hero.Level);
            return Math.Min(capacity, ranks);
        }

        /// <summary>
        /// Compra pontos no atributo com ouro (botões +1/+10/+100/Máx). Se pedir mais do que o ouro
        /// paga, compra o que der; <see cref="AttributeSpendAmounts.All"/> compra o máximo possível.
        /// </summary>
        /// <returns>Quantos pontos foram comprados (0 se faltou ouro até para um).</returns>
        public int TryBuyAttributePoints(HeroAttribute attribute, int requested)
        {
            double price = PurchaseCost(attribute, requested, out int count);
            if (count == 0 || !_wallet.TrySpend(price))
            {
                return 0;
            }

            // Um recálculo e um evento para o lote inteiro, não um por ponto.
            _hero.Attributes.Add(attribute, count);
            RecalculateStats();
            _events.RaiseAttributesChanged();
            return count;
        }

        /// <summary>
        /// Define nível e XP direto (usado ao carregar o save) e recalcula os atributos.
        /// Nível menor que 1 vira 1; XP negativo vira zero.
        /// </summary>
        internal void SetLevel(int level, double experience = 0d)
        {
            _hero.Level = level < HeroLevelFormula.FirstLevel ? HeroLevelFormula.FirstLevel : level;
            _hero.Experience = experience > 0d ? experience : 0d;
            RecalculateStats();
            _events.RaiseHeroLevelChanged(_hero.Level);
            _events.RaiseExperienceChanged();
        }

        /// <summary>Define os pontos comprados a partir do save. Negativos viram zero.</summary>
        internal void RestoreAttributes(int[] points)
        {
            _hero.Attributes.Restore(points);
            RecalculateStats();
            _events.RaiseAttributesChanged();
        }

        /// <summary>
        /// Troca o bônus permanente (Almas × conquistas) e recalcula os atributos. Avisa a tela só se mudou.
        /// </summary>
        internal void SetBonusMultiplier(double multiplier)
        {
            if (multiplier == _bonusMultiplier)
            {
                return;
            }

            _bonusMultiplier = multiplier;
            RecalculateStats();
            _events.RaiseAttributesChanged();
        }

        /// <summary>
        /// Jornada nova (Renascer): nível 1, XP zerado e nenhum ponto de atributo. O bônus permanente fica.
        /// </summary>
        internal void ResetForRebirth()
        {
            _hero.Attributes.Clear();
            SetLevel(HeroLevelFormula.FirstLevel);
            _hero.RestoreFullHealth();
            _events.RaiseAttributesChanged();
        }

        // Atributos = (iniciais + pontos comprados) × bônus do nível × bônus permanente (só ataque).
        private void RecalculateStats()
        {
            float previousMaxHealth = _hero.Stats.MaxHealth;
            var withPoints = AttributeFormula.Apply(_config.BaseStats, _hero.Attributes, _attributeConfig);
            var withLevel = HeroLevelFormula.ApplyLevelBonus(withPoints, _config, _hero.Level);
            _hero.Stats = BonusFormula.ApplyToHero(withLevel, _bonusMultiplier);

            // A vida ganha (nível ou ponto em Vida) entra na vida atual também; assim melhorar o
            // herói no meio da luta ajuda na hora, em vez de só aumentar o teto.
            // Soma saturada e presa ao máximo: com vida perto do maior float a soma viraria infinito.
            _hero.Health = Math.Min(SaturatingMath.Add(_hero.Health, _hero.Stats.MaxHealth - previousMaxHealth), _hero.Stats.MaxHealth);
        }
    }
}
