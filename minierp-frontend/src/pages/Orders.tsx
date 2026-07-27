import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { ClipboardList, Eye, Plus, Trash2 } from 'lucide-react';
import { Modal } from '../components/Modal';
import { BomModal } from '../components/BomModal';
import { useCustomers } from '../hooks/useCustomers';
import { useProducts } from '../hooks/useProducts';
import { useCustomerPrices } from '../hooks/useCustomerPrices';
import { useWarehouses } from '../hooks/useWarehouses';
import {
  useSalesOrders,
  useCreateSalesOrder,
  useUpdateSalesOrder,
  useDeleteSalesOrder,
  useConfirmSalesOrder,
  useCancelSalesOrder,
  useFulfillSalesOrder,
  useSalesOrder,
  useSalesOrderAvailability,
} from '../hooks/useSalesOrders';
import { getErrorMessage } from '../services/api';
import {
  SalesOrderStatus,
  SuggestedStockAction,
  type Product,
  type UpsertSalesOrderLineDto,
} from '../types';

const statusLabel = (s: SalesOrderStatus) => {
  switch (s) {
    case SalesOrderStatus.Draft: return 'Taslak';
    case SalesOrderStatus.Confirmed: return 'Onaylı';
    case SalesOrderStatus.Cancelled: return 'İptal';
    case SalesOrderStatus.Fulfilled: return 'Sevk edildi';
    default: return '-';
  }
};

const statusBadge = (s: SalesOrderStatus) => {
  switch (s) {
    case SalesOrderStatus.Draft: return 'bg-slate-100 text-slate-700';
    case SalesOrderStatus.Confirmed: return 'bg-emerald-50 text-emerald-700';
    case SalesOrderStatus.Cancelled: return 'bg-red-50 text-red-700';
    case SalesOrderStatus.Fulfilled: return 'bg-blue-50 text-blue-700';
    default: return 'bg-slate-100 text-slate-600';
  }
};

const money = (n: number) =>
  `₺${n.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`;

type LineForm = UpsertSalesOrderLineDto & { key: string };

export const Orders = () => {
  const { data: orders, isLoading, isError } = useSalesOrders();
  const { data: customers } = useCustomers();
  const { data: products } = useProducts();
  const { data: customerPrices } = useCustomerPrices();
  const { data: warehouses } = useWarehouses();

  const createMutation = useCreateSalesOrder();
  const updateMutation = useUpdateSalesOrder();
  const deleteMutation = useDeleteSalesOrder();
  const confirmMutation = useConfirmSalesOrder();
  const cancelMutation = useCancelSalesOrder();
  const fulfillMutation = useFulfillSalesOrder();

  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [bomProduct, setBomProduct] = useState<Product | null>(null);

  const [customerId, setCustomerId] = useState('');
  const [warehouseId, setWarehouseId] = useState('');
  const [description, setDescription] = useState('');
  const [lines, setLines] = useState<LineForm[]>([
    { key: crypto.randomUUID(), productId: '', quantity: 1, unitPrice: 0 },
  ]);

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
    setCustomerId('');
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
    orderCustomerId: string,
    orderWarehouseId: string | null | undefined,
    orderDescription: string | null | undefined,
    orderLines: UpsertSalesOrderLineDto[]
  ) => {
    setEditingId(id);
    setCustomerId(orderCustomerId);
    setWarehouseId(orderWarehouseId ?? defaultWarehouseId);
    setDescription(orderDescription ?? '');
    setLines(orderLines.map(l => ({ ...l, key: crypto.randomUUID() })));
    setIsFormOpen(true);
  };

  const resolvePrice = (productId: string) => {
    const special = customerPrices?.find(p => p.customerId === customerId && p.productId === productId);
    if (special) return special.specialPrice;
    return findProduct(productId)?.price ?? 0;
  };

  const handleProductChange = (index: number, productId: string) => {
    const next = [...lines];
    next[index] = {
      ...next[index],
      productId,
      unitPrice: resolvePrice(productId),
    };
    setLines(next);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const validLines = lines.filter(l => l.productId && l.quantity > 0);
    if (!customerId || validLines.length === 0) {
      alert('Cari ve en az bir satır gerekli.');
      return;
    }
    const payload = {
      customerId,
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
            <ClipboardList size={28} /> Satış Siparişleri
          </h1>
          <p className="text-sm text-slate-500 mt-1">
            Onayda stok rezerve edilir (ATP). Fiziksel stok Depo Onayı’nda düşer.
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
              <th className="p-4 font-semibold">Cari</th>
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
                  <td className="p-4 font-medium text-slate-900">{o.customerName}</td>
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
                    {o.status === SalesOrderStatus.Draft && (
                      <>
                        <button
                          type="button"
                          className="text-slate-600 hover:underline text-sm"
                          onClick={() => openEdit(o.id, o.customerId, o.warehouseId, o.description, o.lines)}
                        >
                          Düzenle
                        </button>
                        <button
                          type="button"
                          className="text-emerald-600 hover:underline text-sm"
                          onClick={() => {
                            if (!window.confirm('Siparişi onaylamak istiyor musunuz? Yeterli ATP yoksa onay reddedilir ve stok rezerve edilir.')) return;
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
                    {o.status === SalesOrderStatus.Confirmed && (
                      <>
                        <button
                          type="button"
                          className="text-blue-700 hover:underline text-sm font-medium"
                          disabled={fulfillMutation.isPending}
                          onClick={() => {
                            if (!window.confirm('Onaylı siparişten irsaliye oluşturulsun mu? Belge depo onayına düşer.')) return;
                            fulfillMutation.mutate(o.id, {
                              onSuccess: (data) => {
                                alert(`Sevk belgesi oluşturuldu: ${data.fulfilledInvoiceNumber ?? '—'}. Depo Onayı’ndan stok uygulayın.`);
                              },
                              onError: err => alert(getErrorMessage(err)),
                            });
                          }}
                        >
                          Sevk oluştur
                        </button>
                        <button
                          type="button"
                          className="text-amber-700 hover:underline text-sm"
                          onClick={() => {
                            if (!window.confirm('Siparişi iptal etmek istiyor musunuz? Rezervasyon serbest kalır.')) return;
                            cancelMutation.mutate(o.id, { onError: err => alert(getErrorMessage(err)) });
                          }}
                        >
                          İptal
                        </button>
                      </>
                    )}
                    {o.status === SalesOrderStatus.Fulfilled && o.fulfilledInvoiceNumber && (
                      <Link to="/warehouse" className="text-blue-600 hover:underline text-sm">
                        Belge: {o.fulfilledInvoiceNumber}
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
        title={editingId ? 'Sipariş Düzenle' : 'Yeni Satış Siparişi'}
        maxWidthClass="max-w-2xl"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Cari</label>
            <select
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={customerId}
              onChange={e => setCustomerId(e.target.value)}
            >
              <option value="">Seçiniz...</option>
              {(customers ?? []).map(c => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Depo (rezervasyon)</label>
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
                  className="col-span-6 border border-slate-300 rounded-lg px-2 py-1.5 text-sm"
                  value={line.productId}
                  onChange={e => handleProductChange(index, e.target.value)}
                >
                  <option value="">Ürün...</option>
                  {stockProducts.map(p => (
                    <option key={p.id} value={p.id}>{p.name} ({p.sku}) — stok {p.currentStock}</option>
                  ))}
                </select>
                <input
                  type="number"
                  min={1}
                  className="col-span-2 border border-slate-300 rounded-lg px-2 py-1.5 text-sm"
                  value={line.quantity}
                  onChange={e => {
                    const next = [...lines];
                    next[index] = { ...next[index], quantity: parseInt(e.target.value, 10) || 0 };
                    setLines(next);
                  }}
                />
                <input
                  type="number"
                  min={0}
                  step="0.01"
                  className="col-span-3 border border-slate-300 rounded-lg px-2 py-1.5 text-sm"
                  value={line.unitPrice}
                  onChange={e => {
                    const next = [...lines];
                    next[index] = { ...next[index], unitPrice: parseFloat(e.target.value) || 0 };
                    setLines(next);
                  }}
                />
                <button
                  type="button"
                  className="col-span-1 text-red-500 flex justify-center"
                  onClick={() => setLines(lines.filter((_, i) => i !== index))}
                >
                  <Trash2 size={16} />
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

      <OrderDetailModal
        orderId={detailId}
        onClose={() => setDetailId(null)}
        onOpenBom={(productId) => {
          const p = findProduct(productId);
          if (p) setBomProduct(p);
        }}
      />

      <BomModal product={bomProduct} onClose={() => setBomProduct(null)} />
    </div>
  );
};

function OrderDetailModal({
  orderId,
  onClose,
  onOpenBom,
}: {
  orderId: string | null;
  onClose: () => void;
  onOpenBom: (productId: string) => void;
}) {
  const { data: order, isLoading } = useSalesOrder(orderId);
  const { data: availability } = useSalesOrderAvailability(orderId);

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
              <div className="text-xs text-slate-500">Cari</div>
              <div className="font-medium">{order.customerName}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Tarih</div>
              <div>{new Date(order.orderDate).toLocaleDateString('tr-TR')}</div>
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
            {order.description && (
              <div className="col-span-2 sm:col-span-3">
                <div className="text-xs text-slate-500">Açıklama</div>
                <div>{order.description}</div>
              </div>
            )}
          </div>

          <div className="border border-slate-200 rounded-lg overflow-hidden">
            <table className="w-full text-sm">
              <thead className="bg-slate-50 border-b">
                <tr>
                  <th className="px-3 py-2 text-left">Ürün</th>
                  <th className="px-3 py-2 text-right">Miktar</th>
                  <th className="px-3 py-2 text-right">Birim Fiyat</th>
                  <th className="px-3 py-2 text-right">Toplam</th>
                </tr>
              </thead>
              <tbody className="divide-y">
                {order.lines.map(l => (
                  <tr key={l.id}>
                    <td className="px-3 py-2">{l.productName} <span className="text-slate-400 text-xs">({l.sku})</span></td>
                    <td className="px-3 py-2 text-right">{l.quantity}</td>
                    <td className="px-3 py-2 text-right">{money(l.unitPrice)}</td>
                    <td className="px-3 py-2 text-right font-medium">{money(l.lineTotal)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {availability && (
            <div>
              <h3 className="text-sm font-semibold text-slate-700 mb-2">
                Stok / ATP{availability.warehouseName ? ` — ${availability.warehouseName}` : ''}
              </h3>
              <div className="space-y-2">
                {availability.lines.map(line => (
                  <div
                    key={line.productId}
                    className={`rounded-lg border px-3 py-2 text-sm ${
                      line.shortageQty > 0 ? 'border-red-200 bg-red-50' : 'border-emerald-200 bg-emerald-50'
                    }`}
                  >
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <div>
                        <span className="font-medium">{line.productName}</span>
                        <span className="text-slate-500 text-xs ml-2">
                          Sipariş {line.orderedQty} · Fiziksel {line.currentStock} · ATP {line.availableQty}
                          {line.reservedQty > 0 && ` · Rezerve ${line.reservedQty}`}
                          {line.shortageQty > 0 && ` · Eksik ${line.shortageQty}`}
                        </span>
                      </div>
                      <div className="flex gap-2">
                        {line.shortageQty > 0 && (
                          <Link
                            to="/purchases"
                            className="text-xs px-2 py-1 rounded bg-white border border-slate-200 text-blue-700 hover:bg-blue-50"
                            onClick={onClose}
                          >
                            Satın Alma’ya git
                          </Link>
                        )}
                        {line.canProduce && (
                          <>
                            <button
                              type="button"
                              className="text-xs px-2 py-1 rounded bg-white border border-violet-200 text-violet-700 hover:bg-violet-50"
                              onClick={() => onOpenBom(line.productId)}
                            >
                              Reçeteyi aç
                            </button>
                            <Link
                              to={`/production-orders?productId=${line.productId}&quantity=${line.shortageQty}&salesOrderId=${order.id}`}
                              className="text-xs px-2 py-1 rounded bg-violet-600 text-white hover:bg-violet-700"
                              onClick={onClose}
                            >
                              Üretim emri
                            </Link>
                          </>
                        )}
                        {line.suggestedAction === SuggestedStockAction.None && (
                          <span className="text-xs font-semibold text-emerald-700">Yeterli</span>
                        )}
                      </div>
                    </div>
                  </div>
                ))}
              </div>
              <p className="text-xs text-slate-500 mt-2">
                Üretim emri: Taslak → Serbest bırak → operasyonlara miktar bildir (ör. 30 montaj / 10 sevkiyat).
              </p>
            </div>
          )}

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
