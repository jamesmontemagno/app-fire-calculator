import { describe, expect, it } from 'vitest'

import baselineFixture from '../../../../shared/parity/standard-fire-baseline-cases.json'
import { calculateStandardFIRE, type FIREInputs } from '../calculations'

type BaselineInputs = Omit<FIREInputs, 'contributionGrowth'> & { contributionGrowth: string }

function toFireInputs(inputs: BaselineInputs): FIREInputs {
  if (inputs.contributionGrowth !== 'inflation' && inputs.contributionGrowth !== 'flat') {
    throw new Error(`Unknown contribution growth: ${inputs.contributionGrowth}`)
  }
  return { ...inputs, contributionGrowth: inputs.contributionGrowth }
}

function decodeAge(value: number | string): number {
  if (value === 'Infinity') return Number.POSITIVE_INFINITY
  if (typeof value !== 'number') throw new Error(`Unknown age sentinel: ${value}`)
  return value
}

function deriveFireAge(inputs: FIREInputs): number {
  const target = inputs.annualExpenses / inputs.withdrawalRate
  if (inputs.currentSavings >= target) return inputs.currentAge
  if ((inputs.contributionGrowth ?? 'inflation') !== 'inflation') {
    throw new Error('The closed-form fixture oracle only supports inflation-adjusted contributions.')
  }

  const realReturn = (1 + inputs.expectedReturn) / (1 + inputs.inflationRate) - 1
  if (realReturn <= 0 && inputs.annualContribution <= 0) return Number.POSITIVE_INFINITY

  const years = realReturn === 0
    ? (target - inputs.currentSavings) / inputs.annualContribution
    : Math.log(
      (inputs.annualContribution + target * realReturn)
      / (inputs.annualContribution + inputs.currentSavings * realReturn),
    ) / Math.log(1 + realReturn)

  return Math.round((inputs.currentAge + years) * 10) / 10
}

describe('Standard FIRE pinned baseline parity', () => {
  it.each(baselineFixture.cases)('$id', testCase => {
    const baselineInputs = toFireInputs(testCase.baseline)
    const scenarioInputs = toFireInputs(testCase.scenario)
    const baseline = calculateStandardFIRE(baselineInputs)
    const scenario = calculateStandardFIRE(scenarioInputs)
    const expectedBaselineAge = decodeAge(testCase.expected.baselineFireAge)
    const expectedScenarioAge = decodeAge(testCase.expected.scenarioFireAge)

    expect(Math.round(testCase.baseline.annualExpenses / testCase.baseline.withdrawalRate))
      .toBe(testCase.expected.baselineTargetBalance)
    expect(Math.round(testCase.scenario.annualExpenses / testCase.scenario.withdrawalRate))
      .toBe(testCase.expected.scenarioTargetBalance)
    expect(deriveFireAge(baselineInputs)).toBe(expectedBaselineAge)
    expect(deriveFireAge(scenarioInputs)).toBe(expectedScenarioAge)

    expect(baseline.fireAge).toBe(expectedBaselineAge)
    expect(baseline.fireNumber).toBe(testCase.expected.baselineTargetBalance)
    expect(scenario.fireAge).toBe(expectedScenarioAge)
    expect(scenario.fireNumber).toBe(testCase.expected.scenarioTargetBalance)
    expect(Number.isFinite(scenario.fireAge) && Number.isFinite(baseline.fireAge)
      ? Math.round((scenario.fireAge - baseline.fireAge) * 10) / 10
      : null).toBe(testCase.expected.fireAgeDelta)
    expect(scenario.fireNumber - baseline.fireNumber).toBe(testCase.expected.targetBalanceDelta)
  })
})
