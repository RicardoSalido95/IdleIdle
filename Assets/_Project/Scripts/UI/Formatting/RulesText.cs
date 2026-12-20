using System;
using System.Text;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;

namespace IdleIdle.UI.Formatting
{
    /// <summary>
    /// Monta o texto da tela "Como jogar" (ícone ⓘ do topo): como funcionam fases, ouro, XP e nível,
    /// atributos, dano e crítico, ganho offline e números abreviados. Usa rich text do TextMeshPro.
    /// Regra em <c>docs/regras/tela-de-regras.md</c>.
    /// </summary>
    /// <remarks>
    /// Os números (porcentagens, abates por fase, horas offline, habilidades) vêm do <see cref="GameConfig"/>, não
    /// estão escritos no texto: mudou o <c>GameBalance</c>, a explicação muda junto e nunca mente para
    /// o jogador. Monta uma vez só (ao ligar a tela), então alocar aqui não pesa.
    /// </remarks>
    public static class RulesText
    {
        /// <summary>Capacidade inicial sugerida para o <see cref="StringBuilder"/> do texto.</summary>
        public const int SuggestedCapacity = 8000;

        private const double Percent = 100d;
        private const int TenthsPerUnit = 10;
        private const char DecimalSeparator = '.';

        /// <summary>Escreve o texto completo das regras em <paramref name="builder"/> (limpa antes).</summary>
        public static void Build(StringBuilder builder, GameConfig config)
        {
            builder.Clear();
            AppendHero(builder);
            AppendStages(builder, config);
            AppendMonsters(builder, config.EnemyVariety);
            AppendGold(builder);
            AppendExperience(builder, config.Hero);
            AppendAttributes(builder, config.Attributes);
            AppendDamage(builder, config.Hero);
            AppendSkills(builder, config.Skills);
            AppendPassives(builder, config.Passives);
            AppendBosses(builder, config.Boss);
            AppendOffline(builder, config.Offline);
            AppendRebirth(builder, config.Prestige);
            AppendAchievements(builder);
            AppendNumbers(builder);
        }

        // Só aparece se alguma habilidade estiver ligada (recarga maior que zero); ver docs/regras/habilidades.md.
        // Passivas: só as que existem no balanceamento (máximo acima de zero).
        private static void AppendPassives(StringBuilder b, in PassiveConfig passives)
        {
            if (passives.MultiShot.MaxRank <= 0 && passives.Piercing.MaxRank <= 0 && passives.Ricochet.MaxRank <= 0)
            {
                return;
            }

            Title(b, "Passivas");
            b.Append("Compradas com ouro na aba de atributos, depois do nível que as libera. Cada ponto aumenta a chance; ");
            b.Append("elas funcionam sozinhas em todo disparo.\n");
            if (passives.MultiShot.MaxRank > 0)
            {
                PassiveLine(b, "Tiro múltiplo", passives.MultiShot);
                b.Append("solta uma segunda flecha no monstro mais perto com ");
                AppendPercent(b, passives.MultiShot.DamageFactor);
                b.Append(" do dano.\n");
            }

            if (passives.Piercing.MaxRank > 0)
            {
                PassiveLine(b, "Flecha perfurante", passives.Piercing);
                b.Append("a flecha atravessa e acerta o monstro de trás com ");
                AppendPercent(b, passives.Piercing.DamageFactor);
                b.Append(" do dano (uma vez por flecha).\n");
            }

            if (passives.Ricochet.MaxRank > 0)
            {
                PassiveLine(b, "Ricochete", passives.Ricochet);
                b.Append("a flecha quica para o monstro mais perto com ");
                AppendPercent(b, passives.Ricochet.DamageFactor);
                b.Append(" do dano, até ").Append(passives.MaxRicochets).Append(passives.MaxRicochets == 1 ? " vez" : " vezes").Append(".\n");
            }
        }

        // "• <b>Ricochete</b> (nível 30, +4% por ponto até 80%): "
        private static void PassiveLine(StringBuilder b, string name, in PassiveSkillConfig config)
        {
            b.Append("• <b>").Append(name).Append("</b> (nível ").Append(config.UnlockLevel).Append(", +");
            AppendPercent(b, config.ChancePerRank);
            b.Append(" por ponto até ");
            AppendPercent(b, PassiveFormula.Chance(config, config.MaxRank));
            b.Append("): ");
        }

        private static void AppendSkills(StringBuilder b, in SkillConfig skills)
        {
            if (skills.ArrowRainCooldown <= 0f && skills.FireArrowCooldown <= 0f
                && skills.FrostArrowCooldown <= 0f && skills.HunterFocusCooldown <= 0f)
            {
                return;
            }

            Title(b, "Habilidades");
            b.Append("O herói aprende habilidades ao subir de nível. Com <b>Auto</b> ligado ele usa cada uma assim que fica pronta; ");
            b.Append("desligue para usar na hora certa, tocando no botão (no PC, também pelas teclas 1 a 4).\n");
            if (skills.ArrowRainCooldown > 0f)
            {
                SkillLine(b, "Chuva de flechas", skills.ArrowRainUnlockLevel, skills.ArrowRainCooldown);
                b.Append("acerta todos os monstros perto do alvo com ");
                AppendPercent(b, skills.ArrowRainDamageMultiplier);
                b.Append(" do ataque.\n");
            }

            if (skills.FireArrowCooldown > 0f)
            {
                SkillLine(b, "Flecha de fogo", skills.FireArrowUnlockLevel, skills.FireArrowCooldown);
                AppendPercent(b, skills.FireArrowDamageMultiplier);
                b.Append(" do ataque e queima por ");
                AppendNumber(b, skills.BurnDuration);
                b.Append(" s.\n");
            }

            if (skills.FrostArrowCooldown > 0f)
            {
                SkillLine(b, "Flecha de gelo", skills.FrostArrowUnlockLevel, skills.FrostArrowCooldown);
                AppendPercent(b, skills.FrostArrowDamageMultiplier);
                b.Append(" do ataque e deixa o monstro ");
                AppendPercent(b, skills.SlowFraction);
                b.Append(" mais lento por ");
                AppendNumber(b, skills.SlowDuration);
                b.Append(" s.\n");
            }

            if (skills.HunterFocusCooldown > 0f)
            {
                SkillLine(b, "Foco do caçador", skills.HunterFocusUnlockLevel, skills.HunterFocusCooldown);
                b.Append("por ");
                AppendNumber(b, skills.HunterFocusDuration);
                b.Append(" s, +");
                AppendPercent(b, skills.HunterFocusAttackSpeedBonus);
                b.Append(" de velocidade de ataque e +");
                AppendPercent(b, skills.HunterFocusCritChanceBonus);
                b.Append(" de chance de crítico.\n");
            }
        }

        // "• <b>Nome</b> (nível 3, recarga 15 s): " — começo da linha de cada habilidade.
        private static void SkillLine(StringBuilder b, string name, int unlockLevel, float cooldown)
        {
            b.Append("• <b>").Append(name).Append("</b> (nível ").Append(unlockLevel).Append(", recarga ");
            AppendNumber(b, cooldown);
            b.Append(" s): ");
        }

        private static void AppendBosses(StringBuilder b, in BossConfig boss)
        {
            Title(b, "Chefes");
            b.Append("Com a meta de monstros cumprida aparece o <b>chefe</b> da fase: ");
            AppendNumber(b, boss.HealthMultiplier);
            b.Append("× a vida e ");
            AppendNumber(b, boss.AttackMultiplier);
            b.Append("× o ataque de um monstro comum, e vale ");
            AppendNumber(b, boss.RewardMultiplier);
            b.Append("× o ouro e o XP. Você tem <b>");
            AppendNumber(b, boss.TimeLimitSeconds);
            b.Append(" segundos</b> para derrotá-lo.\n");
            b.Append("Se o tempo acabar ou o herói cair, a fase entra em <b>treino</b>: o herói continua ganhando ouro e XP ");
            b.Append("na mesma fase. Ele tenta o chefe de novo sozinho quando ficar mais forte (nível ou atributo novo), ");
            b.Append("ou na hora em que você tocar em <b>Enfrentar chefe</b>.\n");
        }

        private static void AppendRebirth(StringBuilder b, in PrestigeConfig prestige)
        {
            Title(b, "Renascer");
            b.Append("A partir da <b>fase ").Append(prestige.UnlockStage).Append("</b> você pode renascer: a jornada volta à fase 1, ");
            b.Append("nível 1, sem ouro e sem pontos de atributo, e você ganha <b>Almas</b>. Quanto mais longe chegar, mais Almas. ");
            b.Append("Cada Alma dá <b>+");
            AppendPercent(b, prestige.BonusPerSoul);
            b.Append("</b> de dano e de ouro para sempre, então a jornada seguinte vai mais rápido e mais longe. ");
            b.Append("Renascer é opcional: só faça quando o herói empacar.\n");
        }

        private static void AppendAchievements(StringBuilder b)
        {
            Title(b, "Conquistas");
            b.Append("Derrotar monstros e chefes, chegar a fases e níveis novos e renascer desbloqueia <b>conquistas</b>. ");
            b.Append("Cada uma dá um bônus permanente de dano e ouro, que fica mesmo depois de renascer.\n");
        }

        private static void AppendHero(StringBuilder b)
        {
            Title(b, "O herói");
            b.Append("O arqueiro corre e atira sozinho no monstro mais próximo. Você não precisa tocar em nada para lutar: ");
            b.Append("o jogo joga sozinho, e você decide como gastar o ouro para deixá-lo mais forte.\n");
        }

        private static void AppendStages(StringBuilder b, GameConfig config)
        {
            EnemyConfig enemy = config.Enemy;
            Title(b, "Fases");
            b.Append("Derrote <b>").Append(config.Stage.KillsToAdvance).Append(" monstros</b> e o <b>chefe</b> da fase para passar de fase. A cada fase os monstros têm ");
            AppendGrowth(b, enemy.HealthGrowthPerStage);
            b.Append(" de vida e ");
            AppendGrowth(b, enemy.AttackGrowthPerStage);
            b.Append(" de ataque, e dão ");
            AppendGrowth(b, enemy.GoldGrowthPerStage);
            b.Append(" de ouro e ");
            AppendGrowth(b, enemy.ExperienceGrowthPerStage);
            b.Append(" de XP.\n");
            b.Append("Se o herói cair para monstros comuns, os abates da fase <b>recomeçam do zero</b>, mas você <b>não perde</b> ouro, XP nem nível.\n");
        }

        // Tipos de monstro com comportamento; só aparece se a lista do balanceamento estiver preenchida.
        // Ver docs/regras/inimigos.md.
        private static void AppendMonsters(StringBuilder b, in EnemyVarietyConfig variety)
        {
            if (variety.Count == 0)
            {
                return;
            }

            Title(b, "Monstros");
            b.Append("Com as fases aparecem monstros diferentes. Cada tipo muda o monstro comum da fase:\n");
            EnemyKindConfig[] kinds = variety.Kinds;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i].SpawnWeight > 0f)
                {
                    MonsterLine(b, (EnemyKind)i, kinds[i]);
                }
            }

            b.Append("Quem ataca de longe arremessa projéteis; o chefe da fase sempre luta de perto.\n");
        }

        private static void MonsterLine(StringBuilder b, EnemyKind kind, in EnemyKindConfig config)
        {
            b.Append("• <b>").Append(MonsterNames.Of(kind)).Append("</b>");
            if (config.FirstStage > 1)
            {
                b.Append(" (a partir da fase ").Append(config.FirstStage).Append(')');
            }

            b.Append(": ");
            int length = b.Length;
            AppendFactor(b, "vida", config.HealthMultiplier, length);
            AppendFactor(b, "ataque", config.AttackMultiplier, length);
            AppendTrait(b, config.MoveSpeedMultiplier, "anda mais rápido", "anda mais devagar", length);
            AppendTrait(b, config.AttackSpeedMultiplier, "ataca mais rápido", "ataca mais devagar", length);
            if (config.ProjectileSpeed > 0f)
            {
                Separator(b, length).Append("<b>ataca de longe</b>");
            }

            AppendFactor(b, "ouro e XP", config.RewardMultiplier, length);
            if (b.Length == length)
            {
                b.Append("o monstro comum");
            }

            b.Append(".\n");
        }

        // "vida ×2.5": só escreve quando o multiplicador muda alguma coisa (zero também vale 1 no Core).
        private static void AppendFactor(StringBuilder b, string label, double factor, int lineStart)
        {
            if (factor > 0d && Math.Abs(factor - 1d) > double.Epsilon)
            {
                Separator(b, lineStart).Append(label).Append(" ×");
                AppendNumber(b, factor);
            }
        }

        private static void AppendTrait(StringBuilder b, double factor, string faster, string slower, int lineStart)
        {
            if (factor > 0d && Math.Abs(factor - 1d) > double.Epsilon)
            {
                Separator(b, lineStart).Append(factor > 1d ? faster : slower);
            }
        }

        private static StringBuilder Separator(StringBuilder b, int lineStart)
        {
            return b.Length > lineStart ? b.Append(", ") : b;
        }

        private static void AppendGold(StringBuilder b)
        {
            Title(b, "Ouro");
            b.Append("Cada monstro derrotado dá ouro (o número dourado no canto do topo). ");
            b.Append("Gaste o ouro na aba <b>Atributos</b>, embaixo, para fortalecer o herói.\n");
        }

        private static void AppendExperience(StringBuilder b, in HeroConfig hero)
        {
            Title(b, "XP e nível");
            b.Append("Cada monstro dá XP, que voa até a barra azul do topo. Quando ela enche, o herói <b>sobe de nível sozinho</b>. ");
            b.Append("Cada nível dá ");
            AppendPercent(b, hero.AttackBonusPerLevel);
            b.Append(" de ataque e ");
            AppendPercent(b, hero.HealthBonusPerLevel);
            b.Append(" de vida. O próximo nível pede ");
            AppendGrowth(b, hero.ExperienceGrowth);
            b.Append(" de XP.\n");
        }

        private static void AppendAttributes(StringBuilder b, in AttributeConfig attributes)
        {
            Title(b, "Atributos");
            b.Append("• <b>Força</b>: cada ponto dá ");
            AppendGrowth(b, 1d + attributes.AttackGrowthPerStrength);
            b.Append(" de ataque <b>sobre o total</b>, então os pontos se multiplicam.\n");
            b.Append("• <b>Vida</b>: cada ponto dá ");
            AppendGrowth(b, 1d + attributes.HealthGrowthPerVitality);
            b.Append(" de vida máxima sobre o total e cura o que aumentou.\n");
            b.Append("• <b>Defesa</b>: +");
            AppendNumber(b, attributes.DefensePerPoint);
            b.Append(" por ponto. Com ");
            AppendNumber(b, DamageFormula.DefenseScale);
            b.Append(" de defesa o dano recebido cai pela metade.\n");
            b.Append("• <b>Vel. de ataque</b>: ");
            AppendGrowth(b, 1d + attributes.AttackSpeedPerPoint);
            b.Append(" de ataques por segundo, até ");
            AppendNumber(b, attributes.MaxAttacksPerSecond);
            b.Append(" por segundo.\n");
            b.Append("• <b>Precisão</b>: +");
            AppendPercent(b, attributes.CritChancePerPrecision);
            b.Append(" de chance de crítico por ponto, até ");
            AppendPercent(b, attributes.MaxCritChance);
            b.Append(".\n");
            b.Append("• <b>Golpe fatal</b>: o crítico causa +");
            AppendPercent(b, attributes.CritDamagePerPoint);
            b.Append(" do dano por ponto.\n");
            b.Append("• <b>Roubo de vida</b>: cada flecha cura ");
            AppendPercent(b, attributes.LifeStealPerPoint);
            b.Append(" do dano causado por ponto, até ");
            AppendPercent(b, attributes.MaxLifeSteal);
            b.Append(".\n");
            b.Append("• <b>Ganância</b>: +");
            AppendPercent(b, attributes.GoldBonusPerGreed);
            b.Append(" de ouro por ponto, também no ganho offline.\n");
            b.Append("Cada ponto deixa o próximo do mesmo atributo mais caro. Os botões <b>+1, +10, +100 e Máx</b> ");
            b.Append("escolhem quantos pontos cada toque compra; se o ouro não der, compra o que der.\n");
        }

        private static void AppendDamage(StringBuilder b, in HeroConfig hero)
        {
            Title(b, "Dano e crítico");
            b.Append("O dano de cada golpe é o ataque, reduzido pela defesa de quem apanha. ");
            b.Append("O herói tem ");
            AppendPercent(b, hero.BaseStats.CritChance);
            b.Append(" de chance de <b>crítico</b>, que causa ");
            AppendNumber(b, hero.BaseStats.CritMultiplier);
            b.Append("× o dano.\n");
            b.Append("Números na tela: <b>brancos</b> = dano normal, <color=#FFC726><b>dourados com !</b></color> = crítico, ");
            b.Append("<color=#FF5A4A><b>vermelhos</b></color> = dano que o herói recebeu.\n");
        }

        private static void AppendOffline(StringBuilder b, in OfflineConfig offline)
        {
            Title(b, "Ganho offline");
            b.Append("Com o jogo fechado o herói continua lutando. Ao voltar você recebe o ouro de até <b>");
            AppendNumber(b, offline.MaxOfflineHours);
            b.Append(offline.MaxOfflineHours == 1f ? " hora" : " horas");
            b.Append("</b> fora, com ");
            AppendPercent(b, offline.Efficiency);
            b.Append(" do que ganharia jogando, em ouro e em XP. A tela <b>Bem-vindo de volta</b> mostra o resumo.\n");
        }

        private static void AppendNumbers(StringBuilder b)
        {
            Title(b, "Números grandes");
            b.Append("K = mil, M = milhão, B = bilhão, T = trilhão. Depois vêm aa, ab, ac… e cada passo vale mil vezes o anterior.\n");
        }

        // Título de seção em dourado, com espaço antes (menos na primeira).
        private static void Title(StringBuilder b, string title)
        {
            if (b.Length > 0)
            {
                b.Append('\n');
            }

            b.Append("<color=#FFD159><b><size=115%>").Append(title).Append("</size></b></color>\n");
        }

        // Crescimento multiplicativo como porcentagem: 1,16 → "+16%".
        private static void AppendGrowth(StringBuilder b, double factor)
        {
            b.Append('+');
            AppendPercent(b, factor - 1d);
        }

        // Fração como porcentagem com até uma casa: 0,05 → "5%", 0,025 → "2.5%".
        internal static void AppendPercent(StringBuilder b, double fraction)
        {
            AppendNumber(b, fraction * Percent);
            b.Append('%');
        }

        // Número com até uma casa decimal, sem depender da cultura do aparelho (vírgula ou ponto).
        internal static void AppendNumber(StringBuilder b, double value)
        {
            long tenths = (long)Math.Round(value * TenthsPerUnit, MidpointRounding.AwayFromZero);
            NumberFormatter.AppendInteger(b, tenths / TenthsPerUnit);
            long fraction = Math.Abs(tenths % TenthsPerUnit);
            if (fraction != 0)
            {
                b.Append(DecimalSeparator).Append((char)('0' + fraction));
            }
        }
    }
}
