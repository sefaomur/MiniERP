import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { ClipboardList, Eye, Plus } from 'lucide-react';
import { Modal } from '../components/Modal';
import { useCustomers } from '../hooks/useCustomers';
import { useProducts } from '../hooks/useProducts';
import { useWarehouses } from '../hooks/useWarehouses';
import {
  usePurchaseOrders,
  useCreatePurchaseOrder,
  useUpdatePurchaseOrder,
  useDeletePurchaseOrder,
  useConfirmPurchaseOrder,
  useCancelPurchaseOrder,
  useReceivePurchaseOrder,
  usePurchaseOrder,
} from '../hooks/usePurchaseOrders';
import { getErrorMessage } from '../services/api';
import {
  PurchaseOrderStatus,
  type Product,
  type UpsertPurchaseOrderLineDto,
} from '../types';

const statusLabel = (s: PurchaseOrderStatus) => {
  switch (s) {
    case PurchaseOrderStatus.Draft: return 'Taslak';
    case PurchaseOrderStatus.Confirmed: return 'Onaylı';
    case PurchaseOrderStatus.Cancelled: return 'İptal';
    case PurchaseOrderStatus.PartiallyReceived: return 'Kısmi kabul';
    case PurchaseOrderStatus.Received: return 'Tamamlandı';
    default: return '-';
  }
};

const statusBadge = (s: PurchaseOrderStatus) => {
  switch (s) {
    case PurchaseOrderStatus.Draft: return 'bg-slate-100 text-slate-700';
    case PurchaseOrderStatus.Confirmed: return 'bg-emerald-50 text-emerald-700';
    case PurchaseOrderStatus.Cancelled: return 'bg-red-50 text-red-700';
    case PurchaseOrderStatus.PartiallyReceived: return 'bg-amber-50 text-amber-800';
    case PurchaseOrderStatus.Received: return 'bg-blue-50 text-blue-700';
    default: return 'bg-slate-100 text-slate-600';
  }
};

const money = (n: number) =>
  `₺${n.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`;

type LineForm = UpsertPurchaseOrderLineDto & { key: string };

export const PurchaseOrders = () => {
  const { data: orders, isLoading, isError } = usePurchaseOrders();
  const { data: customers } = useCustomers();
  const { data: products } = useProducts();
  const { data: warehouses } = useWarehouses();

  const createMutation = useCreatePurchaseOrder();
  const updateMutation = useUpdatePurchaseOrder();
  const deleteMutation = useDeletePurchaseOrder();
  const confirmMutation = useConfirmPurchaseOrder();
  const cancelMutation = useCancelPurchaseOrder();
  const receiveMutation = useReceivePurchaseOrder();

  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [receiveId, setReceiveId] = useState<string | null>(null);

  const [supplierId, setSupplierId] = useState('');
  const [warehouseId, setWarehouseId] = useState('');
  const [description, setDescription] = useState('');
  const [lines, setLines] = useState<LineForm[]>([
    { key: crypto.randomUUID(), productId: '', quantity: 1, unitPrice: 0 },
  ]);

  const suppliers = useMemo(
    () => (customers ?? []).filter(c => c.type === 2),
    [customers]
  );

  const stockProducts = useMemo(() => {
    const list: Product[] = [];
    for (const p of products ?? []) {
      if (p.variants?.length) list.push(...p.variants);
      else list.push(p);
    }
    return list;
  }, [products]);

  const activeWarehouses = useMemo(
    () => (warehouses ?? []).filter(w => w.isActive),
    [warehouses]
  );

  const defaultWarehouseId = useMemo(
    () => activeWarehouses.find(w => w.isDefault)?.id ?? activeWarehouses[0]?.id ?? '',
    [activeWarehouses]
  );

  const findProduct = (id: string) => stockProducts.find(p => p.id === id);

  const resetForm = () => {
    setEditingId(null);
    setSupplierId('');
    setWarehouseId(defaultWarehouseId);
    setDescription('');
    setLines([{ key: crypto.randomUUID(), productId: '', quantity: 1, unitPrice: 0 }]);
  };

  const openCreate = () => {
    resetForm();
    setWarehouseId(defaultWarehouseId);
    setIsFormOpen(true);
  };

  const openEdit = (
    id: string,
    orderSupplierId: string,
    orderWarehouseId: string | null | undefined,
    orderDescription: string | null | undefined,
    orderLines: UpsertPurchaseOrderLineDto[]
  ) => {
    setEditingId(id);
    setSupplierId(orderSupplierId);
    setWarehouseId(orderWarehouseId ?? defaultWarehouseId);
    setDescription(orderDescription ?? '');
    setLines(orderLines.map(l => ({ ...l, key: crypto.randomUUID() })));
    setIsFormOpen(true);
  };

  const handleProductChange = (index: number, productId: string) => {
    const next = [...lines];
    next[index] = {
      ...next[index],
      productId,
      unitPrice: findProduct(productId)?.price ?? 0,
    };
    setLines(next);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const validLines = lines.filter(l => l.productId && l.quantity > 0);
    if (!supplierId || validLines.length === 0) {
      alert('Tedarikçi ve en az bir satır gerekli.');
      return;
    }
    const payload = {
      supplierId,
      warehouseId: warehouseId || null,
      description: description || null,
      lines: validLines.map(({ productId, quantity, unitPrice }) => ({ productId, quantity, unitPrice })),
    };
    const onError = (err: unknown) => alert(getErrorMessage(err));

    if (editingId) {
      updateMutation.mutate(
        { id: editingId, data: { ...payload, orderDate: new Date().toISOString() } },
        {
          onSuccess: () => { setIsFormOpen(false); resetForm(); },
          onError,
        }
      );
    } else {
      createMutation.mutate(payload, {
        onSuccess: () => { setIsFormOpen(false); resetForm(); },
        onError,
      });
    }
  };

  if (isLoading) return <div className="text-xl text-slate-600">Siparişler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Siparişler yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
            <ClipboardList size={28} /> Satın Alma Siparişleri
          </h1>
          <p className="text-sm text-slate-500 mt-1">
            Onay → Mal kabul (AIR irsaliye) → Depo Onayı’nda stok girişi. Kısmi kabul desteklenir.
          </p>
        </div>
        <button
          type="button"
          onClick={openCreate}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"
        >
          <Plus size={20} /> Yeni Sipariş
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Sipariş No</th>
              <th className="p-4 font-semibold">Tarih</th>
              <th className="p-4 font-semibold">Tedarikçi</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold">Kalem</th>
              <th className="p-4 font-semibold text-right">İşlem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {(orders ?? []).length === 0 ? (
              <tr>
                <td colSpan={6} className="p-8 text-center text-slate-500">Henüz sipariş yok.</td>
              </tr>
            ) : (
              (orders ?? []).map(o => (
                <tr key={o.id} className="hover:bg-slate-50">
                  <td className="p-4 font-mono font-medium text-slate-900">{o.orderNumber}</td>
                  <td className="p-4">{new Date(o.orderDate).toLocaleDateString('tr-TR')}</td>
                  <td className="p-4 font-medium text-slate-900">{o.supplierName}</td>
                  <td className="p-4">
                    <span className={`px-2 py-1 rounded text-xs font-semibold ${statusBadge(o.status)}`}>
                      {statusLabel(o.status)}
                    </span>
                  </td>
                  <td className="p-4">{o.lines.length} kalem</td>
                  <td className="p-4 text-right space-x-2">
                    <button
                      type="button"
                      onClick={() => setDetailId(o.id)}
                      className="inline-flex items-center gap-1 text-blue-600 hover:bg-blue-50 px-2 py-1 rounded"
                    >
                      <Eye size={16} /> Detay
                    </button>
                    {o.status === PurchaseOrderStatus.Draft && (
                      <>
                        <button
                          type="button"
                          className="text-slate-600 hover:underline text-sm"
                          onClick={() => openEdit(o.id, o.supplierId, o.warehouseId, o.description, o.lines)}
                        >
                          Düzenle
                        </button>
                        <button
                          type="button"
                          className="text-emerald-600 hover:underline text-sm"
                          onClick={() => {
                            if (!window.confirm('Siparişi onaylamak istiyor musunuz?')) return;
                            confirmMutation.mutate(o.id, { onError: err => alert(getErrorMessage(err)) });
                          }}
                        >
                          Onayla
                        </button>
                        <button
                          type="button"
                          className="text-red-500 hover:underline text-sm"
                          onClick={() => {
                            if (!window.confirm('Taslak siparişi silmek istiyor musunuz?')) return;
                            deleteMutation.mutate(o.id, { onError: err => alert(getErrorMessage(err)) });
                          }}
                        >
                          Sil
                        </button>
                      </>
                    )}
                    {(o.status === PurchaseOrderStatus.Confirmed || o.status === PurchaseOrderStatus.PartiallyReceived) && (
                      <>
                        <button
                          type="button"
                          className="text-blue-700 hover:underline text-sm font-medium"
                          onClick={() => setReceiveId(o.id)}
                        >
                          Mal kabul
                        </button>
                        {o.status === PurchaseOrderStatus.Confirmed && (
                          <button
                            type="button"
                            className="text-amber-700 hover:underline text-sm"
                            onClick={() => {
                              if (!window.confirm('Siparişi iptal etmek istiyor musunuz?')) return;
                              cancelMutation.mutate(o.id, { onError: err => alert(getErrorMessage(err)) });
                            }}
                          >
                            İptal
                          </button>
                        )}
                      </>
                    )}
                    {o.lastReceivedInvoiceNumber && (
                      <Link to="/warehouse" className="text-blue-600 hover:underline text-sm">
                        {o.lastReceivedInvoiceNumber}
                      </Link>
                    )}
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <Modal
        isOpen={isFormOpen}
        onClose={() => { setIsFormOpen(false); resetForm(); }}
        title={editingId ? 'Sipariş Düzenle' : 'Yeni Satın Alma Siparişi'}
        maxWidthClass="max-w-2xl"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Tedarikçi</label>
            <select
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={supplierId}
              onChange={e => setSupplierId(e.target.value)}
            >
              <option value="">Seçiniz...</option>
              {suppliers.map(c => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Hedef depo</label>
            <select
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={warehouseId}
              onChange={e => setWarehouseId(e.target.value)}
            >
              <option value="">Varsayılan depo</option>
              {activeWarehouses.map(w => (
                <option key={w.id} value={w.id}>{w.name} ({w.code})</option>
              ))}
            </select>
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Açıklama</label>
            <input
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={description}
              onChange={e => setDescription(e.target.value)}
            />
          </div>
          <div className="space-y-2">
            <div className="text-sm font-medium text-slate-700">Satırlar</div>
            {lines.map((line, index) => (
              <div key={line.key} className="grid grid-cols-12 gap-2 items-center">
                <select
                  required
                  className="col-span-6 border border-slate-300 rounded-lg px-2 py-2 text-sm"
                  value={line.productId}
                  onChange={e => handleProductChange(index, e.target.value)}
                >
                  <option value="">Ürün...</option>
                  {stockProducts.map(p => (
                    <option key={p.id} value={p.id}>{p.name} ({p.sku})</option>
                  ))}
                </select>
                <input
                  type="number"
                  min={1}
                  className="col-span-2 border border-slate-300 rounded-lg px-2 py-2 text-sm"
                  value={line.quantity}
                  onChange={e => {
                    const next = [...lines];
                    next[index] = { ...next[index], quantity: Number(e.target.value) };
                    setLines(next);
                  }}
                />
                <input
                  type="number"
                  min={0}
                  step="0.01"
                  className="col-span-3 border border-slate-300 rounded-lg px-2 py-2 text-sm"
                  value={line.unitPrice}
                  onChange={e => {
                    const next = [...lines];
                    next[index] = { ...next[index], unitPrice: Number(e.target.value) };
                    setLines(next);
                  }}
                />
                <button
                  type="button"
                  className="col-span-1 text-red-500 text-sm"
                  onClick={() => setLines(lines.filter((_, i) => i !== index))}
                  disabled={lines.length === 1}
                >
                  ×
                </button>
              </div>
            ))}
            <button
              type="button"
              className="text-sm text-blue-600"
              onClick={() => setLines([...lines, { key: crypto.randomUUID(), productId: '', quantity: 1, unitPrice: 0 }])}
            >
              + Satır ekle
            </button>
          </div>
          <button
            type="submit"
            disabled={createMutation.isPending || updateMutation.isPending}
            className="w-full bg-blue-600 text-white py-2 rounded-lg hover:bg-blue-700 disabled:opacity-50"
          >
            Kaydet
          </button>
        </form>
      </Modal>

      <OrderDetailModal orderId={detailId} onClose={() => setDetailId(null)} />
      <ReceiveModal
        orderId={receiveId}
        onClose={() => setReceiveId(null)}
        onReceive={(id, lines) => {
          receiveMutation.mutate(
            { id, data: lines ? { lines } : {} },
            {
              onSuccess: (data) => {
                setReceiveId(null);
                alert(`Mal kabul irsaliyesi: ${data.lastReceivedInvoiceNumber ?? '—'}. Depo Onayı’ndan stok girişi yapın.`);
              },
              onError: err => alert(getErrorMessage(err)),
            }
          );
        }}
        isPending={receiveMutation.isPending}
      />
    </div>
  );
};

function OrderDetailModal({ orderId, onClose }: { orderId: string | null; onClose: () => void }) {
  const { data: order, isLoading } = usePurchaseOrder(orderId);

  return (
    <Modal
      isOpen={!!orderId}
      onClose={onClose}
      title={order ? `Sipariş: ${order.orderNumber}` : 'Sipariş detayı'}
      maxWidthClass="max-w-3xl"
    >
      {isLoading && <div className="text-slate-500 py-4">Yükleniyor...</div>}
      {order && (
        <div className="space-y-5">
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-sm">
            <div>
              <div className="text-xs text-slate-500">Tedarikçi</div>
              <div className="font-medium">{order.supplierName}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Durum</div>
              <span className={`px-2 py-0.5 rounded text-xs font-semibold ${statusBadge(order.status)}`}>
                {statusLabel(order.status)}
              </span>
            </div>
            {order.warehouseName && (
              <div>
                <div className="text-xs text-slate-500">Depo</div>
                <div className="font-medium">{order.warehouseName}</div>
              </div>
            )}
          </div>
          <div className="border border-slate-200 rounded-lg overflow-hidden">
            <table className="w-full text-sm">
              <thead className="bg-slate-50 border-b">
                <tr>
                  <th className="px-3 py-2 text-left">Ürün</th>
                  <th className="px-3 py-2 text-right">Sipariş</th>
                  <th className="px-3 py-2 text-right">Kabul</th>
                  <th className="px-3 py-2 text-right">Kalan</th>
                  <th className="px-3 py-2 text-right">Birim</th>
                  <th className="px-3 py-2 text-right">Tutar</th>
                </tr>
              </thead>
              <tbody className="divide-y">
                {order.lines.map(l => (
                  <tr key={l.id}>
                    <td className="px-3 py-2">{l.productName} <span className="text-slate-400 text-xs">({l.sku})</span></td>
                    <td className="px-3 py-2 text-right">{l.quantity}</td>
                    <td className="px-3 py-2 text-right">{l.receivedQuantity}</td>
                    <td className="px-3 py-2 text-right">{l.remainingQuantity}</td>
                    <td className="px-3 py-2 text-right">{money(l.unitPrice)}</td>
                    <td className="px-3 py-2 text-right font-medium">{money(l.lineTotal)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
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

function ReceiveModal({
  orderId,
  onClose,
  onReceive,
  isPending,
}: {
  orderId: string | null;
  onClose: () => void;
  onReceive: (id: string, lines?: { productId: string; quantity: number }[]) => void;
  isPending: boolean;
}) {
  const { data: order, isLoading } = usePurchaseOrder(orderId);
  const [qtyByProduct, setQtyByProduct] = useState<Record<string, number>>({});

  const remainingLines = (order?.lines ?? []).filter(l => l.remainingQuantity > 0);

  return (
    <Modal
      isOpen={!!orderId}
      onClose={onClose}
      title={order ? `Mal kabul: ${order.orderNumber}` : 'Mal kabul'}
      maxWidthClass="max-w-xl"
    >
      {isLoading && <div className="text-slate-500 py-4">Yükleniyor...</div>}
      {order && (
        <div className="space-y-4">
          <p className="text-sm text-slate-500">
            Boş bırakırsanız kalan tüm miktarlar kabul edilir. Stok Depo Onayı sonrası girer.
          </p>
          <div className="space-y-2">
            {remainingLines.map(l => (
              <div key={l.id} className="flex items-center gap-3 text-sm">
                <div className="flex-1">
                  <div className="font-medium">{l.productName}</div>
                  <div className="text-xs text-slate-500">Kalan: {l.remainingQuantity}</div>
                </div>
                <input
                  type="number"
                  min={0}
                  max={l.remainingQuantity}
                  placeholder={`${l.remainingQuantity}`}
                  className="w-24 border border-slate-300 rounded-lg px-2 py-1.5"
                  value={qtyByProduct[l.productId] ?? ''}
                  onChange={e =>
                    setQtyByProduct({
                      ...qtyByProduct,
                      [l.productId]: Number(e.target.value),
                    })
                  }
                />
              </div>
            ))}
          </div>
          <div className="flex justify-end gap-2">
            <button type="button" onClick={onClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
              Vazgeç
            </button>
            <button
              type="button"
              disabled={isPending || remainingLines.length === 0}
              className="px-4 py-2 bg-blue-600 text-white rounded-lg hover:bg-blue-700 disabled:opacity-50"
              onClick={() => {
                const partial = remainingLines
                  .map(l => ({
                    productId: l.productId,
                    quantity: qtyByProduct[l.productId],
                  }))
                  .filter(l => l.quantity > 0);
                onReceive(order.id, partial.length > 0 ? partial : undefined);
              }}
            >
              Kabul et
            </button>
          </div>
        </div>
      )}
    </Modal>
  );
}
