import { useEffect, useMemo, useState } from 'react';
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
  CustomerType,
  SalesOrderStatus,
  SuggestedStockAction,
  type FulfillSalesOrderDto,
  type Product,
  type UpsertSalesOrderLineDto,
} from '../types';

const statusLabel = (s: SalesOrderStatus) => {
  switch (s) {
    case SalesOrderStatus.Draft: return 'Taslak';
    case SalesOrderStatus.Confirmed: return 'Onaylı';
    case SalesOrderStatus.Cancelled: return 'İptal';
    case SalesOrderStatus.Shipping: return 'Depo onayı bekliyor';
    case SalesOrderStatus.Fulfilled: return 'Sevk edildi';
    case SalesOrderStatus.PartiallyFulfilled: return 'Kısmi sevk';
    default: return '-';
  }
};

const statusTone = (s: SalesOrderStatus): 'slate' | 'emerald' | 'rose' | 'blue' | 'violet' | 'amber' => {
  switch (s) {
    case SalesOrderStatus.Draft: return 'slate';
    case SalesOrderStatus.Confirmed: return 'emerald';
    case SalesOrderStatus.Cancelled: return 'rose';
    case SalesOrderStatus.Shipping: return 'violet';
    case SalesOrderStatus.Fulfilled: return 'blue';
    case SalesOrderStatus.PartiallyFulfilled: return 'amber';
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
  const eligibleCustomers = useMemo(
    () =>
      (customers ?? []).filter(
        c => c.type === CustomerType.Customer || c.type === CustomerType.Both
      ),
    [customers]
  );

  const createMutation = useCreateSalesOrder();
  const updateMutation = useUpdateSalesOrder();
  const deleteMutation = useDeleteSalesOrder();
  const confirmMutation = useConfirmSalesOrder();
  const cancelMutation = useCancelSalesOrder();
  const fulfillMutation = useFulfillSalesOrder();

  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [fulfillTargetId, setFulfillTargetId] = useState<string | null>(null);
  const [bomProduct, setBomProduct] = useState<Product | null>(null);

  const [customerId, setCustomerId] = useState('');
  const [warehouseId, setWarehouseId] = useState('');
  const [description, setDescription] = useState('');
  const [orderDate, setOrderDate] = useState<string | null>(null);
  const [requestedDeliveryDate, setRequestedDeliveryDate] = useState('');
  const [paymentTermDays, setPaymentTermDays] = useState('');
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
    setRequestedDeliveryDate('');
    setPaymentTermDays('');
    setLines([{ key: crypto.randomUUID(), productId: '', quantity: 1, unitPrice: 0 }]);
  };

  const openCreate = () => {
    resetForm();
    setWarehouseId(defaultWarehouseId);
    setIsFormOpen(true);
  };

  const openEdit = (o: {
    id: string;
    customerId: string;
    warehouseId?: string | null;
    description?: string | null;
    orderDate: string;
    requestedDeliveryDate?: string | null;
    paymentTermDays?: number | null;
    lines: UpsertSalesOrderLineDto[];
  }) => {
    setEditingId(o.id);
    setCustomerId(o.customerId);
    setWarehouseId(o.warehouseId ?? defaultWarehouseId);
    setDescription(o.description ?? '');
    setOrderDate(o.orderDate);
    setRequestedDeliveryDate(o.requestedDeliveryDate?.slice(0, 10) ?? '');
    setPaymentTermDays(o.paymentTermDays != null ? String(o.paymentTermDays) : '');
    setLines(o.lines.map(l => ({ ...l, key: crypto.randomUUID() })));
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
      requestedDeliveryDate: requestedDeliveryDate || null,
      paymentTermDays: paymentTermDays === '' ? null : Number(paymentTermDays),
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
                      onClick={() => openEdit(o)}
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
                {(o.status === SalesOrderStatus.Confirmed
                  || o.status === SalesOrderStatus.PartiallyFulfilled
                  || (o.status === SalesOrderStatus.Shipping
                    && o.lines.some(l => l.remainingQuantity > 0))) && (
                  <>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-blue-600 hover:bg-blue-50 disabled:opacity-50"
                      disabled={fulfillMutation.isPending}
                      aria-label="Sevk oluştur"
                      title="Sevk irsaliyesi oluştur (kısmi sevk desteklenir)"
                      onClick={() => setFulfillTargetId(o.id)}
                    >
                      <Truck size={16} />
                    </button>
                    {o.status === SalesOrderStatus.Confirmed && (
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
                    )}
                  </>
                )}
                {(o.status === SalesOrderStatus.Fulfilled
                  || o.status === SalesOrderStatus.Shipping
                  || o.status === SalesOrderStatus.PartiallyFulfilled)
                  && o.lastFulfilledInvoiceNumber && (
                  <Link
                    to="/warehouse"
                    className="inline-flex items-center px-2 text-xs font-medium text-blue-600 hover:underline"
                  >
                    Son belge: {o.lastFulfilledInvoiceNumber}
                  </Link>
                )}
              </div>
            ),
          },
        ]}
      />

      <FulfillModal
        orderId={fulfillTargetId}
        onClose={() => setFulfillTargetId(null)}
        isPending={fulfillMutation.isPending}
        onFulfill={(id, data) => {
          fulfillMutation.mutate(
            { id, dto: data },
            {
              onSuccess: result => {
                toast.success(
                  `Sevk belgesi oluşturuldu: ${result.lastFulfilledInvoiceNumber ?? '—'}. Depo Onayı’ndan stok uygulayın.`,
                );
                setFulfillTargetId(null);
              },
              onError: err => toast.apiError(err),
            },
          );
        }}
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
              onChange={e => {
                const id = e.target.value;
                setCustomerId(id);
                const c = eligibleCustomers.find(x => x.id === id);
                if (c?.defaultPaymentTermDays != null && paymentTermDays === '') {
                  setPaymentTermDays(String(c.defaultPaymentTermDays));
                }
              }}
            >
              <option value="">Seçiniz...</option>
              {eligibleCustomers.map(c => (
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
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="field-label">Teslim tarihi</label>
              <input
                type="date"
                className="field-input"
                value={requestedDeliveryDate}
                onChange={e => setRequestedDeliveryDate(e.target.value)}
              />
            </div>
            <div>
              <label className="field-label">Vade (gün)</label>
              <input
                type="number"
                min={0}
                max={3650}
                className="field-input"
                placeholder="Cari varsayılanı"
                value={paymentTermDays}
                onChange={e => setPaymentTermDays(e.target.value)}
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
            {order.requestedDeliveryDate && (
              <div>
                <div className="text-xs text-slate-500">Teslim tarihi</div>
                <div>{new Date(order.requestedDeliveryDate).toLocaleDateString('tr-TR')}</div>
              </div>
            )}
            {order.paymentTermDays != null && (
              <div>
                <div className="text-xs text-slate-500">Vade</div>
                <div>{order.paymentTermDays} gün</div>
              </div>
            )}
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
                  <th className="px-3 py-2 text-right">Sipariş</th>
                  <th className="px-3 py-2 text-right">Sevk</th>
                  <th className="px-3 py-2 text-right">Teslim</th>
                  <th className="px-3 py-2 text-right">Kalan</th>
                  <th className="px-3 py-2 text-right">Birim Fiyat</th>
                  <th className="px-3 py-2 text-right">Toplam</th>
                </tr>
              </thead>
              <tbody className="divide-y">
                {order.lines.map(l => (
                  <tr key={l.id}>
                    <td className="px-3 py-2">{l.productName} <span className="text-slate-400 text-xs">({l.sku})</span></td>
                    <td className="px-3 py-2 text-right">{l.quantity}</td>
                    <td className="px-3 py-2 text-right">{l.shippedQuantity}</td>
                    <td className="px-3 py-2 text-right">{l.deliveredQuantity}</td>
                    <td className="px-3 py-2 text-right">{l.remainingQuantity}</td>
                    <td className="px-3 py-2 text-right">{money(l.unitPrice)}</td>
                    <td className="px-3 py-2 text-right font-medium">{money(l.lineTotal)}</td>
                  </tr>
                ))}
              </tbody>
              <tfoot className="border-t bg-slate-50 text-sm">
                <tr>
                  <td colSpan={6} className="px-3 py-1.5 text-right text-slate-500">Ara toplam</td>
                  <td className="px-3 py-1.5 text-right">{money(order.subTotal)}</td>
                </tr>
                <tr>
                  <td colSpan={6} className="px-3 py-1.5 text-right text-slate-500">Vergi (varsayılan)</td>
                  <td className="px-3 py-1.5 text-right">{money(order.taxTotal)}</td>
                </tr>
                <tr>
                  <td colSpan={6} className="px-3 py-1.5 text-right font-semibold text-slate-700">Genel toplam</td>
                  <td className="px-3 py-1.5 text-right font-bold text-slate-900">{money(order.grandTotal)}</td>
                </tr>
              </tfoot>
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

function FulfillModal({
  orderId,
  onClose,
  onFulfill,
  isPending,
}: {
  orderId: string | null;
  onClose: () => void;
  onFulfill: (id: string, data: FulfillSalesOrderDto) => void;
  isPending: boolean;
}) {
  const toast = useToast();
  const { data: order, isLoading } = useSalesOrder(orderId);
  const [qtyByProduct, setQtyByProduct] = useState<Record<string, number>>({});
  const [description, setDescription] = useState('');

  useEffect(() => {
    setQtyByProduct({});
    setDescription('');
  }, [orderId]);

  const remainingLines = (order?.lines ?? []).filter(l => l.remainingQuantity > 0);

  const submit = () => {
    if (!order) return;

    const touched = remainingLines.filter(l =>
      Object.prototype.hasOwnProperty.call(qtyByProduct, l.productId),
    );
    let lines: { productId: string; quantity: number }[] | undefined;
    if (touched.length > 0) {
      const partial = touched
        .map(l => ({ productId: l.productId, quantity: qtyByProduct[l.productId] }))
        .filter(l => l.quantity > 0);
      if (partial.length === 0) {
        toast.error('Sevk için en az bir pozitif miktar girin.');
        return;
      }
      for (const line of partial) {
        const rem = remainingLines.find(l => l.productId === line.productId)?.remainingQuantity ?? 0;
        if (line.quantity > rem) {
          toast.error('Sevk miktarı kalan sipariş miktarını aşamaz.');
          return;
        }
      }
      lines = partial;
    }

    onFulfill(order.id, {
      description: description.trim() || null,
      lines,
    });
  };

  return (
    <Modal
      isOpen={!!orderId}
      onClose={onClose}
      title={order ? `Sevk: ${order.orderNumber}` : 'Sevk'}
      maxWidthClass="max-w-xl"
    >
      {isLoading && <LoadingBlock rows={5} />}
      {order && (
        <div className="space-y-4">
          <p className="text-sm text-slate-500">
            Miktar boş bırakılırsa kalan tüm kalemler sevk edilir. Stok Depo Onayı sonrası çıkar;
            aynı siparişten birden fazla irsaliye oluşturulabilir.
          </p>

          <div>
            <label className="field-label" htmlFor="fulfill-desc">
              Açıklama
            </label>
            <input
              id="fulfill-desc"
              className="field-input"
              placeholder="Opsiyonel"
              value={description}
              onChange={e => setDescription(e.target.value)}
              maxLength={500}
            />
          </div>

          <div className="space-y-2">
            <div className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Sevk miktarları
            </div>
            {remainingLines.length === 0 ? (
              <p className="text-sm text-slate-500">Sevk edilecek kalan miktar yok.</p>
            ) : (
              remainingLines.map(l => (
                <div key={l.id} className="flex items-center gap-3 text-sm">
                  <div className="flex-1">
                    <div className="font-medium">{l.productName}</div>
                    <div className="text-xs text-slate-500">
                      Sipariş {l.quantity} · Teslim {l.deliveredQuantity} · Kalan {l.remainingQuantity}
                      {l.pendingWarehouseQuantity > 0 &&
                        ` · Depo bekleyen ${l.pendingWarehouseQuantity}`}
                    </div>
                  </div>
                  <input
                    type="number"
                    min={0}
                    max={l.remainingQuantity}
                    placeholder={`${l.remainingQuantity}`}
                    className="field-input w-24 py-1.5"
                    value={qtyByProduct[l.productId] ?? ''}
                    onChange={e => {
                      const raw = e.target.value;
                      setQtyByProduct(prev => {
                        if (raw === '') {
                          const next = { ...prev };
                          delete next[l.productId];
                          return next;
                        }
                        return { ...prev, [l.productId]: Number(raw) };
                      });
                    }}
                  />
                </div>
              ))
            )}
          </div>

          <div className="flex justify-end gap-2">
            <button type="button" onClick={onClose} className="btn-secondary">
              Vazgeç
            </button>
            <button
              type="button"
              disabled={isPending || remainingLines.length === 0}
              className="btn-primary"
              onClick={submit}
            >
              İrsaliye oluştur
            </button>
          </div>
        </div>
      )}
    </Modal>
  );
}
