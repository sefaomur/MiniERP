import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { CheckCircle2, Edit, Eye, PackageCheck, Plus, Trash2, XCircle } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { LoadingBlock } from '../components/LoadingBlock';
import { useToast, useConfirm } from '../components/feedback';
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

const statusTone = (s: PurchaseOrderStatus): 'slate' | 'emerald' | 'rose' | 'amber' | 'blue' => {
  switch (s) {
    case PurchaseOrderStatus.Draft: return 'slate';
    case PurchaseOrderStatus.Confirmed: return 'emerald';
    case PurchaseOrderStatus.Cancelled: return 'rose';
    case PurchaseOrderStatus.PartiallyReceived: return 'amber';
    case PurchaseOrderStatus.Received: return 'blue';
    default: return 'slate';
  }
};

const money = (n: number) =>
  `₺${n.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`;

type LineForm = UpsertPurchaseOrderLineDto & { key: string };

export const PurchaseOrders = () => {
  const toast = useToast();
  const confirm = useConfirm();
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
  const [orderDate, setOrderDate] = useState<string | null>(null);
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
    orderSupplierId: string,
    orderWarehouseId: string | null | undefined,
    orderDescription: string | null | undefined,
    orderLines: UpsertPurchaseOrderLineDto[],
    existingOrderDate: string
  ) => {
    setEditingId(id);
    setSupplierId(orderSupplierId);
    setWarehouseId(orderWarehouseId ?? defaultWarehouseId);
    setDescription(orderDescription ?? '');
    setOrderDate(existingOrderDate);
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
      toast.error('Tedarikçi ve en az bir satır gerekli.');
      return;
    }
    const payload = {
      supplierId,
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
        title="Satın Alma Siparişleri"
        description="Onay → Mal kabul (AIR irsaliye) → Depo Onayı’nda stok girişi. Kısmi kabul desteklenir."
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
        searchPlaceholder="Sipariş no veya tedarikçi ara…"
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
            id: 'supplier',
            header: 'Tedarikçi',
            searchValue: o => o.supplierName,
            cell: o => <span className="font-medium text-slate-900">{o.supplierName}</span>,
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
                {o.status === PurchaseOrderStatus.Draft && (
                  <>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                      onClick={() => openEdit(o.id, o.supplierId, o.warehouseId, o.description, o.lines, o.orderDate)}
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
                          message: 'Siparişi onaylamak istiyor musunuz?',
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
                {(o.status === PurchaseOrderStatus.Confirmed || o.status === PurchaseOrderStatus.PartiallyReceived) && (
                  <>
                    <button
                      type="button"
                      className="rounded-lg p-1.5 text-blue-600 hover:bg-blue-50"
                      onClick={() => setReceiveId(o.id)}
                      aria-label="Mal kabul"
                      title="Mal kabul"
                    >
                      <PackageCheck size={16} />
                    </button>
                    {o.status === PurchaseOrderStatus.Confirmed && (
                      <button
                        type="button"
                        className="rounded-lg p-1.5 text-amber-600 hover:bg-amber-50"
                        aria-label="İptal"
                        title="İptal"
                        onClick={async () => {
                          const ok = await confirm({
                            title: 'Siparişi iptal et',
                            message: 'Siparişi iptal etmek istiyor musunuz?',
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
                {o.lastReceivedInvoiceNumber && (
                  <Link
                    to="/warehouse"
                    className="inline-flex items-center px-2 text-xs font-medium text-blue-600 hover:underline"
                  >
                    {o.lastReceivedInvoiceNumber}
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
        title={editingId ? 'Sipariş Düzenle' : 'Yeni Satın Alma Siparişi'}
        maxWidthClass="max-w-2xl"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="field-label">Tedarikçi</label>
            <select
              required
              className="field-input"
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
            <label className="field-label">Hedef depo</label>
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
                  required
                  className="field-input col-span-6 py-2 text-sm"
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
                  className="field-input col-span-2 py-2 text-sm"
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
                  className="field-input col-span-3 py-2 text-sm"
                  value={line.unitPrice}
                  onChange={e => {
                    const next = [...lines];
                    next[index] = { ...next[index], unitPrice: Number(e.target.value) };
                    setLines(next);
                  }}
                />
                <button
                  type="button"
                  className="col-span-1 text-rose-500 flex justify-center rounded-lg p-1.5 hover:bg-rose-50 disabled:opacity-50"
                  onClick={() => setLines(lines.filter((_, i) => i !== index))}
                  disabled={lines.length === 1}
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
                toast.success(`Mal kabul irsaliyesi: ${data.lastReceivedInvoiceNumber ?? '—'}. Depo Onayı’ndan stok girişi yapın.`);
              },
              onError: err => toast.apiError(err),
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
      {isLoading && <LoadingBlock rows={5} />}
      {order && (
        <div className="space-y-5">
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-sm">
            <div>
              <div className="text-xs text-slate-500">Tedarikçi</div>
              <div className="font-medium">{order.supplierName}</div>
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
          </div>
          <div className="card overflow-x-auto">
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
  const toast = useToast();
  const { data: order, isLoading } = usePurchaseOrder(orderId);
  const [qtyByProduct, setQtyByProduct] = useState<Record<string, number>>({});

  useEffect(() => {
    setQtyByProduct({});
  }, [orderId]);

  const remainingLines = (order?.lines ?? []).filter(l => l.remainingQuantity > 0);

  return (
    <Modal
      isOpen={!!orderId}
      onClose={onClose}
      title={order ? `Mal kabul: ${order.orderNumber}` : 'Mal kabul'}
      maxWidthClass="max-w-xl"
    >
      {isLoading && <LoadingBlock rows={5} />}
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
            ))}
          </div>
          <div className="flex justify-end gap-2">
            <button type="button" onClick={onClose} className="btn-secondary">
              Vazgeç
            </button>
            <button
              type="button"
              disabled={isPending || remainingLines.length === 0}
              className="btn-primary"
              onClick={() => {
                const touched = remainingLines.filter(l => Object.prototype.hasOwnProperty.call(qtyByProduct, l.productId));
                if (touched.length === 0) {
                  onReceive(order.id, undefined);
                  return;
                }
                const partial = touched
                  .map(l => ({
                    productId: l.productId,
                    quantity: qtyByProduct[l.productId],
                  }))
                  .filter(l => l.quantity > 0);
                if (partial.length === 0) {
                  toast.error('Kabul için en az bir pozitif miktar girin.');
                  return;
                }
                onReceive(order.id, partial);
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
