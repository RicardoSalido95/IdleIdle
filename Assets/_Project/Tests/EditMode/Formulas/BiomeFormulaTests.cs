using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class BiomeFormulaTests
    {
        [TestCase(1, 0)]
        [TestCase(5, 0)]
        [TestCase(6, 1)]
        [TestCase(11, 2)]
        [TestCase(16, 0)] // volta ao primeiro depois do último
        public void BiomeForStage_ChangesEveryFiveStagesAndLoops(int stage, int expected)
        {
            Assert.That(BiomeFormula.BiomeForStage(stage, 5, 3), Is.EqualTo(expected));
        }

        [Test]
        public void BiomeForStage_InvalidInputs_ReturnFirstBiome()
        {
            Assert.That(BiomeFormula.BiomeForStage(0, 5, 3), Is.EqualTo(0));
            Assert.That(BiomeFormula.BiomeForStage(7, 0, 3), Is.EqualTo(0)); // 0 fases por bioma vira 1 → 6 % 3
            Assert.That(BiomeFormula.BiomeForStage(7, 5, 0), Is.EqualTo(0));
        }
    }
}
