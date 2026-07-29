import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { CheckCircle2, Edit, Eye, Plus, Trash2, Truck, XCircle } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { LoadingBlock } from '../components/LoadingBlock';
import { BomModal } from '../components/BomModal';
import { useToast, useConfirm } from '../components/feedback';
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

const statusTone = (s: SalesOrderStatus): 'slate' | 'emerald' | 'rose' | 'blue' => {
  switch (s) {
    case SalesOrderStatus.Draft: return 'slate';
    case SalesOrderStatus.Confirmed: return 'emerald';
    case SalesOrderStatus.Cancelled: return 'rose';
    case SalesOrderStatus.Fulfilled: return 'blue';
    default: return 'slate';
  }
};

const money = (n: number) =>
  `₺${n.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`;

type LineForm = UpsertSalesOrderLineDto & { key: string };

export const Orders = () => {
  const toast = useToast();
  const confirm = useConfirm();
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
  const [orderDate, setOrderDate] = useState<string | null>(null);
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
    setOrderDate(null);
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
    orderLines: UpsertSalesOrderLineDto[],
    existingOrderDate: string
  ) => {
    setEditingId(id);
    setCustomerId(orderCustomerId);
    setWarehouseId(orderWarehouseId ?? defaultWarehouseId);
    setDescription(orderDescription ?? '');
    setOrderDate(existingOrderDate);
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
      toast.error('Cari ve en az bir satır gerekli.');
      return;
    }
    const payload = {
      customerId,
      warehouseId: warehouseId || null,
      description: description || null,
      lines: validLines.map(({ productId, quantity, unitPrice }) => ({ productId, quantity, unitPrice })),
    };
    const onError = (err: unknown) => toast.apiError(err);

    if (editingId) {
      updateMutation.mutate(
        { id: editingId, data: { ...payload, orderDate: orderDate ?? new Date().toISOString() } },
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

  return (
    <div className="space-y-6">
      <PageHeader
        title="Satış Siparişleri"
        description="Onayda stok rezerve edilir (ATP). Fiziksel stok Depo Onayı’nda düşer."
        actions={
          <button type="button" onClick={openCreate} className="btn-primary">
            <Plus size={18} /> Yeni Sipariş
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Siparişler yüklenirken hata oluştu."
        emptyText="Henüz sipariş yok."
        searchPlaceholder="Sipariş no veya cari ara…"
        rows={orders ?? []}
        rowKey={o => o.id}
        columns={[
          {
            id: 'orderNumber',
            header: 'Sipariş No',
            searchValue: o => o.orderNumber,
            cell: o => <span className="font-mono font-medium text-slate-900">{o.orderNumber}</span>,
          },
          {
            id: 'date',
            header: 'Tarih',
            cell: o => new Date(o.orderDate).toLocaleDateString('tr-TR'),
          },
          {
            id: 'customer',
            header: 'Cari',
            searchValue: o => o.customerName,
            cell: o => <span className="font-medium text-slate-900">{o.customerName}</span>,
          },
          {
            id: 'status',
            header: 'Durum',
            cell: o => <StatusBadge tone={statusTone(o.status)}>{statusLabel(o.status)}</StatusBadge>,
          },
          {
            id: 'lines',
            header: 'Kalem',
            cell: o => `${o.lines.length} kalem`,
          },
          {
            id: 'actions',
            header: 'İşlem',
            className: 'text-right',
            cell: o => (
              <div className="flex justify-end gap-1">
                <button
                  type="button"
                  onClick={() => setDetailId(o.id)}
                  className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                  aria-label="Detay"
                  title="Detay"
                >
                  <Eye size={16} />
                </button>
                {o.status === SalesOrderStatus.Draft && (
                  <>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                      onClick={() => openEdit(o.id, o.customerId, o.warehouseId, o.description, o.lines, o.orderDate)}
                      aria-label="Düzenle"
                      title="Düzenle"
                    >
                      <Edit size={16} />
                    </button>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-emerald-600 hover:bg-emerald-50"
                      aria-label="Onayla"
                      title="Onayla"
                      onClick={async () => {
                        const ok = await confirm({
                          title: 'Siparişi onayla',
                          message: 'Siparişi onaylamak istiyor musunuz? Yeterli ATP yoksa onay reddedilir ve stok rezerve edilir.',
                          confirmLabel: 'Onayla',
                          tone: 'primary',
                        });
                        if (!ok) return;
                        confirmMutation.mutate(o.id, { onError: err => toast.apiError(err) });
                      }}
                    >
                      <CheckCircle2 size={16} />
                    </button>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                      aria-label="Sil"
                      title="Sil"
                      onClick={async () => {
                        const ok = await confirm({
                          title: 'Siparişi sil',
                          message: 'Taslak siparişi silmek istiyor musunuz?',
                          confirmLabel: 'Sil',
                          tone: 'danger',
                        });
                        if (!ok) return;
                        deleteMutation.mutate(o.id, { onError: err => toast.apiError(err) });
                      }}
                    >
                      <Trash2 size={16} />
                    </button>
                  </>
                )}
                {o.status === SalesOrderStatus.Confirmed && (
                  <>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-blue-600 hover:bg-blue-50 disabled:opacity-50"
                      disabled={fulfillMutation.isPending}
                      aria-label="Sevk oluştur"
                      title="Sevk oluştur"
                      onClick={async () => {
                        const ok = await confirm({
                          title: 'Sevk belgesi oluştur',
                          message: 'Onaylı siparişten irsaliye oluşturulsun mu? Belge depo onayına düşer.',
                          confirmLabel: 'Oluştur',
                          tone: 'primary',
                        });
                        if (!ok) return;
                        fulfillMutation.mutate(o.id, {
                          onSuccess: (data) => {
                            toast.success(`Sevk belgesi oluşturuldu: ${data.fulfilledInvoiceNumber ?? '—'}. Depo Onayı’ndan stok uygulayın.`);
                          },
                          onError: err => toast.apiError(err),
                        });
                      }}
                    >
                      <Truck size={16} />
                    </button>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-amber-600 hover:bg-amber-50"
                      aria-label="İptal"
                      title="İptal"
                      onClick={async () => {
                        const ok = await confirm({
                          title: 'Siparişi iptal et',
                          message: 'Siparişi iptal etmek istiyor musunuz? Rezervasyon serbest kalır.',
                          confirmLabel: 'İptal Et',
                          tone: 'danger',
                        });
                        if (!ok) return;
                        cancelMutation.mutate(o.id, { onError: err => toast.apiError(err) });
                      }}
                    >
                      <XCircle size={16} />
                    </button>
                  </>
                )}
                {o.status === SalesOrderStatus.Fulfilled && o.fulfilledInvoiceNumber && (
                  <Link
                    to="/warehouse"
                    className="inline-flex items-center px-2 text-xs font-medium text-blue-600 hover:underline"
                  >
                    Belge: {o.fulfilledInvoiceNumber}
                  </Link>
                )}
              </div>
            ),
          },
        ]}
      />

      <Modal
        isOpen={isFormOpen}
        onClose={() => { setIsFormOpen(false); resetForm(); }}
        title={editingId ? 'Sipariş Düzenle' : 'Yeni Satış Siparişi'}
        maxWidthClass="max-w-2xl"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="field-label">Cari</label>
            <select
              required
              className="field-input"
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
            <label className="field-label">Depo (rezervasyon)</label>
            <select
              className="field-input"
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
            <label className="field-label">Açıklama</label>
            <input
              className="field-input"
              value={description}
              onChange={e => setDescription(e.target.value)}
            />
          </div>
          <div className="space-y-2">
            <div className="field-label mb-0">Satırlar</div>
            {lines.map((line, index) => (
              <div key={line.key} className="grid grid-cols-12 gap-2 items-center">
                <select
                  className="field-input col-span-6 py-1.5 text-sm"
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
                  className="field-input col-span-2 py-1.5 text-sm"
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
                  className="field-input col-span-3 py-1.5 text-sm"
                  value={line.unitPrice}
                  onChange={e => {
                    const next = [...lines];
                    next[index] = { ...next[index], unitPrice: parseFloat(e.target.value) || 0 };
                    setLines(next);
                  }}
                />
                <button
                  type="button"
                  className="col-span-1 text-rose-500 flex justify-center rounded-lg p-1.5 hover:bg-rose-50"
                  onClick={() => setLines(lines.filter((_, i) => i !== index))}
                >
                  <Trash2 size={16} />
                </button>
              </div>
            ))}
            <button
              type="button"
              className="text-sm text-brand-600 hover:underline"
              onClick={() => setLines([...lines, { key: crypto.randomUUID(), productId: '', quantity: 1, unitPrice: 0 }])}
            >
              + Satır ekle
            </button>
          </div>
          <ModalFormFooter
            onCancel={() => { setIsFormOpen(false); resetForm(); }}
            submitLabel={editingId ? 'Güncelle' : 'Kaydet'}
            isSubmitting={createMutation.isPending || updateMutation.isPending}
          />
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
      {isLoading && <LoadingBlock rows={5} />}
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
              <StatusBadge tone={statusTone(order.status)}>{statusLabel(order.status)}</StatusBadge>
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

          <div className="card overflow-x-auto">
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
