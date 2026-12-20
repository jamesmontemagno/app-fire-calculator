using CommunityToolkit.Mvvm.Input;
using MyFireNumber.Core.Calculations;
using MyFireNumber.Services;

namespace MyFireNumber.ViewModels;

public sealed class StandardFireViewModel : FireNumberViewModelBase<StandardFireDraft>
{
    private readonly IStandardFireExportService exportService;
    private PinnedBaseline? pinnedBaseline;

    public override bool HasPinnedBaseline => pinnedBaseline is not null;

    public override bool HasNoPinnedBaseline => !HasPinnedBaseline;

    public override string BaselineActionText => HasPinnedBaseline ? "Replace baseline" : "Pin current inputs";

    public override string BaselineFireAgeText => pinnedBaseline is null
        ? string.Empty
        : FormatFireAge(pinnedBaseline.Result.FireAge);

    public override string BaselineFireNumberText => pinnedBaseline is null
        ? string.Empty
        : FormatCurrency(pinnedBaseline.Result.FireNumber);

    public override string BaselineAssumptionsText => pinnedBaseline is null
        ? string.Empty
        : $"Age {pinnedBaseline.Draft.CurrentAge}; retirement goal age {pinnedBaseline.Draft.RetirementAge}; "
            + $"savings {FormatCurrency(pinnedBaseline.Draft.CurrentSavings)}; "
            + $"income {FormatCurrency(pinnedBaseline.Draft.AnnualIncome)}/year; "
            + $"spending {FormatCurrency(pinnedBaseline.Draft.AnnualExpenses)}/year; "
            + $"contributions {FormatCurrency(pinnedBaseline.Draft.AnnualContribution)}/year, rising with inflation; "
            + $"return {pinnedBaseline.Draft.ExpectedReturn:P1}; inflation {pinnedBaseline.Draft.InflationRate:P1}; "
            + $"withdrawal rate {pinnedBaseline.Draft.WithdrawalRate:P1}.";

    private string baselineAgeComparisonText = "Pin a baseline to compare projected FIRE age.";

    public override string BaselineAgeComparisonText => baselineAgeComparisonText;

    private string baselineTargetComparisonText = "Pin a baseline to compare the target balance.";

    public override string BaselineTargetComparisonText => baselineTargetComparisonText;

    public override IAsyncRelayCommand PinBaselineCommand { get; }

    public override IRelayCommand ClearBaselineCommand { get; }

    public StandardFireViewModel(
        CalculatorViewModelServices services,
        IStandardFireExportService exportService)
        : base(services)
    {
        this.exportService = exportService;
        PinBaselineCommand = new AsyncRelayCommand(PinBaselineAsync);
        ClearBaselineCommand = new RelayCommand(ClearBaseline);
    }

    public override bool IsStandardFire => true;

    public override string FireNumberLabel => "FIRE Number";

    public override string YearsToFireLabel => "Years to FIRE";

    public override string OutlookTitle => "Your FIRE outlook";

    public override string ProjectionTitle => "Portfolio projection";

    public override string PlanNameDescription => "Name for this saved Standard FIRE plan";

    public override string ExportDescription => "Create a Standard FIRE workbook on this device and open the share sheet.";

    protected override string CalculatorId => "standard-fire";

    protected override int DraftPayloadVersion => StandardFireDraft.PayloadVersion;

    protected override StandardFireDraft DefaultDraft => CalculatorDefaults.StandardFire;

    protected override string DefaultPlanName => "My Standard FIRE Plan";

    protected override string ExportSuccessMessage => "Your Standard FIRE workbook is ready to share.";

    protected override string ExportFailureMessage => "The Standard FIRE workbook could not be created locally.";

    protected override StandardFireDraft FromStandard(StandardFireDraft draft) => draft;

    protected override StandardFireDraft ToStandard(StandardFireDraft draft) => draft;

    protected override StandardFireResult CalculateResult(StandardFireDraft draft)
    {
        return FinancialCalculator.CalculateStandardFire(draft.ToFireInputs());
    }

    protected override string BuildProjectionSummary(StandardFireResult result)
    {
        UpdateBaselineComparison(result);
        return base.BuildProjectionSummary(result);
    }

    private async Task PinBaselineAsync()
    {
        if (!await RefreshLinkedProfileAndValidateAsync())
        {
            return;
        }

        if (!TryBuildDraft(out var draft))
        {
            return;
        }

        var result = CalculateResult(draft);
        pinnedBaseline = new PinnedBaseline(draft, result);
        OnPropertyChanged(nameof(HasPinnedBaseline));
        OnPropertyChanged(nameof(HasNoPinnedBaseline));
        OnPropertyChanged(nameof(BaselineActionText));
        OnPropertyChanged(nameof(BaselineFireAgeText));
        OnPropertyChanged(nameof(BaselineFireNumberText));
        OnPropertyChanged(nameof(BaselineAssumptionsText));
        UpdateBaselineComparison(result);
    }

    private void ClearBaseline()
    {
        pinnedBaseline = null;
        OnPropertyChanged(nameof(HasPinnedBaseline));
        OnPropertyChanged(nameof(HasNoPinnedBaseline));
        OnPropertyChanged(nameof(BaselineActionText));
        OnPropertyChanged(nameof(BaselineFireAgeText));
        OnPropertyChanged(nameof(BaselineFireNumberText));
        OnPropertyChanged(nameof(BaselineAssumptionsText));
        SetBaselineAgeComparisonText("Pin a baseline to compare projected FIRE age.");
        SetBaselineTargetComparisonText("Pin a baseline to compare the target balance.");
    }

    private void UpdateBaselineComparison(StandardFireResult result)
    {
        if (pinnedBaseline is null)
        {
            return;
        }

        var baselineAge = pinnedBaseline.Result.FireAge;
        if (!double.IsFinite(baselineAge))
        {
            SetBaselineAgeComparisonText(double.IsFinite(result.FireAge)
                ? $"Now reachable at age {result.FireAge:N1}; the pinned baseline was not reachable."
                : "Not reachable in either scenario.");
        }
        else if (!double.IsFinite(result.FireAge))
        {
            SetBaselineAgeComparisonText($"Not reachable with current inputs; the pinned baseline reached FIRE at age {baselineAge:N1}.");
        }
        else
        {
            var ageChange = result.FireAge - baselineAge;
            SetBaselineAgeComparisonText(ageChange == 0
                ? $"No change; projected age remains {result.FireAge:N1}."
                : $"Projected age {result.FireAge:N1}, {Math.Abs(ageChange):N1} years "
                    + $"{(ageChange < 0 ? "earlier" : "later")} than the pinned baseline.");
        }

        var targetChange = result.FireNumber - pinnedBaseline.Result.FireNumber;
        SetBaselineTargetComparisonText(targetChange == 0
            ? $"No change; the target remains {FormatCurrency(result.FireNumber)}."
            : $"Target is {FormatCurrency(Math.Abs(targetChange))} "
                + $"{(targetChange < 0 ? "lower" : "higher")} than the pinned {FormatCurrency(pinnedBaseline.Result.FireNumber)}.");
    }

    private void SetBaselineAgeComparisonText(string value)
    {
        if (baselineAgeComparisonText == value) return;
        baselineAgeComparisonText = value;
        OnPropertyChanged(nameof(BaselineAgeComparisonText));
    }

    private void SetBaselineTargetComparisonText(string value)
    {
        if (baselineTargetComparisonText == value) return;
        baselineTargetComparisonText = value;
        OnPropertyChanged(nameof(BaselineTargetComparisonText));
    }

    private static string FormatFireAge(double fireAge) =>
        double.IsFinite(fireAge) ? $"Age {fireAge:N1}" : "Not reachable";

    protected override async Task ShareAsync(StandardFireDraft draft)
    {
        await exportService.ShareAsync(draft, FinancialCalculator.CalculateStandardFire(draft.ToFireInputs()));
    }

    private sealed record PinnedBaseline(StandardFireDraft Draft, StandardFireResult Result);
}
