using HisaabKitaab.Core.Helpers;

namespace HisaabKitaab.Tests;

public class CoreTests
{
    [Fact]
    public void BaqayaFormulaEvaluator_DefaultFormula_CalculatesExactDecimal()
    {
        var result = BaqayaFormulaEvaluator.Evaluate(
            BaqayaFormulaEvaluator.DefaultFormula,
            dirham: 1000m,
            pkr: 50000m,
            exchangeRate: 75.50m);

        Assert.Equal(25500.00m, result);
    }

    [Fact]
    public void BaqayaFormulaEvaluator_CustomFormula_CalculatesCorrectly()
    {
        var result = BaqayaFormulaEvaluator.Evaluate(
            "Pkr - (Dirham * ExchangeRate)",
            dirham: 100m,
            pkr: 10000m,
            exchangeRate: 75m);

        Assert.Equal(2500.00m, result);
    }

    [Fact]
    public void BaqayaFormulaEvaluator_TryValidate_RejectsEmpty()
    {
        Assert.False(BaqayaFormulaEvaluator.TryValidate(" ", out _));
        Assert.True(BaqayaFormulaEvaluator.TryValidate("(Dirham * ExchangeRate) - Pkr", out _));
    }

    [Fact]
    public void PinHasher_HashAndVerify_WorksAndUsesUniqueSalts()
    {
        var (h1, s1) = PinHasher.HashPin("1234");
        var (h2, s2) = PinHasher.HashPin("1234");

        Assert.NotEqual(s1, s2);
        Assert.NotEqual(h1, h2);
        Assert.True(PinHasher.VerifyPin("1234", h1, s1));
        Assert.True(PinHasher.VerifyPin("1234", h2, s2));
        Assert.False(PinHasher.VerifyPin("9999", h1, s1));
    }

    [Fact]
    public void UrduTextHelper_NormalizesVariantsAndDiacritics()
    {
        Assert.True(UrduTextHelper.ContainsNormalized("كراچي", "کراچی"));
        Assert.True(UrduTextHelper.ContainsNormalized("مُحَمَّد ھادی", "محمد ہادی"));
        Assert.True(UrduTextHelper.ContainsNormalized("پېښور", "پی"));
    }
}
