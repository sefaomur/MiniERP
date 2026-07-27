import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Factory, RefreshCw, ShoppingCart } from 'lucide-react';
import { Modal } from '../components/Modal';
import { useCustomers } from '../hooks/useCustomers';
import {
  usePlanningSuggestions,
  useCreateProductionFromPlan,
  useCreatePurchaseFromPlan,
} from '../hooks/usePlanning';
import { getErrorMessage } from '../services/api';
import { PlanningAction, type PlanningSuggestion } from '../types';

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
  const { data, isLoading, isError, refetch, isFetching } = usePlanningSuggestions();
  const createProd = useCreateProductionFromPlan();
  const createPo = useCreatePurchaseFromPlan();
  const { data: customers } = useCustomers();

  const [purchaseTarget, setPurchaseTarget] = useState<PlanningSuggestion | null>(null);
  const [supplierId, setSupplierId] = useState('');
  const [unitPrice, setUnitPrice] = useState(0);

  const suppliers = useMemo(
    () => (customers ?? []).filter(c => c.type === 2),
    [customers]
  );

  const suggestions = data?.suggestions ?? [];

  const openPurchase = (s: PlanningSuggestion) => {
    setPurchaseTarget(s);
    setSupplierId(suppliers[0]?.id ?? '');
    setUnitPrice(0);
  };

  const handleProduce = (s: PlanningSuggestion) => {
    if (!window.confirm(`${s.productName} için ${s.quantity} adet üretim emri (taslak) oluşturulsun mu?`)) return;
    createProd.mutate(
      {
        productId: s.productId,
        quantity: s.quantity,
        salesOrderId: s.salesOrderId ?? null,
        description: s.salesOrderNumber ? `Plan: ${s.salesOrderNumber}` : 'MRP önerisi',
      },
      {
        onSuccess: () => alert('Üretim emri oluşturuldu (taslak).'),
        onError: err => alert(getErrorMessage(err)),
      }
    );
  };

  const handlePurchaseSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!purchaseTarget || !supplierId) {
      alert('Tedarikçi seçin.');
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
          alert('Satın alma siparişi oluşturuldu (taslak).');
        },
        onError: err => alert(getErrorMessage(err)),
      }
    );
  };

  if (isLoading) return <div className="text-xl text-slate-600">Planlama yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Planlama yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-start gap-4">
        <div>
          <h1 className="text-3xl font-bold text-slate-800">Planlama (MRP)</h1>
          <p className="text-sm text-slate-500 mt-1">
            Taslak ve onaylı satış siparişlerindeki ATP eksikleri; reçete patlatılarak üretim / satın alma önerilir.
            Zaman fazı ve tedarik süresi yoktur.
          </p>
          <p className="text-xs text-slate-400 mt-1">
            {data?.salesOrderCount ?? 0} sipariş tarandı ·{' '}
            {data?.generatedAt ? new Date(data.generatedAt).toLocaleString('tr-TR') : ''}
          </p>
        </div>
        <button
          type="button"
          onClick={() => refetch()}
          disabled={isFetching}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg border border-slate-200 bg-white text-slate-700 hover:bg-slate-50 disabled:opacity-50"
        >
          <RefreshCw size={16} className={isFetching ? 'animate-spin' : ''} />
          Yenile
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Öneri</th>
              <th className="p-4 font-semibold">Ürün</th>
              <th className="p-4 font-semibold">Tür</th>
              <th className="p-4 font-semibold text-right">ATP</th>
              <th className="p-4 font-semibold text-right">İhtiyaç</th>
              <th className="p-4 font-semibold text-right">Öneri miktar</th>
              <th className="p-4 font-semibold">Kaynak</th>
              <th className="p-4 font-semibold text-right">İşlem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {suggestions.length === 0 ? (
              <tr>
                <td colSpan={8} className="p-8 text-center text-slate-500">
                  Eksik yok. Taslak/onaylı siparişlerde ATP yetersizliği bulunamadı.
                </td>
              </tr>
            ) : (
              suggestions.map((s, idx) => (
                <tr key={`${s.action}-${s.productId}-${s.depth}-${idx}`} className="hover:bg-slate-50">
                  <td className="p-4">
                    <span
                      className={`px-2 py-1 rounded text-xs font-semibold ${
                        s.action === PlanningAction.Produce
                          ? 'bg-violet-50 text-violet-700'
                          : 'bg-amber-50 text-amber-800'
                      }`}
                    >
                      {s.action === PlanningAction.Produce ? 'Üret' : 'Satın al'}
                    </span>
                    {s.depth > 0 && (
                      <span className="ml-2 text-xs text-slate-400">BOM seviye {s.depth}</span>
                    )}
                  </td>
                  <td className="p-4">
                    <div className="font-medium text-slate-900" style={{ paddingLeft: s.depth * 12 }}>
                      {s.productName}
                    </div>
                    <div className="text-xs text-slate-400">{s.sku}</div>
                    {s.parentProductName && (
                      <div className="text-xs text-slate-400">← {s.parentProductName}</div>
                    )}
                  </td>
                  <td className="p-4">{productTypeLabel(s.productType)}</td>
                  <td className="p-4 text-right">{s.availableQty}</td>
                  <td className="p-4 text-right">{s.requiredQty}</td>
                  <td className="p-4 text-right font-semibold text-slate-900">{s.quantity}</td>
                  <td className="p-4 text-xs">
                    {s.salesOrderNumber && (
                      <div>
                        <Link to="/orders" className="text-blue-600 hover:underline">
                          {s.salesOrderNumber}
                        </Link>
                      </div>
                    )}
                    {s.warehouseName && <div className="text-slate-400">{s.warehouseName}</div>}
                  </td>
                  <td className="p-4 text-right space-x-2">
                    {s.action === PlanningAction.Produce ? (
                      <button
                        type="button"
                        disabled={createProd.isPending}
                        onClick={() => handleProduce(s)}
                        className="inline-flex items-center gap-1 text-violet-700 hover:underline text-sm disabled:opacity-50"
                      >
                        <Factory size={14} /> Emir aç
                      </button>
                    ) : (
                      <button
                        type="button"
                        onClick={() => openPurchase(s)}
                        className="inline-flex items-center gap-1 text-amber-800 hover:underline text-sm"
                      >
                        <ShoppingCart size={14} /> PO aç
                      </button>
                    )}
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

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
              <label className="block text-sm font-medium text-slate-700 mb-1">Birim fiyat</label>
              <input
                type="number"
                min={0}
                step="0.01"
                className="w-full border border-slate-300 rounded-lg px-3 py-2"
                value={unitPrice}
                onChange={e => setUnitPrice(Number(e.target.value))}
              />
            </div>
            <button
              type="submit"
              disabled={createPo.isPending}
              className="w-full bg-blue-600 text-white py-2 rounded-lg hover:bg-blue-700 disabled:opacity-50"
            >
              Taslak PO oluştur
            </button>
          </form>
        )}
      </Modal>
    </div>
  );
};
