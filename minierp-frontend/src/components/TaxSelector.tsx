import { useEffect, useMemo, useRef, useState } from 'react';
import { Plus, Trash2 } from 'lucide-react';
import {
  TaxApplicability,
  TaxCalculationType,
  type SelectedTax,
  type TaxDefinition,
} from '../types';

interface TaxSelectorProps {
  definitions: TaxDefinition[];
  applicability: TaxApplicability;
  selected: SelectedTax[];
  onChange: (taxes: SelectedTax[]) => void;
}

export const TaxSelector = ({ definitions, applicability, selected, onChange }: TaxSelectorProps) => {
  const [newTaxId, setNewTaxId] = useState('');
  const initializedFor = useRef<TaxApplicability | null>(null);
  const available = useMemo(
    () => definitions.filter(t =>
      t.isActive &&
      (t.applicability === TaxApplicability.Both || t.applicability === applicability)),
    [definitions, applicability]
  );

  useEffect(() => {
    if (available.length > 0 && initializedFor.current !== applicability) {
      initializedFor.current = applicability;
      const defaults = available
        .filter(t => t.isDefault)
        .map(t => ({ taxDefinitionId: t.id, value: t.defaultValue }));
      if (selected.length === 0 && defaults.length > 0) onChange(defaults);
    }
  }, [applicability, available, selected.length, onChange]);

  const addTax = () => {
    const definition = available.find(t => t.id === newTaxId);
    if (!definition || selected.some(t => t.taxDefinitionId === definition.id)) return;
    onChange([...selected, { taxDefinitionId: definition.id, value: definition.defaultValue }]);
    setNewTaxId('');
  };

  const unselected = available.filter(t => !selected.some(s => s.taxDefinitionId === t.id));

  return (
    <div className="border-t border-slate-200 pt-3 space-y-2">
      <label className="block text-sm font-bold text-slate-700">Vergiler</label>
      {selected.map(item => {
        const definition = available.find(t => t.id === item.taxDefinitionId);
        if (!definition) return null;
        return (
          <div key={item.taxDefinitionId} className="grid grid-cols-12 gap-2 items-center">
            <span className="col-span-5 text-sm text-slate-700">{definition.name} ({definition.code})</span>
            <div className="col-span-5 relative">
              <input
                type="number" min="0" step="0.01"
                max={definition.calculationType === TaxCalculationType.Percentage ? 100 : undefined}
                className="w-full border border-slate-300 rounded-lg px-3 py-1.5 text-sm"
                value={item.value}
                onChange={e => onChange(selected.map(t =>
                  t.taxDefinitionId === item.taxDefinitionId
                    ? { ...t, value: Number(e.target.value) }
                    : t))}
              />
              <span className="absolute right-3 top-1.5 text-slate-400 text-sm">
                {definition.calculationType === TaxCalculationType.Percentage ? '%' : '₺'}
              </span>
            </div>
            <button type="button"
              onClick={() => onChange(selected.filter(t => t.taxDefinitionId !== item.taxDefinitionId))}
              className="col-span-2 text-red-500 flex justify-center p-1.5 hover:bg-red-50 rounded">
              <Trash2 size={16} />
            </button>
          </div>
        );
      })}

      {unselected.length > 0 && (
        <div className="flex gap-2">
          <select className="flex-1 border border-slate-300 rounded-lg px-3 py-1.5 text-sm bg-white"
            value={newTaxId} onChange={e => setNewTaxId(e.target.value)}>
            <option value="">-- Vergi Ekle --</option>
            {unselected.map(t => <option key={t.id} value={t.id}>{t.name} ({t.code})</option>)}
          </select>
          <button type="button" onClick={addTax} disabled={!newTaxId}
            className="px-3 py-1.5 bg-blue-50 text-blue-600 rounded-lg disabled:opacity-40">
            <Plus size={17} />
          </button>
        </div>
      )}
      {available.length === 0 && <p className="text-xs text-slate-400">Bu işlem için aktif vergi tanımı yok.</p>}
    </div>
  );
};
