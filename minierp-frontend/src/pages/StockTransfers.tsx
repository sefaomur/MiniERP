import { useMemo, useState } from 'react';
import { Plus } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useCreateStockTransfer, useStockTransfers } from '../hooks/useStockTransfers';
import { useWarehouses } from '../hooks/useWarehouses';
import { useProducts } from '../hooks/useProducts';
import { useToast } from '../components/feedback';
import { StockTransferStatus } from '../types';

const statusLabel = (s: StockTransferStatus) =>
  s === StockTransferStatus.Completed ? 'Tamamlandı' : s === StockTransferStatus.Cancelled ? 'İptal' : 'Taslak';

const statusTone = (s: StockTransferStatus): 'emerald' | 'rose' | 'amber' =>
  s === StockTransferStatus.Completed ? 'emerald' : s === StockTransferStatus.Cancelled ? 'rose' : 'amber';

export const StockTransfers = () => {
  const toast = useToast();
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

  return (
    <div className="space-y-6">
      <PageHeader
        title="Depo Transferleri"
        description="Depolar arası stok taşıması; maliyet, çıkış deposundan giriş deposuna taşınır."
        actions={
          <button type="button" onClick={() => setOpen(true)} className="btn-primary">
            <Plus size={18} /> Yeni Transfer
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Transferler yüklenirken hata oluştu."
        emptyText="Henüz transfer kaydı yok."
        searchPlaceholder="Transfer ara…"
        rows={transfers ?? []}
        rowKey={t => t.id}
        columns={[
          {
            id: 'transferNumber',
            header: 'No',
            searchValue: t => t.transferNumber,
            cell: t => <span className="font-mono font-medium text-slate-900">{t.transferNumber}</span>,
          },
          {
            id: 'fromWarehouseName',
            header: 'Kaynak',
            searchValue: t => t.fromWarehouseName,
            cell: t => t.fromWarehouseName,
          },
          {
            id: 'toWarehouseName',
            header: 'Hedef',
            searchValue: t => t.toWarehouseName,
            cell: t => t.toWarehouseName,
          },
          {
            id: 'status',
            header: 'Durum',
            cell: t => <StatusBadge tone={statusTone(t.status)}>{statusLabel(t.status)}</StatusBadge>,
          },
          {
            id: 'lines',
            header: 'Satır',
            cell: t => t.lines.length,
          },
        ]}
      />

      <Modal isOpen={open} onClose={() => setOpen(false)} title="Depo Transferi">
        <form
          className="space-y-4"
          onSubmit={e => {
            e.preventDefault();
            if (selected?.trackLots && !form.lotNumber.trim()) {
              toast.error('Lot takibi açık ürün için parti no girin.');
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
                onError: err => toast.apiError(err, 'Transfer başarısız.'),
              }
            );
          }}
        >
          <div>
            <label className="field-label">Kaynak Depo</label>
            <select required className="field-input bg-white" value={form.fromWarehouseId} onChange={e => setForm({ ...form, fromWarehouseId: e.target.value })}>
              <option value="">Kaynak depo</option>
              {activeWarehouses.map(w => <option key={w.id} value={w.id}>{w.name}</option>)}
            </select>
          </div>
          <div>
            <label className="field-label">Hedef Depo</label>
            <select required className="field-input bg-white" value={form.toWarehouseId} onChange={e => setForm({ ...form, toWarehouseId: e.target.value })}>
              <option value="">Hedef depo</option>
              {activeWarehouses.map(w => <option key={w.id} value={w.id}>{w.name}</option>)}
            </select>
          </div>
          <div>
            <label className="field-label">Ürün</label>
            <select required className="field-input bg-white" value={form.productId} onChange={e => setForm({ ...form, productId: e.target.value })}>
              <option value="">Ürün</option>
              {flatProducts.map(p => <option key={p.id} value={p.id}>{p.name} (stok: {p.currentStock})</option>)}
            </select>
          </div>
          <div>
            <label className="field-label">Miktar</label>
            <input type="number" min={1} required className="field-input" value={form.quantity} onChange={e => setForm({ ...form, quantity: parseInt(e.target.value) || 1 })} />
          </div>
          {selected?.trackLots && (
            <div>
              <label className="field-label">Parti No</label>
              <input required placeholder="Parti no" className="field-input" value={form.lotNumber} onChange={e => setForm({ ...form, lotNumber: e.target.value })} />
            </div>
          )}
          <div>
            <label className="field-label">Açıklama</label>
            <input placeholder="Açıklama" className="field-input" value={form.description} onChange={e => setForm({ ...form, description: e.target.value })} />
          </div>
          <ModalFormFooter
            onCancel={() => setOpen(false)}
            submitLabel="Transfer Et"
            isSubmitting={createMutation.isPending}
          />
        </form>
      </Modal>
    </div>
  );
};
