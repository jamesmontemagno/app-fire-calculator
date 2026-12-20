using System.Text.Json;
using MyFireNumber.Core.Calculations;

namespace MyFireNumber.Tests.Calculations;

public sealed class StandardFireBaselineParityTests
{
    private static readonly JsonDocument Fixture = JsonDocument.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SharedParity", "standard-fire-baseline-cases.json")));

    public static IEnumerable<object[]> Cases =>
        Fixture.RootElement.GetProperty("cases")
            .EnumerateArray()
            .Select(testCase => new object[] { testCase.GetProperty("id").GetString()! });

    [Theory]
    [MemberData(nameof(Cases))]
    public void StandardFireBaseline_MatchesSharedIndependentExpectations(string caseId)
    {
        var testCase = Fixture.RootElement.GetProperty("cases")
            .EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == caseId);
        var baseline = FinancialCalculator.CalculateStandardFire(ToInputs(testCase.GetProperty("baseline")));
        var scenario = FinancialCalculator.CalculateStandardFire(ToInputs(testCase.GetProperty("scenario")));
        var expected = testCase.GetProperty("expected");

        Assert.Equal(NumberOrInfinity(expected.GetProperty("baselineFireAge")), baseline.FireAge);
        Assert.Equal(Number(expected.GetProperty("baselineTargetBalance")), baseline.FireNumber);
        Assert.Equal(NumberOrInfinity(expected.GetProperty("scenarioFireAge")), scenario.FireAge);
        Assert.Equal(Number(expected.GetProperty("scenarioTargetBalance")), scenario.FireNumber);
        Assert.Equal(Number(expected.GetProperty("targetBalanceDelta")), scenario.FireNumber - baseline.FireNumber);

        var expectedAgeDelta = expected.GetProperty("fireAgeDelta");
        if (expectedAgeDelta.ValueKind == JsonValueKind.Null)
        {
            Assert.False(double.IsFinite(scenario.FireAge) && double.IsFinite(baseline.FireAge));
        }
        else
        {
            var displayedAgeDelta = Math.Round(scenario.FireAge - baseline.FireAge, 1, MidpointRounding.AwayFromZero);
            Assert.Equal(Number(expectedAgeDelta), displayedAgeDelta);
        }
    }

    private static FireInputs ToInputs(JsonElement inputs)
    {
        return new FireInputs(
            Number(inputs.GetProperty("currentAge")),
            Number(inputs.GetProperty("retirementAge")),
            Number(inputs.GetProperty("currentSavings")),
            Number(inputs.GetProperty("annualContribution")),
            Number(inputs.GetProperty("annualIncome")),
            Number(inputs.GetProperty("expectedReturn")),
            Number(inputs.GetProperty("inflationRate")),
            Number(inputs.GetProperty("withdrawalRate")),
            Number(inputs.GetProperty("annualExpenses")),
            ContributionGrowth: Enum.Parse<ContributionGrowth>(
                inputs.GetProperty("contributionGrowth").GetString()!,
                ignoreCase: true));
    }

    private static double NumberOrInfinity(JsonElement value) =>
        value.ValueKind == JsonValueKind.String && value.GetString() == "Infinity"
            ? double.PositiveInfinity
            : Number(value);

    private static double Number(JsonElement value) => value.GetDouble();
}
