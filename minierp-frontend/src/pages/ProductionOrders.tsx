import { useMemo, useState, useEffect } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Plus, Trash2, Eye, Play, CheckCircle2, XCircle, Scissors, Ban, Undo2 } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { LoadingBlock } from '../components/LoadingBlock';
import { useToast, useConfirm } from '../components/feedback';
import { useProducts } from '../hooks/useProducts';
import { useWarehouses } from '../hooks/useWarehouses';
import {
  useProductionOrders,
  useCreateProductionOrder,
  useReleaseProductionOrder,
  useCompleteProductionOperation,
  useCancelProductionOrder,
  useDeleteProductionOrder,
  useProductionOrder,
  useReverseConfirmation,
  useShortCloseProductionOrder,
  useSplitProductionOrder,
} from '../hooks/useProductionOrders';
import {
  ProductType,
  ProductionOrderStatus,
  ProductionOrderOperationStatus,
  type Product,
  type ProductionOrderConfirmation,
} from '../types';

const statusLabel = (s: ProductionOrderStatus) => {
  switch (s) {
    case ProductionOrderStatus.Draft: return 'Taslak';
    case ProductionOrderStatus.Released: return 'Serbest';
    case ProductionOrderStatus.InProgress: return 'Devam ediyor';
    case ProductionOrderStatus.Completed: return 'Tamamlandı';
    case ProductionOrderStatus.Cancelled: return 'İptal';
    default: return '-';
  }
};

const statusTone = (s: ProductionOrderStatus): 'slate' | 'amber' | 'blue' | 'emerald' | 'rose' => {
  switch (s) {
    case ProductionOrderStatus.Draft: return 'slate';
    case ProductionOrderStatus.Released: return 'amber';
    case ProductionOrderStatus.InProgress: return 'blue';
    case ProductionOrderStatus.Completed: return 'emerald';
    case ProductionOrderStatus.Cancelled: return 'rose';
    default: return 'slate';
  }
};

const fromLocalInput = (value: string) => (value ? new Date(value).toISOString() : null);

const formatDateTime = (iso?: string | null) => {
  if (!iso) return '—';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' });
};

function PlannedTimeline({
  plannedStart,
  plannedEnd,
}: {
  plannedStart?: string | null;
  plannedEnd?: string | null;
}) {
  if (!plannedStart || !plannedEnd) return null;
  const start = new Date(plannedStart).getTime();
  const end = new Date(plannedEnd).getTime();
  if (Number.isNaN(start) || Number.isNaN(end) || end <= start) return null;

  const now = Date.now();
  const span = end - start;
  const progress = Math.min(1, Math.max(0, (now - start) / span));
  const pct = Math.round(progress * 100);

  return (
    <div>
      <h3 className="text-sm font-semibold text-slate-700 mb-2">Planlanan zaman çizelgesi</h3>
      <div className="rounded-lg border border-slate-200 bg-slate-50 p-3">
        <div className="mb-1.5 flex justify-between text-xs text-slate-500">
          <span>{formatDateTime(plannedStart)}</span>
          <span>{formatDateTime(plannedEnd)}</span>
        </div>
        <div className="relative h-3 overflow-hidden rounded-full bg-slate-200">
          <div
            className="absolute inset-y-0 left-0 rounded-full bg-brand-500/80"
            style={{ width: '100%' }}
          />
          <div
            className="absolute inset-y-0 left-0 rounded-full bg-brand-700"
            style={{ width: `${pct}%` }}
            title={`İlerleme ~${pct}%`}
          />
        </div>
        <p className="mt-1.5 text-xs text-slate-500">
          {now < start ? 'Henüz başlamadı' : now > end ? 'Planlanan süre doldu' : `Zaman ilerlemesi ~${pct}%`}
        </p>
      </div>
    </div>
  );
}

export const ProductionOrders = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const [searchParams] = useSearchParams();
  const { data: orders, isLoading, isError } = useProductionOrders();
  const { data: products } = useProducts();
  const { data: warehouses } = useWarehouses();
  const createMutation = useCreateProductionOrder();
  const releaseMutation = useReleaseProductionOrder();
  const cancelMutation = useCancelProductionOrder();
  const deleteMutation = useDeleteProductionOrder();

  const [isFormOpen, setIsFormOpen] = useState(() => {
    return !!(searchParams.get('productId') && searchParams.get('quantity'));
  });
  const [detailId, setDetailId] = useState<string | null>(null);
  const [listTab, setListTab] = useState<'orders' | 'scraps'>('orders');
  const [productId, setProductId] = useState(searchParams.get('productId') ?? '');
  const [quantity, setQuantity] = useState(Number(searchParams.get('quantity') ?? 1) || 1);
  const [description, setDescription] = useState('');
  const [warehouseId, setWarehouseId] = useState('');
  const [plannedStart, setPlannedStart] = useState('');
  const [plannedEnd, setPlannedEnd] = useState('');
  const salesOrderId = searchParams.get('salesOrderId');

  const scrapRows = useMemo(() => {
    const rows: {
      key: string;
      orderId: string;
      orderNumber: string;
      productName: string;
      productSku: string;
      operationName: string;
      sequence: number;
      scrapQuantity: number;
      scrapReason: string | null;
      isReversed: boolean;
      createdAt: string;
    }[] = [];
    for (const order of orders ?? []) {
      for (const c of order.confirmations ?? []) {
        if ((c.scrapQuantity ?? 0) <= 0) continue;
        rows.push({
          key: c.id,
          orderId: order.id,
          orderNumber: order.orderNumber,
          productName: order.productName,
          productSku: order.productSku,
          operationName: c.operationName,
          sequence: c.sequence,
          scrapQuantity: c.scrapQuantity,
          scrapReason: c.scrapReason ?? null,
          isReversed: c.isReversed,
          createdAt: c.createdAt,
        });
      }
    }
    return rows.sort(
      (a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()
    );
  }, [orders]);

  const activeScrapTotal = useMemo(
    () => scrapRows.filter(r => !r.isReversed).reduce((sum, r) => sum + r.scrapQuantity, 0),
    [scrapRows]
  );

  const makeableProducts = useMemo(() => {
    const list: Product[] = [];
    for (const p of products ?? []) {
      const candidates = p.variants?.length ? p.variants : [p];
      for (const c of candidates) {
        if (c.productType === ProductType.SemiFinished || c.productType === ProductType.Finished) {
          list.push(c);
        }
      }
    }
    return list;
  }, [products]);

  const activeWarehouses = (warehouses ?? []).filter(w => w.isActive);

  const resetForm = () => {
    setProductId('');
    setQuantity(1);
    setDescription('');
    setWarehouseId('');
    setPlannedStart('');
    setPlannedEnd('');
  };

  const handleCreate = (e: React.FormEvent) => {
    e.preventDefault();
    if (!productId) return toast.error('Ürün seçiniz.');
    createMutation.mutate(
      {
        productId,
        quantity,
        warehouseId: warehouseId || null,
        salesOrderId: salesOrderId || null,
        description: description || null,
        plannedStart: fromLocalInput(plannedStart),
        plannedEnd: fromLocalInput(plannedEnd),
      },
      {
        onSuccess: () => {
          setIsFormOpen(false);
          resetForm();
        },
        onError: err => toast.apiError(err, 'Üretim emri oluşturulamadı.'),
      }
    );
  };

  const onError = (err: unknown) => toast.apiError(err);

  return (
    <div className="space-y-6">
      <PageHeader
        title="Üretim Emirleri"
        description="Taslak → Serbest bırak → adım adım miktar bildir. Son adımda bildirilen kadar stok uygulanır."
        actions={
          <button
            type="button"
            onClick={() => {
              resetForm();
              setIsFormOpen(true);
            }}
            className="btn-primary"
          >
            <Plus size={18} /> Yeni Emir
          </button>
        }
      />

      <div className="flex flex-wrap items-center gap-2">
        <button
          type="button"
          onClick={() => setListTab('orders')}
          className={
            listTab === 'orders'
              ? 'rounded-lg bg-slate-800 px-3 py-1.5 text-sm text-white'
              : 'rounded-lg bg-slate-100 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-200'
          }
        >
          Emirler
        </button>
        <button
          type="button"
          onClick={() => setListTab('scraps')}
          className={
            listTab === 'scraps'
              ? 'rounded-lg bg-slate-800 px-3 py-1.5 text-sm text-white'
              : 'rounded-lg bg-slate-100 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-200'
          }
        >
          Fireler
          {activeScrapTotal > 0 && (
            <span className="ml-1.5 rounded-full bg-rose-100 px-1.5 py-0.5 text-xs text-rose-700">
              {activeScrapTotal}
            </span>
          )}
        </button>
      </div>

      {listTab === 'scraps' ? (
        <>
          <p className="text-sm text-slate-600">
            Aktif fire toplamı: <span className="font-semibold text-slate-900">{activeScrapTotal}</span>
            {scrapRows.some(r => r.isReversed) && (
              <span className="text-slate-400">
                {' '}
                (geri alınanlar listede gri gösterilir)
              </span>
            )}
          </p>
          <DataTable
            isLoading={isLoading}
            isError={isError}
            errorText="Fireler yüklenirken hata oluştu."
            emptyText="Henüz fire bildirimi yok."
            searchPlaceholder="Emir, ürün veya neden ara…"
            rows={scrapRows}
            rowKey={r => r.key}
            columns={[
              {
                id: 'date',
                header: 'Tarih',
                cell: r => (
                  <span className="text-xs text-slate-500">{formatDateTime(r.createdAt)}</span>
                ),
              },
              {
                id: 'order',
                header: 'Emir',
                searchValue: r => r.orderNumber,
                cell: r => (
                  <button
                    type="button"
                    className="font-mono font-medium text-blue-700 hover:underline"
                    onClick={() => setDetailId(r.orderId)}
                  >
                    {r.orderNumber}
                  </button>
                ),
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
                  <span>
                    {r.sequence}. {r.operationName}
                  </span>
                ),
              },
              {
                id: 'qty',
                header: 'Fire',
                className: 'text-right',
                cell: r => (
                  <span className={`font-semibold ${r.isReversed ? 'text-slate-400' : 'text-rose-700'}`}>
                    {r.scrapQuantity}
                  </span>
                ),
              },
              {
                id: 'reason',
                header: 'Neden',
                searchValue: r => r.scrapReason,
                cell: r => (
                  <span className="text-sm text-slate-600">{r.scrapReason || '—'}</span>
                ),
              },
              {
                id: 'status',
                header: 'Durum',
                cell: r =>
                  r.isReversed ? (
                    <StatusBadge tone="slate">Geri alındı</StatusBadge>
                  ) : (
                    <StatusBadge tone="rose">Aktif</StatusBadge>
                  ),
              },
              {
                id: 'actions',
                header: '',
                className: 'text-right',
                cell: r => (
                  <button
                    type="button"
                    title="Emri aç"
                    onClick={() => setDetailId(r.orderId)}
                    className="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100"
                  >
                    <Eye size={16} />
                  </button>
                ),
              },
            ]}
          />
        </>
      ) : (
      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Veriler yüklenirken hata oluştu."
        emptyText="Henüz üretim emri yok. Reçetede en az bir operasyon tanımlı olmalıdır."
        searchPlaceholder="Emir no veya ürün ara…"
        rows={orders ?? []}
        rowKey={o => o.id}
        columns={[
          {
            id: 'orderNumber',
            header: 'Emir No',
            searchValue: o => o.orderNumber,
            cell: o => <span className="font-mono font-medium text-slate-800">{o.orderNumber}</span>,
          },
          {
            id: 'product',
            header: 'Ürün',
            searchValue: o => o.productName,
            cell: o => (
              <>
                <div className="font-medium text-slate-900">{o.productName}</div>
                <div className="text-xs text-slate-400">{o.productSku}</div>
                {o.salesOrderNumber && (
                  <div className="text-xs text-slate-500 mt-0.5">Sipariş: {o.salesOrderNumber}</div>
                )}
              </>
            ),
          },
          {
            id: 'quantity',
            header: 'Miktar',
            cell: o => (
              <div>
                <div>{o.quantity}</div>
                {(o.producedQuantity > 0 || o.scrappedQuantity > 0) && (
                  <div className="text-xs text-slate-500">
                    Üretilen {o.producedQuantity}
                    {o.scrappedQuantity > 0 ? ` / Fire ${o.scrappedQuantity}` : ''}
                  </div>
                )}
              </div>
            ),
          },
          {
            id: 'operation',
            header: 'Operasyon',
            cell: o => (
              <span className="text-xs text-slate-600">
                {o.completedOperationCount}/{o.operations?.length ?? 0}
              </span>
            ),
          },
          {
            id: 'duration',
            header: 'Süre (dk)',
            cell: o => o.estimatedDurationMinutes || '—',
          },
          {
            id: 'status',
            header: 'Durum',
            cell: o => <StatusBadge tone={statusTone(o.status)}>{statusLabel(o.status)}</StatusBadge>,
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: o => (
              <div className="flex justify-end gap-1">
                <button
                  type="button"
                  title="Detay"
                  aria-label="Detay"
                  onClick={() => setDetailId(o.id)}
                  className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                >
                  <Eye size={16} />
                </button>
                {o.status === ProductionOrderStatus.Draft && (
                  <>
                    <button
                      type="button"
                      title="Serbest bırak"
                      aria-label="Serbest bırak"
                      onClick={() => releaseMutation.mutate(o.id, { onError })}
                      className="rounded-lg p-1.5 text-amber-600 hover:bg-amber-50"
                    >
                      <Play size={16} />
                    </button>
                    <button
                      type="button"
                      title="Sil"
                      aria-label="Sil"
                      onClick={async () => {
                        const ok = await confirm({
                          title: 'Üretim emrini sil',
                          message: `${o.orderNumber} silinsin mi?`,
                          confirmLabel: 'Sil',
                          tone: 'danger',
                        });
                        if (ok) {
                          deleteMutation.mutate(o.id, { onError });
                        }
                      }}
                      className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                    >
                      <Trash2 size={16} />
                    </button>
                    <button
                      type="button"
                      title="İptal"
                      aria-label="İptal"
                      onClick={() => cancelMutation.mutate(o.id, { onError })}
                      className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                    >
                      <XCircle size={16} />
                    </button>
                  </>
                )}
                {(o.status === ProductionOrderStatus.Released ||
                  o.status === ProductionOrderStatus.InProgress) && (
                  <button
                    type="button"
                    title="İptal"
                    aria-label="İptal"
                    onClick={() => cancelMutation.mutate(o.id, { onError })}
                    className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                  >
                    <XCircle size={16} />
                  </button>
                )}
              </div>
            ),
          },
        ]}
      />
      )}

      <Modal isOpen={isFormOpen} onClose={() => setIsFormOpen(false)} title="Yeni üretim emri">
        <form onSubmit={handleCreate} className="space-y-4">
          <div>
            <label className="field-label">Ürün (yarı mamül / mamül)</label>
            <select
              className="field-input"
              value={productId}
              onChange={e => setProductId(e.target.value)}
              required
            >
              <option value="">-- Seç --</option>
              {makeableProducts.map(p => (
                <option key={p.id} value={p.id}>
                  {p.name} ({p.sku})
                </option>
              ))}
            </select>
          </div>
          <div>
            <label className="field-label">Miktar</label>
            <input
              type="number"
              min={1}
              className="field-input"
              value={quantity}
              onChange={e => setQuantity(Number(e.target.value))}
              required
            />
          </div>
          <div>
            <label className="field-label">Depo (opsiyonel)</label>
            <select
              className="field-input"
              value={warehouseId}
              onChange={e => setWarehouseId(e.target.value)}
            >
              <option value="">Varsayılan</option>
              {activeWarehouses.map(w => (
                <option key={w.id} value={w.id}>
                  {w.code} — {w.name}
                </option>
              ))}
            </select>
          </div>
          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="field-label">Planlanan başlangıç</label>
              <input
                type="datetime-local"
                className="field-input"
                value={plannedStart}
                onChange={e => setPlannedStart(e.target.value)}
              />
            </div>
            <div>
              <label className="field-label">Planlanan bitiş</label>
              <input
                type="datetime-local"
                className="field-input"
                value={plannedEnd}
                onChange={e => setPlannedEnd(e.target.value)}
              />
            </div>
          </div>
          <div>
            <label className="field-label">Açıklama</label>
            <input
              className="field-input"
              value={description}
              onChange={e => setDescription(e.target.value)}
            />
          </div>
          {salesOrderId && (
            <p className="text-xs text-slate-500">Satış siparişine bağlanacak.</p>
          )}
          <p className="text-xs text-slate-500">
            Reçetede en az bir operasyon (ör. Montaj, Sevkiyat) tanımlı olmalıdır.
          </p>
          <ModalFormFooter
            onCancel={() => setIsFormOpen(false)}
            submitLabel="Oluştur"
            isSubmitting={createMutation.isPending}
          />
        </form>
      </Modal>

      <ProductionOrderDetailModal orderId={detailId} onClose={() => setDetailId(null)} />
    </div>
  );
};

function ProductionOrderDetailModal({
  orderId,
  onClose,
}: {
  orderId: string | null;
  onClose: () => void;
}) {
  const toast = useToast();
  const confirm = useConfirm();
  const { data: order, isLoading } = useProductionOrder(orderId);
  const completeOpMutation = useCompleteProductionOperation();
  const reverseMutation = useReverseConfirmation();
  const shortCloseMutation = useShortCloseProductionOrder();
  const splitMutation = useSplitProductionOrder();

  const [reportOpId, setReportOpId] = useState<string | null>(null);
  const [reportQty, setReportQty] = useState(0);
  const [scrapQty, setScrapQty] = useState(0);
  const [scrapReason, setScrapReason] = useState('');
  const [reworkQty, setReworkQty] = useState(0);
  const [reworkReason, setReworkReason] = useState('');
  const [finishedLotExpiry, setFinishedLotExpiry] = useState('');
  const [finishedLotNumber, setFinishedLotNumber] = useState('');
  const [splitOpen, setSplitOpen] = useState(false);
  const [splitQty, setSplitQty] = useState(1);
  const [shortCloseReason, setShortCloseReason] = useState('');

  const reportableOps = order
    ? [...order.operations]
        .filter(o => o.maxCompletableQuantity > 0 || o.maxScrapableQuantity > 0)
        .sort((a, b) => a.sequence - b.sequence)
    : [];

  const selectedOp =
    reportableOps.find(o => o.id === reportOpId) ?? reportableOps[0] ?? null;

  useEffect(() => {
    if (selectedOp) {
      setReportOpId(selectedOp.id);
      setReportQty(q => Math.min(Math.max(0, q), selectedOp.maxCompletableQuantity));
      setScrapQty(s => Math.min(Math.max(0, s), selectedOp.maxScrapableQuantity));
      setReworkQty(r => Math.min(Math.max(0, r), selectedOp.maxReworkableQuantity ?? 0));
    } else {
      setReportOpId(null);
    }
  }, [
    selectedOp?.id,
    selectedOp?.maxCompletableQuantity,
    selectedOp?.maxScrapableQuantity,
    selectedOp?.maxReworkableQuantity,
    order?.id,
  ]);

  const canProgress =
    order &&
    (order.status === ProductionOrderStatus.Released ||
      order.status === ProductionOrderStatus.InProgress) &&
    !!selectedOp;

  const canMesActions =
    !!order &&
    (order.status === ProductionOrderStatus.Released ||
      order.status === ProductionOrderStatus.InProgress);

  const sortedOps = order
    ? [...order.operations].sort((a, b) => a.sequence - b.sequence)
    : [];
  const isLastOp =
    !!selectedOp && sortedOps.length > 0 && sortedOps[sortedOps.length - 1].id === selectedOp.id;

  const confirmations = order?.confirmations ?? [];
  const latestActiveConfirmation = useMemo(() => {
    const active = confirmations.filter(c => !c.isReversed);
    if (active.length === 0) return null;
    return active.reduce((latest, c) =>
      new Date(c.createdAt) > new Date(latest.createdAt) ? c : latest
    );
  }, [confirmations]);

  const handleCompleteNext = async () => {
    if (!order || !selectedOp) return;
    const qty = reportQty;
    const scrap = scrapQty;
    const rework = reworkQty;
    if (qty < 0 || scrap < 0 || rework < 0) {
      toast.error('Miktarlar negatif olamaz.');
      return;
    }
    if (qty === 0 && scrap === 0 && rework === 0) {
      toast.error('İyi ürün, fire veya yeniden iş miktarından en az biri sıfırdan büyük olmalı.');
      return;
    }
    if (qty > selectedOp.maxCompletableQuantity) {
      toast.error(`İyi ürün miktarı en fazla ${selectedOp.maxCompletableQuantity} olabilir.`);
      return;
    }
    if (scrap > selectedOp.maxScrapableQuantity) {
      toast.error(`Fire miktarı en fazla ${selectedOp.maxScrapableQuantity} olabilir.`);
      return;
    }
    if (rework > (selectedOp.maxReworkableQuantity ?? 0)) {
      toast.error(`Yeniden iş en fazla ${selectedOp.maxReworkableQuantity ?? 0} olabilir.`);
      return;
    }
    if (qty + scrap + rework > selectedOp.maxScrapableQuantity) {
      toast.error(`İyi + fire + yeniden iş toplamı WIP'i (${selectedOp.maxScrapableQuantity}) aşamaz.`);
      return;
    }
    if (scrap > 0 && !scrapReason.trim()) {
      toast.error('Fire için neden giriniz.');
      return;
    }
    if (rework > 0 && !reworkReason.trim()) {
      toast.error('Yeniden iş için neden giriniz.');
      return;
    }
    const needsFinishedLot = isLastOp && !!order.productTrackLots && qty > 0;
    if (needsFinishedLot && !finishedLotExpiry) {
      toast.error('Mamül lot takibi açık; SKT zorunludur.');
      return;
    }
    const parts = [
      qty > 0 ? `${qty} iyi ürün` : null,
      scrap > 0 ? `${scrap} fire` : null,
      rework > 0 ? `${rework} yeniden iş` : null,
    ].filter(Boolean);
    const msg = isLastOp
      ? `"${selectedOp.operationName}" için ${parts.join(' + ')} bildirilecek; bileşen düşer, mamül artar.`
      : `"${selectedOp.operationName}" için ${parts.join(' + ')} bildirilecek.`;
    const ok = await confirm({
      title: 'Miktar bildir',
      message: msg,
      confirmLabel: 'Bildir',
      tone: 'primary',
    });
    if (!ok) return;
    completeOpMutation.mutate(
      {
        orderId: order.id,
        operationId: selectedOp.id,
        quantity: qty,
        scrapQuantity: scrap,
        scrapReason: scrap > 0 ? scrapReason.trim() : null,
        reworkQuantity: rework,
        reworkReason: rework > 0 ? reworkReason.trim() : null,
        finishedLotExpiryDate: needsFinishedLot ? finishedLotExpiry : null,
        finishedLotNumber: needsFinishedLot && finishedLotNumber.trim()
          ? finishedLotNumber.trim()
          : null,
      },
      {
        onSuccess: () => {
          setReportQty(0);
          setScrapQty(0);
          setScrapReason('');
          setReworkQty(0);
          setReworkReason('');
          setFinishedLotExpiry('');
          setFinishedLotNumber('');
        },
        onError: err => toast.apiError(err),
      }
    );
  };

  const handleReverse = async (c: ProductionOrderConfirmation) => {
    if (!order) return;
    const ok = await confirm({
      title: 'Bildirimi geri al',
      message: `${c.operationName}: ${c.quantity} iyi / ${c.scrapQuantity} fire / ${c.reworkQuantity ?? 0} yeniden iş geri alınacak.`,
      confirmLabel: 'Geri al',
      tone: 'danger',
    });
    if (!ok) return;
    reverseMutation.mutate(
      { orderId: order.id, confirmationId: c.id },
      { onError: err => toast.apiError(err) }
    );
  };

  const handleShortClose = async () => {
    if (!order) return;
    const ok = await confirm({
      title: 'Erken kapat',
      message: `${order.orderNumber} kalan miktarla tamamlanacak. WIP fire olarak işlenebilir.`,
      confirmLabel: 'Kapat',
      tone: 'danger',
    });
    if (!ok) return;
    shortCloseMutation.mutate(
      { id: order.id, scrapReason: shortCloseReason.trim() || null },
      {
        onSuccess: () => setShortCloseReason(''),
        onError: err => toast.apiError(err),
      }
    );
  };

  const handleSplit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!order) return;
    if (splitQty < 1 || splitQty >= order.quantity) {
      toast.error(`Bölünen miktar 1–${order.quantity - 1} arasında olmalı.`);
      return;
    }
    splitMutation.mutate(
      { id: order.id, quantity: splitQty },
      {
        onSuccess: () => {
          setSplitOpen(false);
          setSplitQty(1);
        },
        onError: err => toast.apiError(err),
      }
    );
  };

  const opStatusLabel = (op: {
    status: ProductionOrderOperationStatus;
    id: string;
    completedQuantity: number;
  }) => {
    if (op.status === ProductionOrderOperationStatus.Completed) {
      return <span className="text-emerald-700 text-xs font-semibold">Tamam</span>;
    }
    if (op.status === ProductionOrderOperationStatus.InProgress || op.completedQuantity > 0) {
      return <span className="text-blue-700 text-xs font-semibold">Kısmi</span>;
    }
    if (op.id === order?.nextOperationId) {
      return <span className="text-amber-700 text-xs font-semibold">Sırada</span>;
    }
    return <span className="text-slate-400 text-xs">Bekliyor</span>;
  };

  return (
    <>
      <Modal
        isOpen={!!orderId}
        onClose={onClose}
        title={order ? `Üretim: ${order.orderNumber}` : 'Üretim emri'}
        maxWidthClass="max-w-3xl"
      >
        {isLoading && <LoadingBlock rows={5} />}
        {order && (
          <div className="space-y-4 text-sm">
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
              <div>
                <div className="text-xs text-slate-500">Ürün</div>
                <div className="font-medium">{order.productName}</div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Emir miktarı</div>
                <div className="font-medium">{order.quantity}</div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Üretilen / Fire / Rework</div>
                <div className="font-medium">
                  {order.producedQuantity} / {order.scrappedQuantity} / {order.reworkedQuantity ?? 0}
                </div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Durum</div>
                <StatusBadge tone={statusTone(order.status)}>{statusLabel(order.status)}</StatusBadge>
              </div>
              <div>
                <div className="text-xs text-slate-500">Depo</div>
                <div>{order.warehouseName || '—'}</div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Tahmini süre</div>
                <div>{order.estimatedDurationMinutes} dk</div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Planlanan başlangıç</div>
                <div>{formatDateTime(order.plannedStart)}</div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Planlanan bitiş</div>
                <div>{formatDateTime(order.plannedEnd)}</div>
              </div>
              {order.salesOrderNumber && (
                <div>
                  <div className="text-xs text-slate-500">Satış siparişi</div>
                  <Link to="/orders" className="text-blue-600 hover:underline">{order.salesOrderNumber}</Link>
                </div>
              )}
            </div>

            <PlannedTimeline plannedStart={order.plannedStart} plannedEnd={order.plannedEnd} />

            {canMesActions && (
              <div className="flex flex-wrap gap-2">
                <button
                  type="button"
                  onClick={handleShortClose}
                  disabled={shortCloseMutation.isPending}
                  className="btn-secondary text-sm"
                >
                  <Ban size={14} /> Erken kapat
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setSplitQty(1);
                    setSplitOpen(true);
                  }}
                  className="btn-secondary text-sm"
                >
                  <Scissors size={14} /> Böl
                </button>
              </div>
            )}

            {canMesActions && (
              <div>
                <label className="field-label">Erken kapat — fire nedeni (opsiyonel)</label>
                <input
                  className="field-input"
                  value={shortCloseReason}
                  onChange={e => setShortCloseReason(e.target.value)}
                  placeholder="Kalan WIP fire nedeni"
                />
              </div>
            )}

            <div>
              <h3 className="text-sm font-semibold text-slate-700 mb-2">Operasyonlar</h3>
              <div className="card overflow-x-auto">
                <table className="w-full">
                  <thead className="bg-slate-50 border-b">
                    <tr>
                      <th className="px-3 py-2 text-left">Sıra</th>
                      <th className="px-3 py-2 text-left">Adım</th>
                      <th className="px-3 py-2 text-right">Tamamlanan</th>
                      <th className="px-3 py-2 text-right">Fire</th>
                      <th className="px-3 py-2 text-right">Rework</th>
                      <th className="px-3 py-2 text-right">WIP</th>
                      <th className="px-3 py-2 text-right">Kalan</th>
                      <th className="px-3 py-2 text-right">Durum</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y">
                    {sortedOps.map(op => (
                      <tr
                        key={op.id}
                        className={op.id === selectedOp?.id ? 'bg-blue-50/50' : undefined}
                      >
                        <td className="px-3 py-2">{op.sequence}</td>
                        <td className="px-3 py-2 font-medium">
                          {op.operationName}
                          <span className="block text-xs text-slate-400">
                            {op.durationMinutes} dk
                            {op.workCenterName ? ` · ${op.workCenterName}` : ''}
                          </span>
                        </td>
                        <td className="px-3 py-2 text-right font-medium">
                          {op.completedQuantity}/{order.quantity}
                        </td>
                        <td className="px-3 py-2 text-right">{op.scrappedQuantity}</td>
                        <td className="px-3 py-2 text-right">{op.reworkedQuantity ?? 0}</td>
                        <td className="px-3 py-2 text-right">{op.inWipQuantity}</td>
                        <td className="px-3 py-2 text-right">{op.maxCompletableQuantity}</td>
                        <td className="px-3 py-2 text-right">{opStatusLabel(op)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              {canProgress && selectedOp && (
                <div className="mt-3 space-y-3">
                  <div className="flex flex-wrap items-end gap-3">
                  <div>
                    <label className="field-label">Operasyon</label>
                    <select
                      className="field-input min-w-[10rem]"
                      value={selectedOp.id}
                      onChange={e => {
                        setReportOpId(e.target.value);
                        const op = reportableOps.find(o => o.id === e.target.value);
                        if (op) {
                          setReportQty(Math.min(reportQty, op.maxCompletableQuantity) || 0);
                          setScrapQty(Math.min(scrapQty, op.maxScrapableQuantity) || 0);
                          setReworkQty(Math.min(reworkQty, op.maxReworkableQuantity ?? 0) || 0);
                        }
                      }}
                    >
                      {reportableOps.map(o => (
                        <option key={o.id} value={o.id}>
                          {o.sequence}. {o.operationName} (iyi {o.maxCompletableQuantity}, fire{' '}
                          {o.maxScrapableQuantity}
                          {(o.maxReworkableQuantity ?? 0) > 0
                            ? `, rework ${o.maxReworkableQuantity}`
                            : ''}
                          )
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label className="field-label">
                      İyi ürün (max {selectedOp.maxCompletableQuantity})
                    </label>
                    <input
                      type="number"
                      min={0}
                      max={selectedOp.maxCompletableQuantity}
                      className="field-input w-28"
                      value={reportQty}
                      onChange={e => setReportQty(Number(e.target.value))}
                    />
                  </div>
                  <div>
                    <label className="field-label">
                      Fire (max {selectedOp.maxScrapableQuantity})
                    </label>
                    <input
                      type="number"
                      min={0}
                      max={selectedOp.maxScrapableQuantity}
                      className="field-input w-28"
                      value={scrapQty}
                      onChange={e => setScrapQty(Number(e.target.value))}
                    />
                  </div>
                  <div>
                    <label className="field-label">
                      Yeniden iş (max {selectedOp.maxReworkableQuantity ?? 0})
                    </label>
                    <input
                      type="number"
                      min={0}
                      max={selectedOp.maxReworkableQuantity ?? 0}
                      className="field-input w-28"
                      value={reworkQty}
                      onChange={e => setReworkQty(Number(e.target.value))}
                      disabled={(selectedOp.maxReworkableQuantity ?? 0) <= 0}
                    />
                  </div>
                  <div className="min-w-[12rem] flex-1">
                    <label className="field-label">Fire nedeni</label>
                    <input
                      className="field-input"
                      value={scrapReason}
                      onChange={e => setScrapReason(e.target.value)}
                      placeholder={scrapQty > 0 ? 'Zorunlu' : 'Opsiyonel'}
                    />
                  </div>
                  <div className="min-w-[12rem] flex-1">
                    <label className="field-label">Yeniden iş nedeni</label>
                    <input
                      className="field-input"
                      value={reworkReason}
                      onChange={e => setReworkReason(e.target.value)}
                      placeholder={reworkQty > 0 ? 'Zorunlu' : 'Opsiyonel'}
                      disabled={(selectedOp.maxReworkableQuantity ?? 0) <= 0}
                    />
                  </div>
                  {isLastOp && order.productTrackLots && (
                    <>
                      <div>
                        <label className="field-label">Mamül SKT *</label>
                        <input
                          type="date"
                          className="field-input"
                          value={finishedLotExpiry}
                          onChange={e => setFinishedLotExpiry(e.target.value)}
                        />
                      </div>
                      <div>
                        <label className="field-label">Lot no (opsiyonel)</label>
                        <input
                          className="field-input w-40"
                          value={finishedLotNumber}
                          onChange={e => setFinishedLotNumber(e.target.value)}
                          placeholder="Boşsa otomatik"
                        />
                      </div>
                    </>
                  )}
                  <button
                    type="button"
                    onClick={handleCompleteNext}
                    disabled={completeOpMutation.isPending}
                    className="btn-primary"
                  >
                    <CheckCircle2 size={16} />
                    Miktar bildir
                  </button>
                  </div>
                  {(selectedOp.maxReworkableQuantity ?? 0) > 0 && (
                    <p className="text-xs text-slate-500">
                      Yeniden iş stok hareketi oluşturmaz; miktar bir önceki operasyona döner.
                    </p>
                  )}
                </div>
              )}
            </div>

            <div>
              <h3 className="text-sm font-semibold text-slate-700 mb-2">Bildirim geçmişi</h3>
              {confirmations.length === 0 ? (
                <p className="text-xs text-slate-500">Henüz bildirim yok.</p>
              ) : (
                <div className="card overflow-x-auto">
                  <table className="w-full">
                    <thead className="bg-slate-50 border-b">
                      <tr>
                        <th className="px-3 py-2 text-left">Tarih</th>
                        <th className="px-3 py-2 text-left">Operasyon</th>
                        <th className="px-3 py-2 text-right">İyi</th>
                        <th className="px-3 py-2 text-right">Fire</th>
                        <th className="px-3 py-2 text-right">Rework</th>
                        <th className="px-3 py-2 text-left">Neden</th>
                        <th className="px-3 py-2 text-right">Durum</th>
                        <th className="px-3 py-2 text-right">İşlem</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y">
                      {[...confirmations]
                        .sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
                        .map(c => {
                          const canReverse =
                            !c.isReversed && latestActiveConfirmation?.id === c.id && canMesActions;
                          const reasonParts = [
                            c.scrapReason ? `Fire: ${c.scrapReason}` : null,
                            c.reworkReason ? `Rework: ${c.reworkReason}` : null,
                          ].filter(Boolean);
                          return (
                            <tr key={c.id} className={c.isReversed ? 'opacity-50' : undefined}>
                              <td className="px-3 py-2 text-xs">{formatDateTime(c.createdAt)}</td>
                              <td className="px-3 py-2">
                                {c.sequence}. {c.operationName}
                              </td>
                              <td className="px-3 py-2 text-right">{c.quantity}</td>
                              <td className="px-3 py-2 text-right">{c.scrapQuantity}</td>
                              <td className="px-3 py-2 text-right">{c.reworkQuantity ?? 0}</td>
                              <td className="px-3 py-2 text-xs text-slate-500">
                                {reasonParts.length > 0 ? reasonParts.join(' · ') : '—'}
                              </td>
                              <td className="px-3 py-2 text-right">
                                {c.isReversed ? (
                                  <StatusBadge tone="slate">Geri alındı</StatusBadge>
                                ) : (
                                  <StatusBadge tone="emerald">Aktif</StatusBadge>
                                )}
                              </td>
                              <td className="px-3 py-2 text-right">
                                {canReverse && (
                                  <button
                                    type="button"
                                    title="Geri al"
                                    aria-label="Geri al"
                                    onClick={() => handleReverse(c)}
                                    disabled={reverseMutation.isPending}
                                    className="rounded-lg p-1.5 text-amber-600 hover:bg-amber-50"
                                  >
                                    <Undo2 size={16} />
                                  </button>
                                )}
                              </td>
                            </tr>
                          );
                        })}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            <div>
              <h3 className="text-sm font-semibold text-slate-700 mb-2">Bileşenler (tam emir)</h3>
              <div className="card overflow-x-auto">
                <table className="w-full">
                  <thead className="bg-slate-50 border-b">
                    <tr>
                      <th className="px-3 py-2 text-left">Bileşen</th>
                      <th className="px-3 py-2 text-right">Birim</th>
                      <th className="px-3 py-2 text-right">Gerekli</th>
                      <th className="px-3 py-2 text-right">Stok</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y">
                    {order.lines.map(l => (
                      <tr key={l.id}>
                        <td className="px-3 py-2">{l.componentProductName}</td>
                        <td className="px-3 py-2 text-right">{l.quantityPerUnit}</td>
                        <td className="px-3 py-2 text-right font-medium">{l.requiredQuantity}</td>
                        <td className="px-3 py-2 text-right">{l.currentStock ?? '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="flex justify-end">
              <button type="button" onClick={onClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
                Kapat
              </button>
            </div>
          </div>
        )}
      </Modal>

      <Modal isOpen={splitOpen} onClose={() => setSplitOpen(false)} title="Emri böl">
        <form onSubmit={handleSplit} className="space-y-4">
          <p className="text-sm text-slate-600">
            Belirtilen miktar yeni bir emre ayrılır; kalan mevcut emirde kalır.
          </p>
          <div>
            <label className="field-label">
              Yeni emir miktarı{order ? ` (max ${Math.max(1, order.quantity - 1)})` : ''}
            </label>
            <input
              type="number"
              min={1}
              max={order ? Math.max(1, order.quantity - 1) : undefined}
              className="field-input"
              value={splitQty}
              onChange={e => setSplitQty(Number(e.target.value))}
              required
            />
          </div>
          <ModalFormFooter
            onCancel={() => setSplitOpen(false)}
            submitLabel="Böl"
            isSubmitting={splitMutation.isPending}
          />
        </form>
      </Modal>
    </>
  );
}
