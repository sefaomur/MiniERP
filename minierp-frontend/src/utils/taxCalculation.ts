import { TaxCalculationType, type SelectedTax, type TaxDefinition } from '../types';

export interface TaxBreakdownItem {
  taxDefinitionId: string;
  name: string;
  code: string;
  amount: number;
}

/** Backend TaxCalculationHelper ile aynı: 2 hane, midpoint AwayFromZero. */
const roundMoney = (value: number) => {
  const sign = value < 0 ? -1 : 1;
  return (sign * Math.round((Math.abs(value) + Number.EPSILON) * 100)) / 100;
};

export const calculateTaxBreakdown = (
  netTotal: number,
  selected: SelectedTax[],
  definitions: TaxDefinition[]
): TaxBreakdownItem[] =>
  selected.flatMap(item => {
    const definition = definitions.find(t => t.id === item.taxDefinitionId);
    if (!definition) return [];
    const raw = definition.calculationType === TaxCalculationType.Percentage
      ? netTotal * item.value / 100
      : item.value;
    return [{
      taxDefinitionId: item.taxDefinitionId,
      name: definition.name,
      code: definition.code,
      amount: roundMoney(raw),
    }];
  });

export const calculateTaxTotal = (breakdown: TaxBreakdownItem[]) =>
  breakdown.reduce((sum, item) => sum + item.amount, 0);
