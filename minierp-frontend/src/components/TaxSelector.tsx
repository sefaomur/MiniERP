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
  /** Satır formu resetlendiğinde artırılarak varsayılan vergilerin yeniden uygulanmasını sağlar. */
  resetKey?: number;
}

export const TaxSelector = ({
  definitions,
  applicability,
  selected,
  onChange,
  resetKey = 0,
}: TaxSelectorProps) => {
  const [newTaxId, setNewTaxId] = useState('');
  const appliedKey = useRef<number | null>(null);
  const available = useMemo(
    () => definitions.filter(t =>
      t.isActive &&
      (t.applicability === TaxApplicability.Both || t.applicability === applicability)),
    [definitions, applicability]
  );

  useEffect(() => {
    if (appliedKey.current === resetKey) return;
    appliedKey.current = resetKey;
    if (available.length === 0) return;
    const defaults = available
      .filter(t => t.isDefault)
      .map(t => ({ taxDefinitionId: t.id, value: t.defaultValue }));
    if (defaults.length > 0) onChange(defaults);
  }, [resetKey, available, onChange]);

  const addTax = () => {
    const definition = available.find(t => t.id === newTaxId);
    if (!definition || selected.some(t => t.taxDefinitionId === definition.id)) return;
    onChange([...selected, { taxDefinitionId: definition.id, value: definition.defaultValue }]);
    setNewTaxId('');
  };

  const unselected = available.filter(t => !selected.some(s => s.taxDefinitionId === t.id));

  return (
    <div className="border-t border-slate-200 pt-3 space-y-2">
      <span className="field-label">Vergiler</span>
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
                className="field-input py-1.5 pr-8"
                value={item.value}
                onChange={e => onChange(selected.map(t =>
                  t.taxDefinitionId === item.taxDefinitionId
                    ? { ...t, value: Number(e.target.value) }
                    : t))}
              />
              <span className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-sm text-slate-400">
                {definition.calculationType === TaxCalculationType.Percentage ? '%' : '₺'}
              </span>
            </div>
            <button type="button"
              onClick={() => onChange(selected.filter(t => t.taxDefinitionId !== item.taxDefinitionId))}
              aria-label={`${definition.name} vergisini kaldır`}
              className="col-span-2 flex justify-center rounded-lg p-1.5 text-rose-600 transition hover:bg-rose-50">
              <Trash2 size={16} />
            </button>
          </div>
        );
      })}

      {unselected.length > 0 && (
        <div className="flex gap-2">
          <select className="field-input flex-1 py-1.5"
            value={newTaxId} onChange={e => setNewTaxId(e.target.value)}>
            <option value="">-- Vergi Ekle --</option>
            {unselected.map(t => <option key={t.id} value={t.id}>{t.name} ({t.code})</option>)}
          </select>
          <button type="button" onClick={addTax} disabled={!newTaxId}
            aria-label="Vergi ekle"
            className="btn-secondary px-3 py-1.5">
            <Plus size={17} />
          </button>
        </div>
      )}
      {available.length === 0 && <p className="field-hint">Bu işlem için aktif vergi tanımı yok.</p>}
    </div>
  );
};
