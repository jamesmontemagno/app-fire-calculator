using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyFireNumber.Core.Calculations;
using MyFireNumber.Core.Presentation;
using MyFireNumber.Services;
using SkiaSharp;
using System.Globalization;

namespace MyFireNumber.ViewModels;

/// <summary>
/// Shared inputs, results, and projection charting for the FIRE Number family
/// (Standard, Lean, and Fat FIRE). Each variant only supplies its own draft type,
/// calculation, and export.
/// </summary>
public abstract partial class FireNumberViewModelBase<TDraft> : CalculatorViewModelBase<TDraft>, IFireNumberViewModel
    where TDraft : class
{
    protected FireNumberViewModelBase(CalculatorViewModelServices services)
        : base(services)
    {
    }

    [ObservableProperty]
    public partial string CurrentAgeText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RetirementAgeText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrentSavingsText { get; set; } = string.Empty;

    // Recurring amounts. These delegate to Core periodic fields instead of holding their own text, so
    // the canonical amount is the single source of truth and the monthly/annual toggle only changes
    // how it is rendered.
    public string AnnualContributionText
    {
        get => PeriodicText(PeriodicFieldCatalog.AnnualContribution);
        set => SetPeriodicText(PeriodicFieldCatalog.AnnualContribution, value);
    }

    public string AnnualIncomeText
    {
        get => PeriodicText(PeriodicFieldCatalog.AnnualIncome);
        set => SetPeriodicText(PeriodicFieldCatalog.AnnualIncome, value);
    }

    public string AnnualExpensesText
    {
        get => PeriodicText(PeriodicFieldCatalog.AnnualExpenses);
        set => SetPeriodicText(PeriodicFieldCatalog.AnnualExpenses, value);
    }

    [ObservableProperty]
    public partial string ExpectedReturnText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InflationRateText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string WithdrawalRateText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FireNumberText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string YearsToFireText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FireAgeText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RetirementGoalText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SavingsRateText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MonthlyContributionText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ProgressDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double ProgressToFire { get; set; }

    [ObservableProperty]
    public partial string ProjectionSummary { get; set; } = string.Empty;

    private static readonly IRelayCommand NoBaselineCommand = new RelayCommand(static () => { });
    private static readonly IAsyncRelayCommand NoAsyncBaselineCommand = new AsyncRelayCommand(static () => Task.CompletedTask);

    public virtual bool HasPinnedBaseline => false;

    public virtual bool HasNoPinnedBaseline => true;

    public virtual string BaselineActionText => "Pin current inputs";

    public virtual string BaselineFireAgeText => string.Empty;

    public virtual string BaselineFireNumberText => string.Empty;

    public virtual string BaselineAssumptionsText => string.Empty;

    public virtual string BaselineAgeComparisonText => "Pin a baseline to compare projected FIRE age.";

    public virtual string BaselineTargetComparisonText => "Pin a baseline to compare the target balance.";

    public virtual IAsyncRelayCommand PinBaselineCommand => NoAsyncBaselineCommand;

    public virtual IRelayCommand ClearBaselineCommand => NoBaselineCommand;

    [ObservableProperty]
    public partial string LeanStatusText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LeanGuidanceText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FatStatusText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FatGuidanceText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial StandardFirePreset? SelectedPreset { get; set; }

    public IReadOnlyList<StandardFirePreset> StandardFirePresets => StandardFirePreset.All;

    public virtual bool IsStandardFire => false;

    public virtual bool IsLeanFire => false;

    public virtual bool IsFatFire => false;

    public abstract string FireNumberLabel { get; }

    public abstract string YearsToFireLabel { get; }

    public abstract string OutlookTitle { get; }

    public abstract string ProjectionTitle { get; }

    public string PlanNamePlaceholder => DefaultPlanName;

    public abstract string PlanNameDescription { get; }

    public abstract string ExportDescription { get; }

    partial void OnCurrentAgeTextChanged(string value) => OnDraftInputChanged();
    partial void OnRetirementAgeTextChanged(string value) => OnDraftInputChanged();
    partial void OnCurrentSavingsTextChanged(string value) => OnDraftInputChanged();
    partial void OnExpectedReturnTextChanged(string value) => OnDraftInputChanged();
    partial void OnInflationRateTextChanged(string value) => OnDraftInputChanged();
    partial void OnWithdrawalRateTextChanged(string value) => OnDraftInputChanged();

    partial void OnSelectedPresetChanged(StandardFirePreset? value)
    {
        if (value is not null && IsStandardFire)
        {
            ValidationMessage = string.Empty;
            LoadInputs(FromStandard(value.Draft));
        }
    }

    protected override void OnDraftInputChanged()
    {
        if (!IsApplyingDraft)
        {
            SelectedPreset = null;
        }

        base.OnDraftInputChanged();
    }

    /// <summary>Converts the shared Standard FIRE shape into this variant's draft.</summary>
    protected abstract TDraft FromStandard(StandardFireDraft draft);

    /// <summary>Projects this variant's draft onto the shared Standard FIRE shape.</summary>
    protected abstract StandardFireDraft ToStandard(TDraft draft);

    /// <summary>Runs this variant's calculation and publishes any variant-only messaging.</summary>
    protected abstract StandardFireResult CalculateResult(TDraft draft);

    protected sealed override void ApplyDraft(TDraft draft)
    {
        var standard = ToStandard(draft);
        CurrentAgeText = standard.CurrentAge.ToString(CultureInfo.CurrentCulture);
        RetirementAgeText = standard.RetirementAge.ToString(CultureInfo.CurrentCulture);
        CurrentSavingsText = FormatNumber(standard.CurrentSavings);
        LoadPeriodicValue(PeriodicFieldCatalog.AnnualContribution, standard.AnnualContribution, nameof(AnnualContributionText));
        LoadPeriodicValue(PeriodicFieldCatalog.AnnualIncome, standard.AnnualIncome, nameof(AnnualIncomeText));
        LoadPeriodicValue(PeriodicFieldCatalog.AnnualExpenses, standard.AnnualExpenses, nameof(AnnualExpensesText));
        ExpectedReturnText = FormatNumber(standard.ExpectedReturn * 100);
        InflationRateText = FormatNumber(standard.InflationRate * 100);
        WithdrawalRateText = FormatNumber(standard.WithdrawalRate * 100);
    }

    protected sealed override bool TryBuildDraft(out TDraft draft)
    {
        draft = DefaultDraft;
        if (!TryBuildStandardDraft(out var standard))
        {
            return false;
        }

        draft = FromStandard(standard);
        return true;
    }

    protected sealed override void Recalculate(TDraft draft)
    {
        var standard = ToStandard(draft);
        var result = CalculateResult(draft);
        ValidationMessage = string.Empty;
        FireNumberText = FormatCurrency(result.FireNumber);
        YearsToFireText = double.IsPositiveInfinity(result.YearsToFire)
            ? "Not reachable with these inputs"
            : $"{result.YearsToFire:N1} years";
        FireAgeText = double.IsPositiveInfinity(result.FireAge) ? "--" : $"Age {result.FireAge:N1}";
        RetirementGoalText = result.RetirementGoal.Message;
        SavingsRateText = $"{result.SavingsRate:P1}";
        MonthlyContributionText = FormatCurrency(result.MonthlyContribution);
        ProgressToFire = result.FireNumber <= 0 ? 0 : Math.Clamp(standard.CurrentSavings / result.FireNumber, 0, 1);
        ProgressDescription = $"{ProgressToFire:P0} of your {FireNumberLabel} is currently funded.";
        ProjectionSummary = BuildProjectionSummary(result);
        UpdateProjectionChart(result);
    }

    protected virtual string BuildProjectionSummary(StandardFireResult result)
    {
        // An unreachable target is a valid result, so guard here rather than in each derived view model.
        return double.IsPositiveInfinity(result.YearsToFire)
            ? "The current contribution and return assumptions do not reach the FIRE Number."
            : $"At the current assumptions, your portfolio is projected to reach {FormatCurrency(result.FireNumber)} in approximately {result.YearsToFire:N1} years.";
    }

    private bool TryBuildStandardDraft(out StandardFireDraft draft)
    {
        draft = CalculatorDefaults.StandardFire;
        if (!TryParseWholeNumber(CurrentAgeText, out var currentAge) || currentAge is < 18 or > 100)
        {
            ValidationMessage = "Enter a current age from 18 to 100.";
            return false;
        }

        if (!TryParseWholeNumber(RetirementAgeText, out var retirementAge) || retirementAge < currentAge || retirementAge > 100)
        {
            ValidationMessage = "Enter a retirement age from your current age through 100.";
            return false;
        }

        if (!TryParseNonNegative(CurrentSavingsText, out var currentSavings)
            || !TryGetPeriodicValue(PeriodicFieldCatalog.AnnualContribution, out var annualContribution)
            || !TryGetPeriodicValue(PeriodicFieldCatalog.AnnualIncome, out var annualIncome)
            || !TryGetPeriodicValue(PeriodicFieldCatalog.AnnualExpenses, out var annualExpenses))
        {
            ValidationMessage = "Enter zero or a positive amount for each dollar value.";
            return false;
        }

        if (!TryParsePercentage(ExpectedReturnText, 0, 15, out var expectedReturn)
            || !TryParsePercentage(InflationRateText, 0, 10, out var inflationRate)
            || !TryParsePercentage(WithdrawalRateText, 2, 6, out var withdrawalRate))
        {
            ValidationMessage = "Expected return must be 0% to 15%, inflation 0% to 10%, and withdrawal rate 2% to 6%.";
            return false;
        }

        draft = new StandardFireDraft(
            currentAge,
            retirementAge,
            currentSavings,
            annualContribution,
            annualIncome,
            expectedReturn,
            inflationRate,
            withdrawalRate,
            annualExpenses);
        return true;
    }

    private void UpdateProjectionChart(StandardFireResult result)
    {
        ProjectionSeries =
        [
            CreateProjectionSeries("Portfolio", result.Projections.Select(point => point.Portfolio), new SKColor(47, 107, 87)),
            CreateProjectionSeries("Today's dollars", result.Projections.Select(point => point.InflationAdjusted), new SKColor(84, 112, 104)),
            CreateProjectionSeries("FIRE target", Enumerable.Repeat(result.FireNumber, result.Projections.Count), new SKColor(201, 119, 39))
        ];
        ProjectionXAxes =
        [
            CreateLabelledAxis("Age", result.Projections.Select(point => point.Age.ToString("0", CultureInfo.CurrentCulture)))
        ];
        ProjectionChartDescription = $"Portfolio projection from age {result.Projections[0].Age:0} through age {result.Projections[^1].Age:0}. "
            + $"The portfolio starts at {FormatCurrency(result.Projections[0].Portfolio)} and the FIRE target is {FormatCurrency(result.FireNumber)}.";
    }
}
