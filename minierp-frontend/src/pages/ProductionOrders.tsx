import { useMemo, useState, useEffect } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Plus, Trash2, Eye, Play, CheckCircle2, XCircle } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { LoadingBlock } from '../components/LoadingBlock';
import { useToast, useConfirm } from '../components/feedback';
import { useProducts } from '../hooks/useProducts';
import {
  useProductionOrders,
  useCreateProductionOrder,
  useReleaseProductionOrder,
  useCompleteProductionOperation,
  useCancelProductionOrder,
  useDeleteProductionOrder,
  useProductionOrder,
} from '../hooks/useProductionOrders';
import {
  ProductType,
  ProductionOrderStatus,
  ProductionOrderOperationStatus,
  type Product,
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

export const ProductionOrders = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const [searchParams] = useSearchParams();
  const { data: orders, isLoading, isError } = useProductionOrders();
  const { data: products } = useProducts();
  const createMutation = useCreateProductionOrder();
  const releaseMutation = useReleaseProductionOrder();
  const cancelMutation = useCancelProductionOrder();
  const deleteMutation = useDeleteProductionOrder();

  const [isFormOpen, setIsFormOpen] = useState(() => {
    return !!(searchParams.get('productId') && searchParams.get('quantity'));
  });
  const [detailId, setDetailId] = useState<string | null>(null);
  const [productId, setProductId] = useState(searchParams.get('productId') ?? '');
  const [quantity, setQuantity] = useState(Number(searchParams.get('quantity') ?? 1) || 1);
  const [description, setDescription] = useState('');
  const salesOrderId = searchParams.get('salesOrderId');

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

  const resetForm = () => {
    setProductId('');
    setQuantity(1);
    setDescription('');
  };

  const handleCreate = (e: React.FormEvent) => {
    e.preventDefault();
    if (!productId) return toast.error('Ürün seçiniz.');
    createMutation.mutate(
      {
        productId,
        quantity,
        salesOrderId: salesOrderId || null,
        description: description || null,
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
            cell: o => o.quantity,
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
  const [reportOpId, setReportOpId] = useState<string | null>(null);
  const [reportQty, setReportQty] = useState(1);

  const reportableOps = order
    ? [...order.operations]
        .filter(o => o.maxCompletableQuantity > 0)
        .sort((a, b) => a.sequence - b.sequence)
    : [];

  const selectedOp =
    reportableOps.find(o => o.id === reportOpId) ?? reportableOps[0] ?? null;

  useEffect(() => {
    if (selectedOp) {
      setReportOpId(selectedOp.id);
      setReportQty(q => Math.min(Math.max(1, q), selectedOp.maxCompletableQuantity));
    } else {
      setReportOpId(null);
    }
  }, [selectedOp?.id, selectedOp?.maxCompletableQuantity, order?.id]);

  const canProgress =
    order &&
    (order.status === ProductionOrderStatus.Released ||
      order.status === ProductionOrderStatus.InProgress) &&
    !!selectedOp;

  const sortedOps = order
    ? [...order.operations].sort((a, b) => a.sequence - b.sequence)
    : [];
  const isLastOp =
    !!selectedOp && sortedOps.length > 0 && sortedOps[sortedOps.length - 1].id === selectedOp.id;

  const handleCompleteNext = async () => {
    if (!order || !selectedOp) return;
    const qty = reportQty;
    if (qty < 1 || qty > selectedOp.maxCompletableQuantity) {
      toast.error(`Miktar 1–${selectedOp.maxCompletableQuantity} arasında olmalı.`);
      return;
    }
    const msg = isLastOp
      ? `"${selectedOp.operationName}" için ${qty} adet bildirilecek; bileşen düşer, mamül artar.`
      : `"${selectedOp.operationName}" için ${qty} adet bildirilecek.`;
    const ok = await confirm({
      title: 'Miktar bildir',
      message: msg,
      confirmLabel: 'Bildir',
      tone: 'primary',
    });
    if (!ok) return;
    completeOpMutation.mutate(
      { orderId: order.id, operationId: selectedOp.id, quantity: qty },
      { onError: err => toast.apiError(err) }
    );
  };

  const opStatusLabel = (op: { status: ProductionOrderOperationStatus; id: string; completedQuantity: number }) => {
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
    <Modal
      isOpen={!!orderId}
      onClose={onClose}
      title={order ? `Üretim: ${order.orderNumber}` : 'Üretim emri'}
      maxWidthClass="max-w-2xl"
    >
      {isLoading && <LoadingBlock rows={5} />}
      {order && (
        <div className="space-y-4 text-sm">
          <div className="grid grid-cols-2 gap-3">
            <div>
              <div className="text-xs text-slate-500">Ürün</div>
              <div className="font-medium">{order.productName}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Emir miktarı</div>
              <div className="font-medium">{order.quantity}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Durum</div>
              <StatusBadge tone={statusTone(order.status)}>{statusLabel(order.status)}</StatusBadge>
            </div>
            <div>
              <div className="text-xs text-slate-500">Tahmini süre</div>
              <div>{order.estimatedDurationMinutes} dk</div>
            </div>
            {order.salesOrderNumber && (
              <div className="col-span-2">
                <div className="text-xs text-slate-500">Satış siparişi</div>
                <Link to="/orders" className="text-blue-600 hover:underline">{order.salesOrderNumber}</Link>
              </div>
            )}
          </div>

          <div>
            <h3 className="text-sm font-semibold text-slate-700 mb-2">Operasyonlar</h3>
            <div className="card overflow-x-auto">
              <table className="w-full">
                <thead className="bg-slate-50 border-b">
                  <tr>
                    <th className="px-3 py-2 text-left">Sıra</th>
                    <th className="px-3 py-2 text-left">Adım</th>
                    <th className="px-3 py-2 text-right">Tamamlanan</th>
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
                        <span className="block text-xs text-slate-400">{op.durationMinutes} dk</span>
                      </td>
                      <td className="px-3 py-2 text-right font-medium">
                        {op.completedQuantity}/{order.quantity}
                      </td>
                      <td className="px-3 py-2 text-right">{op.maxCompletableQuantity}</td>
                      <td className="px-3 py-2 text-right">{opStatusLabel(op)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {canProgress && selectedOp && (
              <div className="mt-3 flex flex-wrap items-end gap-3">
                <div>
                  <label className="field-label">Operasyon</label>
                  <select
                    className="field-input min-w-[10rem]"
                    value={selectedOp.id}
                    onChange={e => {
                      setReportOpId(e.target.value);
                      const op = reportableOps.find(o => o.id === e.target.value);
                      if (op) setReportQty(Math.min(reportQty, op.maxCompletableQuantity) || 1);
                    }}
                  >
                    {reportableOps.map(o => (
                      <option key={o.id} value={o.id}>
                        {o.sequence}. {o.operationName} (kalan {o.maxCompletableQuantity})
                      </option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="field-label">
                    Miktar (max {selectedOp.maxCompletableQuantity})
                  </label>
                  <input
                    type="number"
                    min={1}
                    max={selectedOp.maxCompletableQuantity}
                    className="field-input w-28"
                    value={reportQty}
                    onChange={e => setReportQty(Number(e.target.value))}
                  />
                </div>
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
  );
}
