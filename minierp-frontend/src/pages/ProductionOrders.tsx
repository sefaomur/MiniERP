import { useMemo, useState, useEffect } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Factory, Plus, Trash2, Eye, Play, CheckCircle2, XCircle } from 'lucide-react';
import { Modal } from '../components/Modal';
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
import { getErrorMessage } from '../services/api';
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

const statusBadge = (s: ProductionOrderStatus) => {
  switch (s) {
    case ProductionOrderStatus.Draft: return 'bg-slate-100 text-slate-700';
    case ProductionOrderStatus.Released: return 'bg-amber-50 text-amber-700';
    case ProductionOrderStatus.InProgress: return 'bg-blue-50 text-blue-700';
    case ProductionOrderStatus.Completed: return 'bg-emerald-50 text-emerald-700';
    case ProductionOrderStatus.Cancelled: return 'bg-red-50 text-red-700';
    default: return 'bg-slate-100 text-slate-600';
  }
};

export const ProductionOrders = () => {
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
    if (!productId) return alert('Ürün seçiniz.');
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
        onError: err => alert(getErrorMessage(err, 'Üretim emri oluşturulamadı.')),
      }
    );
  };

  const onError = (err: unknown) => alert(getErrorMessage(err));

  if (isLoading) return <div className="text-xl text-slate-600">Üretim emirleri yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
            <Factory size={28} /> Üretim Emirleri
          </h1>
          <p className="text-sm text-slate-500 mt-1">
            Taslak → Serbest bırak → adım adım miktar bildir. Son adımda bildirilen kadar stok uygulanır.
          </p>
        </div>
        <button
          onClick={() => {
            resetForm();
            setIsFormOpen(true);
          }}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"
        >
          <Plus size={20} /> Yeni Emir
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Emir No</th>
              <th className="p-4 font-semibold">Ürün</th>
              <th className="p-4 font-semibold">Miktar</th>
              <th className="p-4 font-semibold">Operasyon</th>
              <th className="p-4 font-semibold">Süre (dk)</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {orders?.length === 0 ? (
              <tr>
                <td colSpan={7} className="p-8 text-center text-slate-500">
                  Henüz üretim emri yok. Reçetede en az bir operasyon tanımlı olmalıdır.
                </td>
              </tr>
            ) : (
              orders?.map(o => (
                <tr key={o.id} className="hover:bg-slate-50">
                  <td className="p-4 font-mono font-medium text-slate-800">{o.orderNumber}</td>
                  <td className="p-4">
                    <div className="font-medium text-slate-900">{o.productName}</div>
                    <div className="text-xs text-slate-400">{o.productSku}</div>
                    {o.salesOrderNumber && (
                      <div className="text-xs text-slate-500 mt-0.5">Sipariş: {o.salesOrderNumber}</div>
                    )}
                  </td>
                  <td className="p-4">{o.quantity}</td>
                  <td className="p-4 text-xs text-slate-600">
                    {o.completedOperationCount}/{o.operations?.length ?? 0}
                  </td>
                  <td className="p-4">{o.estimatedDurationMinutes || '—'}</td>
                  <td className="p-4">
                    <span className={`px-2 py-1 rounded-md text-xs font-semibold ${statusBadge(o.status)}`}>
                      {statusLabel(o.status)}
                    </span>
                  </td>
                  <td className="p-4">
                    <div className="flex justify-end gap-1">
                      <button
                        type="button"
                        title="Detay"
                        onClick={() => setDetailId(o.id)}
                        className="p-2 text-slate-600 hover:bg-slate-100 rounded-lg"
                      >
                        <Eye size={18} />
                      </button>
                      {o.status === ProductionOrderStatus.Draft && (
                        <>
                          <button
                            type="button"
                            title="Serbest bırak"
                            onClick={() => releaseMutation.mutate(o.id, { onError })}
                            className="p-2 text-amber-600 hover:bg-amber-50 rounded-lg"
                          >
                            <Play size={18} />
                          </button>
                          <button
                            type="button"
                            title="Sil"
                            onClick={() => {
                              if (window.confirm(`${o.orderNumber} silinsin mi?`)) {
                                deleteMutation.mutate(o.id, { onError });
                              }
                            }}
                            className="p-2 text-red-600 hover:bg-red-50 rounded-lg"
                          >
                            <Trash2 size={18} />
                          </button>
                          <button
                            type="button"
                            title="İptal"
                            onClick={() => cancelMutation.mutate(o.id, { onError })}
                            className="p-2 text-red-600 hover:bg-red-50 rounded-lg"
                          >
                            <XCircle size={18} />
                          </button>
                        </>
                      )}
                      {(o.status === ProductionOrderStatus.Released ||
                        o.status === ProductionOrderStatus.InProgress) && (
                        <button
                          type="button"
                          title="İptal"
                          onClick={() => cancelMutation.mutate(o.id, { onError })}
                          className="p-2 text-red-600 hover:bg-red-50 rounded-lg"
                        >
                          <XCircle size={18} />
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <Modal isOpen={isFormOpen} onClose={() => setIsFormOpen(false)} title="Yeni üretim emri">
        <form onSubmit={handleCreate} className="space-y-4">
          <div>
            <label className="block text-sm mb-1">Ürün (yarı mamül / mamül)</label>
            <select
              className="w-full border rounded-lg px-3 py-2 bg-white"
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
            <label className="block text-sm mb-1">Miktar</label>
            <input
              type="number"
              min={1}
              className="w-full border rounded-lg px-3 py-2"
              value={quantity}
              onChange={e => setQuantity(Number(e.target.value))}
              required
            />
          </div>
          <div>
            <label className="block text-sm mb-1">Açıklama</label>
            <input
              className="w-full border rounded-lg px-3 py-2"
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
          <div className="flex justify-end gap-2 pt-2">
            <button type="button" onClick={() => setIsFormOpen(false)} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
              Vazgeç
            </button>
            <button
              type="submit"
              disabled={createMutation.isPending}
              className="px-4 py-2 bg-blue-600 text-white rounded-lg hover:bg-blue-700 disabled:opacity-50"
            >
              Oluştur
            </button>
          </div>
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

  const handleCompleteNext = () => {
    if (!order || !selectedOp) return;
    const qty = reportQty;
    if (qty < 1 || qty > selectedOp.maxCompletableQuantity) {
      alert(`Miktar 1–${selectedOp.maxCompletableQuantity} arasında olmalı.`);
      return;
    }
    const msg = isLastOp
      ? `"${selectedOp.operationName}" için ${qty} adet bildirilecek; bileşen düşer, mamül artar.`
      : `"${selectedOp.operationName}" için ${qty} adet bildirilecek.`;
    if (!window.confirm(msg)) return;
    completeOpMutation.mutate(
      { orderId: order.id, operationId: selectedOp.id, quantity: qty },
      { onError: err => alert(getErrorMessage(err)) }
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
      {isLoading && <div className="text-slate-500 py-4">Yükleniyor...</div>}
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
              <span className={`px-2 py-0.5 rounded text-xs font-semibold ${statusBadge(order.status)}`}>
                {statusLabel(order.status)}
              </span>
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
            <div className="border rounded-lg overflow-hidden">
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
                  <label className="block text-xs text-slate-500 mb-1">Operasyon</label>
                  <select
                    className="border rounded-lg px-3 py-2 bg-white min-w-[10rem]"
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
                  <label className="block text-xs text-slate-500 mb-1">
                    Miktar (max {selectedOp.maxCompletableQuantity})
                  </label>
                  <input
                    type="number"
                    min={1}
                    max={selectedOp.maxCompletableQuantity}
                    className="w-28 border rounded-lg px-3 py-2"
                    value={reportQty}
                    onChange={e => setReportQty(Number(e.target.value))}
                  />
                </div>
                <button
                  type="button"
                  onClick={handleCompleteNext}
                  disabled={completeOpMutation.isPending}
                  className="inline-flex items-center gap-2 px-3 py-2 rounded-lg bg-emerald-600 text-white text-sm hover:bg-emerald-700 disabled:opacity-50"
                >
                  <CheckCircle2 size={16} />
                  Miktar bildir
                </button>
              </div>
            )}
          </div>

          <div>
            <h3 className="text-sm font-semibold text-slate-700 mb-2">Bileşenler (tam emir)</h3>
            <div className="border rounded-lg overflow-hidden">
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
