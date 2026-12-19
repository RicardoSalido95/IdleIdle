using System;
using System.Text;
using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;

namespace IdleIdle.UI.Formatting
{
    /// <summary>
    /// Monta o texto da tela "Como jogar" (ícone ⓘ do topo): como funcionam fases, ouro, XP e nível,
    /// atributos, dano e crítico, ganho offline e números abreviados. Usa rich text do TextMeshPro.
    /// Regra em <c>docs/regras/tela-de-regras.md</c>.
    /// </summary>
    /// <remarks>
    /// Os números (porcentagens, abates por fase, horas offline) vêm do <see cref="GameConfig"/>, não
    /// estão escritos no texto: mudou o <c>GameBalance</c>, a explicação muda junto e nunca mente para
    /// o jogador. Monta uma vez só (ao ligar a tela), então alocar aqui não pesa.
    /// </remarks>
    public static class RulesText
    {
        /// <summary>Capacidade inicial sugerida para o <see cref="StringBuilder"/> do texto.</summary>
        public const int SuggestedCapacity = 3000;

        private const double Percent = 100d;
        private const int TenthsPerUnit = 10;
        private const char DecimalSeparator = '.';

        /// <summary>Escreve o texto completo das regras em <paramref name="builder"/> (limpa antes).</summary>
        public static void Build(StringBuilder builder, GameConfig config)
        {
            builder.Clear();
            AppendHero(builder);
            AppendStages(builder, config);
            AppendGold(builder);
            AppendExperience(builder, config.Hero);
            AppendAttributes(builder, config.Attributes);
            AppendDamage(builder, config.Hero);
            AppendOffline(builder, config.Offline);
            AppendNumbers(builder);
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
            b.Append("Derrote <b>").Append(config.Stage.KillsToAdvance).Append(" monstros</b> para passar de fase. A cada fase os monstros têm ");
            AppendGrowth(b, enemy.HealthGrowthPerStage);
            b.Append(" de vida e ");
            AppendGrowth(b, enemy.AttackGrowthPerStage);
            b.Append(" de ataque, e dão ");
            AppendGrowth(b, enemy.GoldGrowthPerStage);
            b.Append(" de ouro e ");
            AppendGrowth(b, enemy.ExperienceGrowthPerStage);
            b.Append(" de XP.\n");
            b.Append("Se o herói cair, a fase recomeça do zero, mas você <b>não perde</b> ouro, XP nem nível.\n");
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
            b.Append(" do que ganharia jogando. Fora do jogo só entra ouro, não XP.\n");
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
        private static void AppendPercent(StringBuilder b, double fraction)
        {
            AppendNumber(b, fraction * Percent);
            b.Append('%');
        }

        // Número com até uma casa decimal, sem depender da cultura do aparelho (vírgula ou ponto).
        private static void AppendNumber(StringBuilder b, double value)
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
