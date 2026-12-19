using System;
using System.Text;

namespace IdleIdle.UI.Formatting
{
    /// <summary>
    /// Escreve números para a tela sem alocar memória: inteiros e valores abreviados
    /// (1.23K, 45.6M, 789aa). Regra em <c>docs/regras/numeros-na-tela.md</c>.
    /// </summary>
    /// <remarks>
    /// Escreve direto num <see cref="StringBuilder"/> reaproveitado, que o TextMeshPro aceita sem
    /// criar string. <c>double.ToString()</c> criaria uma string nova a cada atualização.
    /// </remarks>
    public static class NumberFormatter
    {
        private const double Thousand = 1000d;
        private const char DecimalSeparator = '.';
        private const char FirstLetter = 'a';
        private const int LettersInAlphabet = 26;

        // Folga contra erro de ponto flutuante: dividir 10^28 por 1000 nove vezes dá 9,99999…, que
        // deve contar como 10 (senão sairia "10.00ae" em vez de "10.0ae"). Os valores aqui ficam em
        // [1, 1000), então uma folga absoluta pequena só corrige erro de arredondamento, nunca valor real.
        private const double FloatTolerance = 1e-9;

        // Sufixos com nome. Depois deles vêm pares de letras: aa, ab, ..., az, ba, ...
        private static readonly string[] NamedSuffixes = { "", "K", "M", "B", "T" };

        /// <summary>
        /// Escreve o valor abreviado com 3 algarismos significativos, truncando (nunca arredonda para
        /// cima, para não mostrar mais ouro do que o jogador tem). Abaixo de 1000 mostra o inteiro.
        /// </summary>
        public static void AppendAbbreviated(StringBuilder builder, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                builder.Append('-');
                return;
            }

            if (value < 0d)
            {
                builder.Append('-');
                value = -value;
            }

            if (value < Thousand)
            {
                AppendInteger(builder, (long)value);
                return;
            }

            // Divide em vez de usar log10: Math.Log10(1000) pode dar 2,9999… e errar o sufixo.
            int tier = 0;
            while (value + FloatTolerance >= Thousand)
            {
                value /= Thousand;
                tier++;
            }

            AppendThreeSignificantDigits(builder, value);
            AppendSuffix(builder, tier);
        }

        /// <summary>Escreve um número inteiro, dígito a dígito.</summary>
        public static void AppendInteger(StringBuilder builder, long value)
        {
            if (value < 0)
            {
                builder.Append('-');
                // long.MinValue não tem positivo correspondente; trata como o maior positivo.
                value = value == long.MinValue ? long.MaxValue : -value;
            }

            long divisor = 1;
            while (value / divisor >= 10)
            {
                divisor *= 10;
            }

            while (divisor > 0)
            {
                long digit = value / divisor;
                builder.Append((char)('0' + digit));
                value -= digit * divisor;
                divisor /= 10;
            }
        }

        /// <summary>
        /// Escreve o valor com duas casas decimais, arredondado para o centésimo mais próximo
        /// (1.5 → "1.50"). Para atributos como ataques por segundo.
        /// </summary>
        public static void AppendTwoDecimals(StringBuilder builder, double value)
        {
            const int Hundredths = 100;
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                builder.Append('-');
                return;
            }

            if (value < 0d)
            {
                builder.Append('-');
                value = -value;
            }

            long scaled = (long)Math.Round(value * Hundredths, MidpointRounding.AwayFromZero);
            long whole = scaled / Hundredths;
            long fraction = scaled - whole * Hundredths;
            AppendInteger(builder, whole);
            builder.Append(DecimalSeparator);
            if (fraction < 10)
            {
                builder.Append('0');
            }

            AppendInteger(builder, fraction);
        }

        // value está em [1, 1000): 1.23 / 12.3 / 123.
        private static void AppendThreeSignificantDigits(StringBuilder builder, double value)
        {
            // A folga entra também na escolha das casas: 9,99999… é 10 e ganha uma casa só.
            double adjusted = value + FloatTolerance;
            int decimals = adjusted >= 100d ? 0 : adjusted >= 10d ? 1 : 2;
            int scale = decimals == 0 ? 1 : decimals == 1 ? 10 : 100;

            // A mesma folga no piso: 1.23 guardado como 1.22999… ainda mostra 1.23.
            long scaled = (long)Math.Floor(value * scale + FloatTolerance);
            long whole = scaled / scale;
            AppendInteger(builder, whole);

            if (decimals == 0)
            {
                return;
            }

            builder.Append(DecimalSeparator);
            long fraction = scaled - whole * scale;
            if (decimals == 2 && fraction < 10)
            {
                builder.Append('0'); // 1.05K, não 1.5K
            }

            AppendInteger(builder, fraction);
        }

        private static void AppendSuffix(StringBuilder builder, int tier)
        {
            if (tier < NamedSuffixes.Length)
            {
                builder.Append(NamedSuffixes[tier]);
                return;
            }

            int letterIndex = tier - NamedSuffixes.Length;
            builder.Append((char)(FirstLetter + letterIndex / LettersInAlphabet));
            builder.Append((char)(FirstLetter + letterIndex % LettersInAlphabet));
        }
    }
}
