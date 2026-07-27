import { useMemo, useState } from 'react';
import { ArrowLeftRight, Plus } from 'lucide-react';
import { Modal } from '../components/Modal';
import { useCreateStockTransfer, useStockTransfers } from '../hooks/useStockTransfers';
import { useWarehouses } from '../hooks/useWarehouses';
import { useProducts } from '../hooks/useProducts';
import { getErrorMessage } from '../services/api';
import { StockTransferStatus } from '../types';

const statusLabel = (s: StockTransferStatus) =>
  s === StockTransferStatus.Completed ? 'Tamamlandı' : s === StockTransferStatus.Cancelled ? 'İptal' : 'Taslak';

export const StockTransfers = () => {
  const { data: transfers, isLoading, isError } = useStockTransfers();
  const { data: warehouses } = useWarehouses();
  const { data: products } = useProducts();
  const createMutation = useCreateStockTransfer();
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({
    fromWarehouseId: '',
    toWarehouseId: '',
    description: '',
    productId: '',
    quantity: 1,
    lotNumber: '',
  });

  const flatProducts = useMemo(() => {
    const list = [];
    for (const p of products ?? []) {
      if (p.variants?.length) list.push(...p.variants);
      else list.push(p);
    }
    return list;
  }, [products]);

  const selected = flatProducts.find(p => p.id === form.productId);
  const activeWarehouses = (warehouses ?? []).filter(w => w.isActive);

  if (isLoading) return <div className="text-xl text-slate-600">Transferler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Transferler yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
            <ArrowLeftRight className="text-blue-600" size={32} />
            Depo Transferleri
          </h1>
          <p className="text-sm text-slate-500 mt-1">Depolar arası stok taşıması.</p>
        </div>
        <button type="button" onClick={() => setOpen(true)} className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2">
          <Plus size={20} /> Yeni Transfer
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm">
          <thead className="bg-slate-50 border-b">
            <tr>
              <th className="p-4 font-semibold">No</th>
              <th className="p-4 font-semibold">Kaynak</th>
              <th className="p-4 font-semibold">Hedef</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold">Satır</th>
            </tr>
          </thead>
          <tbody className="divide-y">
            {(transfers ?? []).map(t => (
              <tr key={t.id}>
                <td className="p-4 font-mono">{t.transferNumber}</td>
                <td className="p-4">{t.fromWarehouseName}</td>
                <td className="p-4">{t.toWarehouseName}</td>
                <td className="p-4">{statusLabel(t.status)}</td>
                <td className="p-4">{t.lines.length}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Modal isOpen={open} onClose={() => setOpen(false)} title="Depo Transferi">
        <form
          className="space-y-3"
          onSubmit={e => {
            e.preventDefault();
            if (selected?.trackLots && !form.lotNumber.trim()) {
              alert('Lot takibi açık ürün için parti no girin.');
              return;
            }
            createMutation.mutate(
              {
                fromWarehouseId: form.fromWarehouseId,
                toWarehouseId: form.toWarehouseId,
                description: form.description || null,
                completeImmediately: true,
                lines: [
                  {
                    productId: form.productId,
                    quantity: form.quantity,
                    lotNumber: form.lotNumber.trim() || null,
                  },
                ],
              },
              {
                onSuccess: () => {
                  setOpen(false);
                  setForm({ fromWarehouseId: '', toWarehouseId: '', description: '', productId: '', quantity: 1, lotNumber: '' });
                },
                onError: err => alert(getErrorMessage(err, 'Transfer başarısız.')),
              }
            );
          }}
        >
          <select required className="w-full border rounded-lg px-3 py-2" value={form.fromWarehouseId} onChange={e => setForm({ ...form, fromWarehouseId: e.target.value })}>
            <option value="">Kaynak depo</option>
            {activeWarehouses.map(w => <option key={w.id} value={w.id}>{w.name}</option>)}
          </select>
          <select required className="w-full border rounded-lg px-3 py-2" value={form.toWarehouseId} onChange={e => setForm({ ...form, toWarehouseId: e.target.value })}>
            <option value="">Hedef depo</option>
            {activeWarehouses.map(w => <option key={w.id} value={w.id}>{w.name}</option>)}
          </select>
          <select required className="w-full border rounded-lg px-3 py-2" value={form.productId} onChange={e => setForm({ ...form, productId: e.target.value })}>
            <option value="">Ürün</option>
            {flatProducts.map(p => <option key={p.id} value={p.id}>{p.name} (stok: {p.currentStock})</option>)}
          </select>
          <input type="number" min={1} required className="w-full border rounded-lg px-3 py-2" value={form.quantity} onChange={e => setForm({ ...form, quantity: parseInt(e.target.value) || 1 })} />
          {selected?.trackLots && (
            <input required placeholder="Parti no" className="w-full border rounded-lg px-3 py-2" value={form.lotNumber} onChange={e => setForm({ ...form, lotNumber: e.target.value })} />
          )}
          <input placeholder="Açıklama" className="w-full border rounded-lg px-3 py-2" value={form.description} onChange={e => setForm({ ...form, description: e.target.value })} />
          <div className="flex justify-end gap-2 pt-2">
            <button type="button" onClick={() => setOpen(false)} className="px-4 py-2 text-slate-600">İptal</button>
            <button type="submit" disabled={createMutation.isPending} className="bg-blue-600 text-white px-4 py-2 rounded-lg disabled:opacity-50">Transfer Et</button>
          </div>
        </form>
      </Modal>
    </div>
  );
};
