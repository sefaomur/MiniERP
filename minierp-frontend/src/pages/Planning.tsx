import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Factory, RefreshCw, ShoppingCart } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useToast, useConfirm } from '../components/feedback';
import { useCustomers } from '../hooks/useCustomers';
import {
  usePlanningSuggestions,
  useCreateProductionFromPlan,
  useCreatePurchaseFromPlan,
} from '../hooks/usePlanning';
import { can } from '../auth/permissions';
import { CustomerType, PlanningAction, type PlanningSuggestion } from '../types';

const productTypeLabel = (t: number) => {
  switch (t) {
    case 1: return 'Hammadde';
    case 2: return 'Yarı mamül';
    case 3: return 'Mamül';
    case 4: return 'Sarf';
    default: return '-';
  }
};

export const Planning = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const { data, isLoading, isError, refetch, isFetching } = usePlanningSuggestions();
  const createProd = useCreateProductionFromPlan();
  const createPo = useCreatePurchaseFromPlan();
  const canProduce = can('productionOps');
  const canPurchase = can('purchasingOps');
  const { data: customers } = useCustomers({ enabled: canPurchase && can('customerRead') });

  const [purchaseTarget, setPurchaseTarget] = useState<PlanningSuggestion | null>(null);
  const [supplierId, setSupplierId] = useState('');
  const [unitPrice, setUnitPrice] = useState(0);

  const suppliers = useMemo(
    () =>
      (customers ?? []).filter(
        c => c.type === CustomerType.Supplier || c.type === CustomerType.Both
      ),
    [customers]
  );

  const suggestions = useMemo(
    () => (data?.suggestions ?? []).map((s, idx) => ({ ...s, _key: `${s.action}-${s.productId}-${s.depth}-${idx}` })),
    [data]
  );

  const openPurchase = (s: PlanningSuggestion) => {
    setPurchaseTarget(s);
    setSupplierId(suppliers[0]?.id ?? '');
    setUnitPrice(0);
  };

  const handleProduce = async (s: PlanningSuggestion) => {
    const ok = await confirm({
      title: 'Üretim emri aç',
      message: `${s.productName} için ${s.quantity} adet üretim emri (taslak) oluşturulsun mu?`,
      confirmLabel: 'Oluştur',
      tone: 'primary',
    });
    if (!ok) return;
    createProd.mutate(
      {
        productId: s.productId,
        quantity: s.quantity,
        salesOrderId: s.salesOrderId ?? null,
        description: s.salesOrderNumber ? `Plan: ${s.salesOrderNumber}` : 'MRP önerisi',
      },
      {
        onSuccess: () => toast.success('Üretim emri oluşturuldu (taslak).'),
        onError: err => toast.apiError(err),
      }
    );
  };

  const handlePurchaseSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!purchaseTarget || !supplierId) {
      toast.error('Tedarikçi seçin.');
      return;
    }
    createPo.mutate(
      {
        supplierId,
        warehouseId: purchaseTarget.warehouseId ?? null,
        description: purchaseTarget.salesOrderNumber
          ? `Plan: ${purchaseTarget.salesOrderNumber}`
          : 'MRP önerisi',
        lines: [
          {
            productId: purchaseTarget.productId,
            quantity: purchaseTarget.quantity,
            unitPrice,
          },
        ],
      },
      {
        onSuccess: () => {
          setPurchaseTarget(null);
          toast.success('Satın alma siparişi oluşturuldu (taslak).');
        },
        onError: err => toast.apiError(err),
      }
    );
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Planlama (MRP)"
        description={
          <>
            Taslak ve onaylı satış siparişlerindeki ATP eksikleri; reçete patlatılarak üretim / satın alma önerilir.
            Zaman fazı ve tedarik süresi yoktur.
            <span className="mt-1 block text-xs text-slate-400">
              {data?.salesOrderCount ?? 0} sipariş tarandı ·{' '}
              {data?.generatedAt ? new Date(data.generatedAt).toLocaleString('tr-TR') : ''}
            </span>
          </>
        }
        actions={
          <button type="button" onClick={() => refetch()} disabled={isFetching} className="btn-secondary">
            <RefreshCw size={16} className={isFetching ? 'animate-spin' : ''} />
            Yenile
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Planlama yüklenirken hata oluştu."
        emptyText="Eksik yok. Taslak/onaylı siparişlerde ATP yetersizliği bulunamadı."
        searchPlaceholder="Ürün ara…"
        rows={suggestions}
        rowKey={s => s._key}
        columns={[
          {
            id: 'action',
            header: 'Öneri',
            cell: s => (
              <>
                <StatusBadge tone={s.action === PlanningAction.Produce ? 'violet' : 'amber'}>
                  {s.action === PlanningAction.Produce ? 'Üret' : 'Satın al'}
                </StatusBadge>
                {s.depth > 0 && (
                  <span className="ml-2 text-xs text-slate-400">BOM seviye {s.depth}</span>
                )}
              </>
            ),
          },
          {
            id: 'product',
            header: 'Ürün',
            searchValue: s => s.productName,
            cell: s => (
              <>
                <div className="font-medium text-slate-900" style={{ paddingLeft: s.depth * 12 }}>
                  {s.productName}
                </div>
                <div className="text-xs text-slate-400">{s.sku}</div>
                {s.parentProductName && (
                  <div className="text-xs text-slate-400">← {s.parentProductName}</div>
                )}
              </>
            ),
          },
          {
            id: 'type',
            header: 'Tür',
            cell: s => productTypeLabel(s.productType),
          },
          {
            id: 'available',
            header: 'ATP',
            className: 'text-right',
            cell: s => s.availableQty,
          },
          {
            id: 'incoming',
            header: 'Yolda',
            className: 'text-right',
            cell: s =>
              s.incomingQty > 0 ? (
                <span className="font-medium text-sky-600" title="Açık satın alma / üretim emirlerinden mahsup edildi">
                  {s.incomingQty}
                </span>
              ) : (
                <span className="text-slate-300">—</span>
              ),
          },
          {
            id: 'required',
            header: 'İhtiyaç',
            className: 'text-right',
            cell: s => s.requiredQty,
          },
          {
            id: 'quantity',
            header: 'Öneri miktar',
            className: 'text-right',
            cell: s => <span className="font-semibold text-slate-900">{s.quantity}</span>,
          },
          {
            id: 'source',
            header: 'Kaynak',
            cell: s => (
              <span className="text-xs">
                {s.salesOrderNumber && (
                  <div>
                    <Link to="/orders" className="text-blue-600 hover:underline">
                      {s.salesOrderNumber}
                    </Link>
                  </div>
                )}
                {s.warehouseName && <div className="text-slate-400">{s.warehouseName}</div>}
              </span>
            ),
          },
          {
            id: 'actions',
            header: 'İşlem',
            className: 'text-right',
            cell: s => (
              <div className="flex justify-end">
                {s.action === PlanningAction.Produce ? (
                  canProduce ? (
                    <button
                      type="button"
                      disabled={createProd.isPending}
                      onClick={() => handleProduce(s)}
                      className="rounded-lg p-1.5 text-violet-600 hover:bg-violet-50 disabled:opacity-50"
                      aria-label="Emir aç"
                      title="Emir aç"
                    >
                      <Factory size={16} />
                    </button>
                  ) : (
                    <span className="text-xs text-slate-400">Üretim yetkisi yok</span>
                  )
                ) : canPurchase ? (
                  <button
                    type="button"
                    onClick={() => openPurchase(s)}
                    className="rounded-lg p-1.5 text-amber-600 hover:bg-amber-50"
                    aria-label="PO aç"
                    title="PO aç"
                  >
                    <ShoppingCart size={16} />
                  </button>
                ) : (
                  <span className="text-xs text-slate-400">Satın alma yetkisi yok</span>
                )}
              </div>
            ),
          },
        ]}
      />

      <Modal
        isOpen={!!purchaseTarget}
        onClose={() => setPurchaseTarget(null)}
        title={purchaseTarget ? `Satın alma: ${purchaseTarget.productName}` : 'Satın alma'}
        maxWidthClass="max-w-md"
      >
        {purchaseTarget && (
          <form onSubmit={handlePurchaseSubmit} className="space-y-4">
            <p className="text-sm text-slate-500">
              Miktar: <strong>{purchaseTarget.quantity}</strong> · Taslak PO oluşturulur.
            </p>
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
              <label className="field-label">Birim fiyat</label>
              <input
                type="number"
                min={0}
                step="0.01"
                className="field-input"
                value={unitPrice}
                onChange={e => setUnitPrice(Number(e.target.value))}
              />
              {unitPrice <= 0 && (
                <p className="mt-1 text-xs text-amber-600">
                  Fiyat 0 girilirse mal kabulünde ortalama maliyet sıfıra çekilir.
                </p>
              )}
            </div>
            <ModalFormFooter
              onCancel={() => setPurchaseTarget(null)}
              submitLabel="Taslak PO oluştur"
              isSubmitting={createPo.isPending}
            />
          </form>
        )}
      </Modal>
    </div>
  );
};
