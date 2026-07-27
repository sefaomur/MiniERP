import React, { useEffect, useMemo, useState } from 'react';
import { Modal } from './Modal';
import { useBom, useUpsertBom, useDeleteBom } from '../hooks/useBoms';
import { useProducts } from '../hooks/useProducts';
import { useOperations } from '../hooks/useOperations';
import { getErrorMessage } from '../services/api';
import { ProductType, type Product } from '../types';
import { Plus, Trash2 } from 'lucide-react';

const typeLabel = (t: ProductType) => {
  switch (t) {
    case ProductType.RawMaterial: return 'Hammadde';
    case ProductType.SemiFinished: return 'Yarı mamül';
    case ProductType.Finished: return 'Mamül';
    case ProductType.Consumable: return 'Sarf';
    default: return '-';
  }
};

type DurationUnit = 'seconds' | 'minutes' | 'hours' | 'days';

const unitToMinutes: Record<DurationUnit, number> = {
  seconds: 1 / 60,
  minutes: 1,
  hours: 60,
  days: 1440,
};

const unitLabel: Record<DurationUnit, string> = {
  seconds: 'sn',
  minutes: 'dk',
  hours: 'sa',
  days: 'gün',
};

/** Convert stored minutes into a display value + preferred unit. */
const minutesToDisplay = (minutes: number): { durationValue: number; durationUnit: DurationUnit } => {
  if (minutes > 0 && minutes < 1) {
    return { durationValue: Math.round(minutes * 60), durationUnit: 'seconds' };
  }
  if (minutes >= 1440 && minutes % 1440 === 0) {
    return { durationValue: minutes / 1440, durationUnit: 'days' };
  }
  if (minutes >= 60 && minutes % 60 === 0) {
    return { durationValue: minutes / 60, durationUnit: 'hours' };
  }
  return { durationValue: minutes, durationUnit: 'minutes' };
};

const toMinutes = (value: number, unit: DurationUnit): number =>
  Math.round(value * unitToMinutes[unit]);

const formatDuration = (minutes: number) => {
  if (minutes < 1) return `${Math.round(minutes * 60)} sn`;
  if (minutes < 60) return `${minutes} dk`;
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  return m ? `${h} sa ${m} dk` : `${h} sa`;
};

interface BomModalProps {
  product: Product | null;
  onClose: () => void;
}

type LineForm = { componentProductId: string; quantity: number };
type OpForm = { operationId: string; durationValue: number; durationUnit: DurationUnit };

export const BomModal = ({ product, onClose }: BomModalProps) => {
  const productId = product?.id ?? null;
  const { data: bom, isLoading } = useBom(productId);
  const { data: products } = useProducts();
  const { data: operations } = useOperations();
  const upsertMutation = useUpsertBom();
  const deleteMutation = useDeleteBom();

  const [lines, setLines] = useState<LineForm[]>([]);
  const [opLines, setOpLines] = useState<OpForm[]>([]);

  useEffect(() => {
    if (bom?.lines) {
      setLines(bom.lines.map(l => ({
        componentProductId: l.componentProductId,
        quantity: l.quantity,
      })));
      setOpLines((bom.operations ?? []).map(o => {
        const display = minutesToDisplay(o.durationMinutes);
        return {
          operationId: o.operationId,
          durationValue: display.durationValue,
          durationUnit: display.durationUnit,
        };
      }));
    } else if (!isLoading && productId) {
      setLines([]);
      setOpLines([]);
    }
  }, [bom, isLoading, productId]);

  const flatProducts = useMemo(() => {
    const list: Product[] = [];
    for (const p of products ?? []) {
      if (p.variants?.length) {
        list.push(...p.variants);
      } else {
        list.push(p);
      }
    }
    return list;
  }, [products]);

  const componentOptions = flatProducts.filter(p =>
    p.id !== productId &&
    (p.productType === ProductType.RawMaterial
      || p.productType === ProductType.SemiFinished
      || p.productType === ProductType.Consumable)
  );

  const activeOperations = (operations ?? []).filter(o => o.isActive);
  const totalDurationMinutes = opLines.reduce(
    (sum, o) => sum + toMinutes(o.durationValue || 0, o.durationUnit),
    0
  );

  const handleSave = (e: React.FormEvent) => {
    e.preventDefault();
    if (!productId) return;
    const valid = lines.filter(l => l.componentProductId && l.quantity > 0);
    if (valid.length === 0) return alert('En az bir bileşen ekleyiniz.');

    const validOps = opLines.filter(o => {
      if (!o.operationId) return false;
      return toMinutes(o.durationValue || 0, o.durationUnit) > 0;
    });
    const opIds = validOps.map(o => o.operationId);
    if (opIds.length !== new Set(opIds).size) {
      return alert('Aynı operasyon birden fazla eklenemez.');
    }

    upsertMutation.mutate(
      {
        productId,
        data: {
          lines: valid,
          operations: validOps.map((o, i) => ({
            operationId: o.operationId,
            sequence: i + 1,
            durationMinutes: toMinutes(o.durationValue, o.durationUnit),
          })),
        },
      },
      {
        onSuccess: () => onClose(),
        onError: err => alert(getErrorMessage(err, 'Reçete kaydedilemedi.')),
      }
    );
  };

  const handleDelete = () => {
    if (!productId || !bom) return;
    if (!window.confirm('Bu ürünün reçetesini silmek istediğinize emin misiniz?')) return;
    deleteMutation.mutate(productId, {
      onSuccess: () => onClose(),
      onError: err => alert(getErrorMessage(err, 'Reçete silinemedi.')),
    });
  };

  if (!product) return null;

  return (
    <Modal isOpen={!!product} onClose={onClose} title={`Reçete: ${product.name}`}>
      {isLoading ? (
        <div className="text-slate-500 py-6">Yükleniyor...</div>
      ) : (
        <form onSubmit={handleSave} className="space-y-5">
          <p className="text-sm text-slate-500">
            Bir birim {product.name} için gereken bileşenler ve operasyon adımları. Üretim emri henüz yok; yalnızca tanım.
          </p>

          <div>
            <h3 className="text-sm font-semibold text-slate-700 mb-2">Bileşenler</h3>
            <div className="space-y-2 max-h-48 overflow-y-auto">
              {lines.map((line, index) => (
                <div key={index} className="grid grid-cols-12 gap-2 items-center">
                  <select
                    className="col-span-7 border border-slate-300 rounded-lg px-2 py-1.5 text-sm bg-white"
                    value={line.componentProductId}
                    onChange={e => {
                      const next = [...lines];
                      next[index] = { ...next[index], componentProductId: e.target.value };
                      setLines(next);
                    }}
                  >
                    <option value="">Bileşen seç...</option>
                    {componentOptions.map(c => (
                      <option key={c.id} value={c.id}>
                        {c.name} ({typeLabel(c.productType)}) — {c.sku}
                      </option>
                    ))}
                  </select>
                  <input
                    type="number"
                    min="0.0001"
                    step="any"
                    className="col-span-3 border border-slate-300 rounded-lg px-2 py-1.5 text-sm"
                    value={line.quantity}
                    onChange={e => {
                      const next = [...lines];
                      next[index] = { ...next[index], quantity: parseFloat(e.target.value) || 0 };
                      setLines(next);
                    }}
                  />
                  <button
                    type="button"
                    className="col-span-2 text-red-500 hover:bg-red-50 p-2 rounded-lg flex justify-center"
                    onClick={() => setLines(lines.filter((_, i) => i !== index))}
                  >
                    <Trash2 size={16} />
                  </button>
                </div>
              ))}
            </div>
            <button
              type="button"
              onClick={() => setLines([...lines, { componentProductId: '', quantity: 1 }])}
              className="mt-2 text-sm text-blue-600 hover:bg-blue-50 px-2 py-1 rounded flex items-center gap-1"
            >
              <Plus size={16} /> Bileşen ekle
            </button>
          </div>

          <div className="border-t border-slate-100 pt-4">
            <div className="flex items-center justify-between mb-2">
              <h3 className="text-sm font-semibold text-slate-700">Operasyon adımları</h3>
              {opLines.length > 0 && (
                <span className="text-xs text-slate-500">Toplam süre: {formatDuration(totalDurationMinutes)}</span>
              )}
            </div>
            {activeOperations.length === 0 && (
              <p className="text-xs text-amber-600 mb-2">
                Önce Operasyonlar menüsünden operasyon tanımı ekleyin.
              </p>
            )}
            <div className="space-y-2 max-h-48 overflow-y-auto">
              {opLines.map((line, index) => (
                <div key={index} className="grid grid-cols-12 gap-2 items-center">
                  <span className="col-span-1 text-xs text-slate-400 text-center">{index + 1}</span>
                  <select
                    className="col-span-5 border border-slate-300 rounded-lg px-2 py-1.5 text-sm bg-white"
                    value={line.operationId}
                    onChange={e => {
                      const next = [...opLines];
                      next[index] = { ...next[index], operationId: e.target.value };
                      setOpLines(next);
                    }}
                  >
                    <option value="">Operasyon seç...</option>
                    {activeOperations.map(op => (
                      <option key={op.id} value={op.id}>{op.name}</option>
                    ))}
                  </select>
                  <input
                    type="number"
                    min="0.0001"
                    step="any"
                    title="Süre"
                    placeholder="süre"
                    className="col-span-3 border border-slate-300 rounded-lg px-2 py-1.5 text-sm"
                    value={line.durationValue}
                    onChange={e => {
                      const next = [...opLines];
                      next[index] = { ...next[index], durationValue: parseFloat(e.target.value) || 0 };
                      setOpLines(next);
                    }}
                  />
                  <select
                    className="col-span-2 border border-slate-300 rounded-lg px-1 py-1.5 text-sm bg-white"
                    value={line.durationUnit}
                    onChange={e => {
                      const next = [...opLines];
                      next[index] = { ...next[index], durationUnit: e.target.value as DurationUnit };
                      setOpLines(next);
                    }}
                  >
                    {(Object.keys(unitLabel) as DurationUnit[]).map(u => (
                      <option key={u} value={u}>{unitLabel[u]}</option>
                    ))}
                  </select>
                  <button
                    type="button"
                    className="col-span-1 text-red-500 hover:bg-red-50 p-2 rounded-lg flex justify-center"
                    onClick={() => setOpLines(opLines.filter((_, i) => i !== index))}
                  >
                    <Trash2 size={16} />
                  </button>
                </div>
              ))}
            </div>
            <button
              type="button"
              onClick={() => setOpLines([...opLines, { operationId: '', durationValue: 10, durationUnit: 'minutes' }])}
              className="mt-2 text-sm text-blue-600 hover:bg-blue-50 px-2 py-1 rounded flex items-center gap-1"
            >
              <Plus size={16} /> Operasyon ekle
            </button>
          </div>

          <div className="pt-4 flex justify-between border-t border-slate-100">
            <div>
              {bom && (
                <button
                  type="button"
                  onClick={handleDelete}
                  disabled={deleteMutation.isPending}
                  className="px-3 py-2 text-red-600 hover:bg-red-50 rounded-lg text-sm"
                >
                  Reçeteyi sil
                </button>
              )}
            </div>
            <div className="flex gap-2">
              <button type="button" onClick={onClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
                İptal
              </button>
              <button
                type="submit"
                disabled={upsertMutation.isPending}
                className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg disabled:opacity-50"
              >
                Kaydet
              </button>
            </div>
          </div>
        </form>
      )}
    </Modal>
  );
};
