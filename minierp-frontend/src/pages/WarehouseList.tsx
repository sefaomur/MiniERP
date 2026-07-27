import { useState } from 'react';
import { Plus, Pencil, Warehouse as WarehouseIcon } from 'lucide-react';
import { Modal } from '../components/Modal';
import { useCreateWarehouse, useUpdateWarehouse, useWarehouses } from '../hooks/useWarehouses';
import { getErrorMessage } from '../services/api';
import type { Warehouse } from '../types';

export const WarehouseList = () => {
  const { data: warehouses, isLoading, isError } = useWarehouses();
  const createMutation = useCreateWarehouse();
  const updateMutation = useUpdateWarehouse();
  const [createOpen, setCreateOpen] = useState(false);
  const [editing, setEditing] = useState<Warehouse | null>(null);
  const [form, setForm] = useState({ code: '', name: '', isDefault: false, isActive: true });

  const openCreate = () => {
    setForm({ code: '', name: '', isDefault: false, isActive: true });
    setCreateOpen(true);
  };

  const openEdit = (w: Warehouse) => {
    setEditing(w);
    setForm({ code: w.code, name: w.name, isDefault: w.isDefault, isActive: w.isActive });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Depolar yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Depolar yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
            <WarehouseIcon className="text-blue-600" size={32} />
            Depolar
          </h1>
          <p className="text-sm text-slate-500 mt-1">Stok lokasyonlarını yönetin. Varsayılan depo onay ve üretimde kullanılır.</p>
        </div>
        <button type="button" onClick={openCreate} className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2">
          <Plus size={20} /> Depo Ekle
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm">
          <thead className="bg-slate-50 border-b border-slate-200">
            <tr>
              <th className="p-4 font-semibold">Kod</th>
              <th className="p-4 font-semibold">Ad</th>
              <th className="p-4 font-semibold">Varsayılan</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold text-right">İşlem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {(warehouses ?? []).map(w => (
              <tr key={w.id} className="hover:bg-slate-50">
                <td className="p-4 font-mono font-medium">{w.code}</td>
                <td className="p-4">{w.name}</td>
                <td className="p-4">{w.isDefault ? 'Evet' : '—'}</td>
                <td className="p-4">{w.isActive ? 'Aktif' : 'Pasif'}</td>
                <td className="p-4 text-right">
                  <button type="button" onClick={() => openEdit(w)} className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg">
                    <Pencil size={18} />
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Modal isOpen={createOpen} onClose={() => setCreateOpen(false)} title="Yeni Depo">
        <form
          className="space-y-4"
          onSubmit={e => {
            e.preventDefault();
            createMutation.mutate(
              { code: form.code, name: form.name, isDefault: form.isDefault },
              {
                onSuccess: () => setCreateOpen(false),
                onError: err => alert(getErrorMessage(err, 'Depo oluşturulamadı.')),
              }
            );
          }}
        >
          <input required placeholder="Kod" className="w-full border rounded-lg px-3 py-2" value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} />
          <input required placeholder="Ad" className="w-full border rounded-lg px-3 py-2" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} />
          <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.isDefault} onChange={e => setForm({ ...form, isDefault: e.target.checked })} /> Varsayılan depo</label>
          <div className="flex justify-end gap-2">
            <button type="button" onClick={() => setCreateOpen(false)} className="px-4 py-2 text-slate-600">İptal</button>
            <button type="submit" className="bg-blue-600 text-white px-4 py-2 rounded-lg">Kaydet</button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={!!editing} onClose={() => setEditing(null)} title="Depoyu Düzenle">
        <form
          className="space-y-4"
          onSubmit={e => {
            e.preventDefault();
            if (!editing) return;
            updateMutation.mutate(
              { id: editing.id, data: form },
              {
                onSuccess: () => setEditing(null),
                onError: err => alert(getErrorMessage(err, 'Depo güncellenemedi.')),
              }
            );
          }}
        >
          <input required className="w-full border rounded-lg px-3 py-2" value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} />
          <input required className="w-full border rounded-lg px-3 py-2" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} />
          <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.isDefault} onChange={e => setForm({ ...form, isDefault: e.target.checked })} /> Varsayılan</label>
          <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} /> Aktif</label>
          <div className="flex justify-end gap-2">
            <button type="button" onClick={() => setEditing(null)} className="px-4 py-2 text-slate-600">İptal</button>
            <button type="submit" className="bg-blue-600 text-white px-4 py-2 rounded-lg">Güncelle</button>
          </div>
        </form>
      </Modal>
    </div>
  );
};
