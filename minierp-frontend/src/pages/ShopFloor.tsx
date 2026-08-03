import { useMemo, useState } from 'react';
import { CheckCircle2 } from 'lucide-react';
import {
  Bar,
  BarChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { LoadingBlock } from '../components/LoadingBlock';
import { Modal } from '../components/Modal';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useToast, useConfirm } from '../components/feedback';
import {
  useShopFloorQueue,
  useWorkCenterLoad,
  useCompleteProductionOperation,
} from '../hooks/useProductionOrders';
import { useWorkCenters } from '../hooks/useWorkCenters';
import type { ShopFloorQueueItem } from '../types';

const formatDateTime = (iso?: string | null) => {
  if (!iso) return '—';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' });
};

function QueueTimeline({ items }: { items: ShopFloorQueueItem[] }) {
  const withPlan = items.filter(i => i.plannedStart && i.plannedEnd);
  if (withPlan.length === 0) return null;

  const starts = withPlan.map(i => new Date(i.plannedStart!).getTime());
  const ends = withPlan.map(i => new Date(i.plannedEnd!).getTime());
  const minT = Math.min(...starts);
  const maxT = Math.max(...ends);
  const span = Math.max(1, maxT - minT);

  return (
    <div className="card p-4">
      <h3 className="mb-3 text-sm font-semibold text-slate-800">Planlanan kuyruk zaman çizelgesi</h3>
      <div className="space-y-2">
        {withPlan.map(item => {
          const s = new Date(item.plannedStart!).getTime();
          const e = new Date(item.plannedEnd!).getTime();
          const left = ((s - minT) / span) * 100;
          const width = Math.max(2, ((e - s) / span) * 100);
          return (
            <div key={`${item.productionOrderId}-${item.productionOrderOperationId}`} className="space-y-1">
              <div className="flex justify-between text-xs text-slate-500">
                <span className="font-medium text-slate-700">
                  {item.orderNumber} · {item.operationName}
                </span>
                <span>
                  {formatDateTime(item.plannedStart)} – {formatDateTime(item.plannedEnd)}
                </span>
              </div>
              <div className="relative h-3 rounded-full bg-slate-100">
                <div
                  className="absolute inset-y-0 rounded-full bg-brand-500/80"
                  style={{ left: `${left}%`, width: `${width}%` }}
                  title={item.productName}
                />
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}

export const ShopFloor = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const { data: workCenters } = useWorkCenters();
  const [workCenterId, setWorkCenterId] = useState('');
  const { data: queue, isLoading, isError } = useShopFloorQueue(workCenterId || null);
  const { data: load, isLoading: loadLoading } = useWorkCenterLoad();
  const completeMutation = useCompleteProductionOperation();

  const [reportItem, setReportItem] = useState<ShopFloorQueueItem | null>(null);
  const [qty, setQty] = useState(0);
  const [scrapQty, setScrapQty] = useState(0);
  const [scrapReason, setScrapReason] = useState('');
  const [reworkQty, setReworkQty] = useState(0);
  const [reworkReason, setReworkReason] = useState('');

  const activeCenters = (workCenters ?? []).filter(w => w.isActive);

  const chartData = useMemo(
    () =>
      (load ?? []).map(l => ({
        name: l.code || l.name,
        load: l.loadRatio != null ? Math.round(Number(l.loadRatio) * 100) : l.remainingMinutes,
        remainingMinutes: l.remainingMinutes,
        openOps: l.openOperationCount,
      })),
    [load]
  );

  const openReport = (item: ShopFloorQueueItem) => {
    setReportItem(item);
    setQty(Math.min(1, item.maxCompletableQuantity) || 0);
    setScrapQty(0);
    setScrapReason('');
    setReworkQty(0);
    setReworkReason('');
  };

  const handleComplete = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!reportItem) return;
    if (qty < 0 || scrapQty < 0 || reworkQty < 0) {
      toast.error('Miktarlar negatif olamaz.');
      return;
    }
    if (qty === 0 && scrapQty === 0 && reworkQty === 0) {
      toast.error('İyi ürün, fire veya yeniden iş miktarından en az biri sıfırdan büyük olmalı.');
      return;
    }
    if (qty > reportItem.maxCompletableQuantity) {
      toast.error(`İyi ürün en fazla ${reportItem.maxCompletableQuantity} olabilir.`);
      return;
    }
    if (scrapQty > reportItem.maxScrapableQuantity) {
      toast.error(`Fire en fazla ${reportItem.maxScrapableQuantity} olabilir.`);
      return;
    }
    if (reworkQty > reportItem.maxReworkableQuantity) {
      toast.error(`Yeniden iş en fazla ${reportItem.maxReworkableQuantity} olabilir.`);
      return;
    }
    if (qty + scrapQty + reworkQty > reportItem.maxScrapableQuantity) {
      toast.error(`İyi + fire + yeniden iş toplamı WIP'i (${reportItem.maxScrapableQuantity}) aşamaz.`);
      return;
    }
    if (scrapQty > 0 && !scrapReason.trim()) {
      toast.error('Fire için neden giriniz.');
      return;
    }
    if (reworkQty > 0 && !reworkReason.trim()) {
      toast.error('Yeniden iş için neden giriniz.');
      return;
    }
    const ok = await confirm({
      title: 'Miktar bildir',
      message: `${reportItem.orderNumber} / ${reportItem.operationName}: ${qty} iyi, ${scrapQty} fire, ${reworkQty} yeniden iş.`,
      confirmLabel: 'Bildir',
      tone: 'primary',
    });
    if (!ok) return;
    completeMutation.mutate(
      {
        orderId: reportItem.productionOrderId,
        operationId: reportItem.productionOrderOperationId,
        quantity: qty,
        scrapQuantity: scrapQty,
        scrapReason: scrapQty > 0 ? scrapReason.trim() : null,
        reworkQuantity: reworkQty,
        reworkReason: reworkQty > 0 ? reworkReason.trim() : null,
      },
      {
        onSuccess: () => setReportItem(null),
        onError: err => toast.apiError(err),
      }
    );
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Atölye Terminali"
        description="İş merkezi kuyruğundan hızlı miktar bildirimi ve yük görünümü."
        actions={
          <div className="min-w-[14rem]">
            <label className="field-label">İş merkezi</label>
            <select
              className="field-input"
              value={workCenterId}
              onChange={e => setWorkCenterId(e.target.value)}
            >
              <option value="">Tümü</option>
              {activeCenters.map(wc => (
                <option key={wc.id} value={wc.id}>
                  {wc.code} — {wc.name}
                </option>
              ))}
            </select>
          </div>
        }
      />

      <div className="card p-4">
        <h3 className="mb-3 text-sm font-semibold text-slate-800">İş merkezi yükü</h3>
        {loadLoading ? (
          <LoadingBlock rows={3} />
        ) : chartData.length === 0 ? (
          <p className="text-sm text-slate-500">Yük verisi yok.</p>
        ) : (
          <div className="h-56">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={chartData} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                <YAxis tick={{ fontSize: 11 }} />
                <Tooltip
                  formatter={(value, _name, item) => {
                    const row = item?.payload as { remainingMinutes?: number; openOps?: number } | undefined;
                    const loadRatioExists = (load ?? []).some(l => l.loadRatio != null);
                    if (loadRatioExists) {
                      return [`%${value}`, 'Yük oranı'];
                    }
                    return [
                      `${value} dk (açık op: ${row?.openOps ?? 0})`,
                      'Kalan süre',
                    ];
                  }}
                />
                <Bar dataKey="load" fill="#0f766e" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        )}
      </div>

      <QueueTimeline items={queue ?? []} />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Kuyruk yüklenirken hata oluştu."
        emptyText="Bu filtre için bekleyen operasyon yok."
        searchPlaceholder="Emir no veya ürün ara…"
        rows={queue ?? []}
        rowKey={r => `${r.productionOrderId}-${r.productionOrderOperationId}`}
        columns={[
          {
            id: 'order',
            header: 'Emir',
            searchValue: r => r.orderNumber,
            cell: r => <span className="font-mono font-medium text-slate-800">{r.orderNumber}</span>,
          },
          {
            id: 'product',
            header: 'Ürün',
            searchValue: r => r.productName,
            cell: r => (
              <>
                <div className="font-medium text-slate-900">{r.productName}</div>
                <div className="text-xs text-slate-400">{r.productSku}</div>
              </>
            ),
          },
          {
            id: 'op',
            header: 'Operasyon',
            searchValue: r => r.operationName,
            cell: r => (
              <>
                <div className="font-medium">
                  {r.sequence}. {r.operationName}
                </div>
                <div className="text-xs text-slate-400">
                  {r.workCenterName || r.workCenterCode || '—'} · {r.durationMinutes} dk
                </div>
              </>
            ),
          },
          {
            id: 'qty',
            header: 'İlerleme',
            cell: r => (
              <div className="text-sm">
                <div>
                  {r.completedQuantity}/{r.orderQuantity}
                </div>
                <div className="text-xs text-slate-500">
                  WIP {r.inWipQuantity} · kalan {r.maxCompletableQuantity}
                </div>
              </div>
            ),
          },
          {
            id: 'plan',
            header: 'Plan',
            cell: r => (
              <div className="text-xs text-slate-500">
                {r.plannedStart || r.plannedEnd ? (
                  <>
                    <div>{formatDateTime(r.plannedStart)}</div>
                    <div>{formatDateTime(r.plannedEnd)}</div>
                  </>
                ) : (
                  '—'
                )}
              </div>
            ),
          },
          {
            id: 'actions',
            header: 'İşlem',
            className: 'text-right',
            cell: r => (
              <button
                type="button"
                onClick={() => openReport(r)}
                disabled={r.maxCompletableQuantity <= 0 && r.maxScrapableQuantity <= 0}
                className="btn-primary py-1.5 text-sm"
              >
                <CheckCircle2 size={14} /> Bildir
              </button>
            ),
          },
        ]}
      />

      <Modal
        isOpen={!!reportItem}
        onClose={() => setReportItem(null)}
        title={reportItem ? `Bildir: ${reportItem.orderNumber}` : 'Bildir'}
      >
        {reportItem && (
          <form onSubmit={handleComplete} className="space-y-4">
            <p className="text-sm text-slate-600">
              {reportItem.productName} — {reportItem.sequence}. {reportItem.operationName}
            </p>
            <div className="grid grid-cols-3 gap-3">
              <div>
                <label className="field-label">
                  İyi ürün (max {reportItem.maxCompletableQuantity})
                </label>
                <input
                  type="number"
                  min={0}
                  max={reportItem.maxCompletableQuantity}
                  className="field-input"
                  value={qty}
                  onChange={e => setQty(Number(e.target.value))}
                />
              </div>
              <div>
                <label className="field-label">
                  Fire (max {reportItem.maxScrapableQuantity})
                </label>
                <input
                  type="number"
                  min={0}
                  max={reportItem.maxScrapableQuantity}
                  className="field-input"
                  value={scrapQty}
                  onChange={e => setScrapQty(Number(e.target.value))}
                />
              </div>
              <div>
                <label className="field-label">
                  Yeniden iş (max {reportItem.maxReworkableQuantity})
                </label>
                <input
                  type="number"
                  min={0}
                  max={reportItem.maxReworkableQuantity}
                  className="field-input"
                  value={reworkQty}
                  onChange={e => setReworkQty(Number(e.target.value))}
                  disabled={reportItem.maxReworkableQuantity <= 0}
                />
              </div>
            </div>
            <div>
              <label className="field-label">Fire nedeni</label>
              <input
                className="field-input"
                value={scrapReason}
                onChange={e => setScrapReason(e.target.value)}
                placeholder={scrapQty > 0 ? 'Zorunlu' : 'Opsiyonel'}
              />
            </div>
            <div>
              <label className="field-label">Yeniden iş nedeni</label>
              <input
                className="field-input"
                value={reworkReason}
                onChange={e => setReworkReason(e.target.value)}
                placeholder={reworkQty > 0 ? 'Zorunlu' : 'Opsiyonel'}
                disabled={reportItem.maxReworkableQuantity <= 0}
              />
              {reportItem.maxReworkableQuantity > 0 && (
                <p className="mt-1 text-xs text-slate-500">
                  Yeniden iş stok hareketi oluşturmaz; miktar bir önceki operasyona döner.
                </p>
              )}
            </div>
            <ModalFormFooter
              onCancel={() => setReportItem(null)}
              submitLabel="Bildir"
              isSubmitting={completeMutation.isPending}
            />
          </form>
        )}
      </Modal>
    </div>
  );
};
