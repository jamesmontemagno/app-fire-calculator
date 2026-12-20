import { useMemo, useState } from 'react'
import { useCalculatorParams } from '../hooks/useCalculatorParams'
import { calculateStandardFIRE, formatCurrency, formatPercent } from '../utils/calculations'
import { exportToExcel, prepareInputsForExport, prepareResultsForExport } from '../utils/excelExport'
import { AgeInput, CurrencyInput, CurrencyPeriodProvider, PercentageInput, PeriodToggle, ToggleInput } from '../components/inputs'
import {
  AdvancedDetails,
  Button,
  CalculatorFooter,
  Card,
  CardContent,
  CardHeader,
  ProgressToFIRE,
  ResultCard,
  SaveLoadBar,
} from '../components/ui'
import { ProjectionChart } from '../components/charts'
import SEO from '../components/SEO'
import { calculatorSEO } from '../config/seo'

export default function StandardFIRE() {
  const {
    params,
    setParam,
    setParamDebounced,
    resetParams,
    saveParams,
    loadParams,
    copyUrl,
    hasCustomParams,
    hasUnsavedChanges,
    hasSavedParams,
    savedAt,
  } = useCalculatorParams()

  const results = useMemo(() => calculateStandardFIRE({
    currentAge: params.currentAge,
    retirementAge: params.retirementAge,
    currentSavings: params.currentSavings,
    annualContribution: params.annualContribution,
    annualIncome: params.annualIncome,
    expectedReturn: params.expectedReturn,
    inflationRate: params.inflationRate,
    withdrawalRate: params.withdrawalRate,
    annualExpenses: params.annualExpenses,
    contributionGrowth: params.contributionGrowth,
  }), [params])

  const [baseline, setBaseline] = useState<{
    inputs: Pick<typeof params, 'currentAge' | 'retirementAge' | 'currentSavings' | 'annualContribution' | 'annualIncome' | 'expectedReturn' | 'inflationRate' | 'withdrawalRate' | 'annualExpenses' | 'contributionGrowth'>
    fireAge: number
    fireNumber: number
  } | null>(null)

  const pinBaseline = () => {
    setBaseline({
      inputs: {
        currentAge: params.currentAge,
        retirementAge: params.retirementAge,
        currentSavings: params.currentSavings,
        annualContribution: params.annualContribution,
        annualIncome: params.annualIncome,
        expectedReturn: params.expectedReturn,
        inflationRate: params.inflationRate,
        withdrawalRate: params.withdrawalRate,
        annualExpenses: params.annualExpenses,
        contributionGrowth: params.contributionGrowth,
      },
      fireAge: results.fireAge,
      fireNumber: results.fireNumber,
    })
  }

  const baselineAgeChange = baseline
    ? !Number.isFinite(baseline.fireAge)
      ? !Number.isFinite(results.fireAge)
        ? 'Not reachable in either scenario.'
        : `Now reachable at age ${results.fireAge.toFixed(1)}; the pinned baseline was not reachable.`
      : !Number.isFinite(results.fireAge)
        ? `Not reachable with current inputs; the pinned baseline reached FIRE at age ${baseline.fireAge.toFixed(1)}.`
        : results.fireAge === baseline.fireAge
          ? `No change; projected age remains ${results.fireAge.toFixed(1)}.`
          : `Projected age ${results.fireAge.toFixed(1)}, ${Math.abs(results.fireAge - baseline.fireAge).toFixed(1)} years ${results.fireAge < baseline.fireAge ? 'earlier' : 'later'} than the pinned baseline.`
    : ''

  const baselineTargetChange = baseline
    ? results.fireNumber === baseline.fireNumber
      ? `No change; the target remains ${formatCurrency(results.fireNumber)}.`
      : `Target is ${formatCurrency(Math.abs(results.fireNumber - baseline.fireNumber))} ${results.fireNumber < baseline.fireNumber ? 'lower' : 'higher'} than the pinned ${formatCurrency(baseline.fireNumber)}.`
    : ''

  const handleExport = () => {
    const { values: inputs, formats: inputFormats } = prepareInputsForExport({
      currentAge: params.currentAge,
      retirementAge: params.retirementAge,
      currentSavings: params.currentSavings,
      annualContribution: params.annualContribution,
      annualIncome: params.annualIncome,
      expectedReturn: params.expectedReturn,
      inflationRate: params.inflationRate,
      withdrawalRate: params.withdrawalRate,
      annualExpenses: params.annualExpenses,
    })
    const { values: resultValues, formats: resultFormats } = prepareResultsForExport(results)
    exportToExcel({
      calculatorName: 'Standard FIRE',
      inputs,
      results: resultValues,
      projections: results.projections,
      inputFormats,
      resultFormats,
      resultFormulas: {
        fireNumber: '{annualExpenses}/{withdrawalRate}',
        savingsRate: 'IF({annualIncome}>0,{annualContribution}/{annualIncome},0)',
        monthlyContribution: '{annualContribution}/12',
      },
    })
  }

  return (
    <CurrencyPeriodProvider period={params.currencyPeriod} onChange={value => setParam('currencyPeriod', value)}>
      <SEO {...calculatorSEO.standard} />
      <div className="space-y-8">
        <header>
          <h1 className="text-2xl font-bold text-content sm:text-3xl">Standard FIRE Calculator</h1>
          <p className="mt-1 text-content-muted">Estimate a practical path to financial independence using your spending and savings plan.</p>
        </header>

        <SaveLoadBar onSave={saveParams} onLoad={loadParams} hasUnsavedChanges={hasUnsavedChanges} hasSavedParams={hasSavedParams} savedAt={savedAt} />

        <section aria-labelledby="standard-plan-heading">
          <Card>
            <CardHeader>
              <h2 id="standard-plan-heading" className="text-lg font-semibold text-content">Start with your plan</h2>
              <p className="mt-1 text-sm text-content-muted">Use today&apos;s spending and after-tax income to make the estimate meaningful.</p>
              <PeriodToggle className="mt-3" />
            </CardHeader>
            <CardContent className="field-grid grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
              <AgeInput label="Current age" value={params.currentAge} onChange={value => setParam('currentAge', value)} onSliderChange={value => setParamDebounced('currentAge', value)} tooltip="Your current age." min={18} max={80} showSlider />
              <AgeInput label="Target retirement age" value={params.retirementAge} onChange={value => setParam('retirementAge', value)} onSliderChange={value => setParamDebounced('retirementAge', value)} tooltip="The age you want this plan to support." min={params.currentAge} max={90} showSlider />
              <CurrencyInput label="Current invested assets" value={params.currentSavings} onChange={value => setParam('currentSavings', value)} tooltip="Investments available for retirement, including workplace plans, IRAs, and brokerage accounts." />
              <CurrencyInput label="Contributions" value={params.annualContribution} onChange={value => setParam('annualContribution', value)} tooltip="How much you expect to invest." periodic />
              <CurrencyInput label="After-tax income" value={params.annualIncome} onChange={value => setParam('annualIncome', value)} tooltip="Income after taxes. It is used to calculate your savings rate." periodic />
              <CurrencyInput label="Expenses" value={params.annualExpenses} onChange={value => setParam('annualExpenses', value)} tooltip="Expected after-tax spending in retirement, expressed in today’s purchasing power." periodic />
            </CardContent>
          </Card>
        </section>

        <section aria-labelledby="standard-outlook-heading" className="space-y-4">
          <div>
            <h2 id="standard-outlook-heading" className="text-xl font-semibold text-content">Your outlook</h2>
            <p className="mt-1 text-sm text-content-muted">Updates immediately as you change the plan above.</p>
          </div>
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <ResultCard label="FIRE number" value={results.fireNumber} format="currency" highlight subtext="Target portfolio in today’s dollars" />
            <ResultCard label="Years to FIRE" value={results.yearsToFIRE} format="years" subtext={`Estimated age ${Math.round(results.fireAge)}`} />
            <ResultCard label="Savings rate" value={results.savingsRate} format="percent" subtext={`${formatCurrency(results.monthlyContribution)} per month`} />
            <ResultCard
              label={`Target age ${params.retirementAge}`}
              value={results.retirementGoal.isOnTrack ? 'On track' : 'Off track'}
              subtext={results.retirementGoal.message}
            />
          </div>
          <Card>
            <CardHeader>
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <h3 className="text-lg font-semibold text-content">Pinned baseline</h3>
                  <p className="mt-1 text-sm text-content-muted">Freeze today&apos;s inputs, then compare projected FIRE age and target balance as you adjust your plan.</p>
                </div>
                <div className="flex gap-2">
                  <Button size="sm" variant="outline" onClick={pinBaseline}>
                    {baseline ? 'Replace baseline' : 'Pin current inputs'}
                  </Button>
                  {baseline && (
                    <Button size="sm" variant="ghost" onClick={() => setBaseline(null)}>
                      Clear
                    </Button>
                  )}
                </div>
              </div>
            </CardHeader>
            <CardContent>
              {baseline ? (
                <div className="space-y-4">
                  <div className="grid gap-3 sm:grid-cols-2">
                    <div className="rounded-control bg-surface-sunken p-3">
                      <p className="text-xs text-content-muted">Baseline projected FIRE age</p>
                      <p className="mt-1 font-semibold text-content">
                        {Number.isFinite(baseline.fireAge) ? `Age ${baseline.fireAge.toFixed(1)}` : 'Not reachable'}
                      </p>
                    </div>
                    <div className="rounded-control bg-surface-sunken p-3">
                      <p className="text-xs text-content-muted">Baseline target balance (today&apos;s dollars)</p>
                      <p className="mt-1 font-semibold text-content">{formatCurrency(baseline.fireNumber)}</p>
                    </div>
                  </div>
                  <div>
                    <p className="text-sm font-medium text-content">Frozen assumptions</p>
                    <p className="mt-1 text-sm text-content-muted">
                      Age {baseline.inputs.currentAge}; retirement goal age {baseline.inputs.retirementAge}; savings {formatCurrency(baseline.inputs.currentSavings)}; income {formatCurrency(baseline.inputs.annualIncome)}/year; spending {formatCurrency(baseline.inputs.annualExpenses)}/year; contributions {formatCurrency(baseline.inputs.annualContribution)}/year ({baseline.inputs.contributionGrowth === 'inflation' ? 'rising with inflation' : 'flat nominal'}); return {formatPercent(baseline.inputs.expectedReturn)}; inflation {formatPercent(baseline.inputs.inflationRate)}; withdrawal rate {formatPercent(baseline.inputs.withdrawalRate)}.
                    </p>
                  </div>
                  <div className="border-t border-border-subtle pt-3" aria-live="polite">
                    <p className="text-sm font-medium text-content">Current inputs compared with baseline</p>
                    <p className="mt-1 text-sm text-content-muted">{baselineAgeChange}</p>
                    <p className="mt-1 text-sm text-content-muted">{baselineTargetChange}</p>
                    <p className="mt-2 text-xs text-content-subtle">Ages use the calculator&apos;s 0.1-year rounding; balances use whole dollars. This snapshot stays in this page only and is not included in saved plans, shared links, or exports.</p>
                  </div>
                </div>
              ) : (
                <p className="text-sm text-content-muted">Pin a baseline to keep a local reference while you explore other inputs. Replacing or clearing it never changes saved calculations, shared links, or exports.</p>
              )}
            </CardContent>
          </Card>
          <ProgressToFIRE currentSavings={params.currentSavings} fireNumber={results.fireNumber} yearsToFIRE={results.yearsToFIRE} />
        </section>

        <AdvancedDetails description="These slower-moving assumptions affect the projection and target calculation.">
          <PercentageInput label="Expected annual return" value={params.expectedReturn} onChange={value => setParam('expectedReturn', value)} onSliderChange={value => setParamDebounced('expectedReturn', value)} tooltip="Average annual investment return before inflation. This is an estimate, not a guarantee." min={0} max={0.15} />
          <PercentageInput label="Inflation rate" value={params.inflationRate} onChange={value => setParam('inflationRate', value)} onSliderChange={value => setParamDebounced('inflationRate', value)} tooltip="Expected annual increase in prices. Spending is kept in today’s dollars for this calculation." min={0} max={0.1} />
          <PercentageInput label="Withdrawal rate" value={params.withdrawalRate} onChange={value => setParam('withdrawalRate', value)} onSliderChange={value => setParamDebounced('withdrawalRate', value)} tooltip="The portion of your portfolio you plan to spend each year in retirement." min={0.02} max={0.06} />
          <ToggleInput
            label="Increase contributions with inflation"
            tooltip="On: the amount you invest rises with inflation, so its purchasing power stays constant. Off: you invest the same dollar amount every year and its purchasing power erodes."
            checked={params.contributionGrowth === 'inflation'}
            onChange={checked => setParam('contributionGrowth', checked ? 'inflation' : 'flat')}
            className="sm:col-span-2"
          />
        </AdvancedDetails>

        <section aria-labelledby="standard-projection-heading">
          <Card>
            <CardHeader>
              <h2 id="standard-projection-heading" className="text-lg font-semibold text-content">Portfolio projection</h2>
              <p className="mt-1 text-sm text-content-muted">Compare the projected portfolio with your FIRE number; the dashed line shows purchasing power in today&apos;s dollars.</p>
            </CardHeader>
            <CardContent><ProjectionChart data={results.projections} fireNumber={results.fireNumber} inflationRate={params.inflationRate} colorScheme="orange" height={350} /></CardContent>
          </Card>
        </section>

        <p className="max-w-3xl text-sm text-content-muted">
          Your target portfolio equals annual retirement spending divided by your withdrawal rate. The target-age result compares the estimated FIRE age with your retirement-age goal; it does not change the FIRE calculation.
        </p>

        <CalculatorFooter onExport={handleExport} onReset={resetParams} onCopy={copyUrl} hasCustomParams={hasCustomParams} />
      </div>
    </CurrencyPeriodProvider>
  )
}
