import { useState } from 'react';
import { Plus, Trash2, Edit, Tags } from 'lucide-react';
import { Modal } from '../components/Modal';
import type { ProductAttribute } from '../types';
import {
  useProductAttributes,
  useCreateProductAttribute,
  useUpdateProductAttribute,
  useDeleteProductAttribute,
} from '../hooks/useProductAttributes';
import { getErrorMessage } from '../services/api';

export const ProductAttributeList = () => {
  const { data: attributes, isLoading, isError } = useProductAttributes();
  const createMutation = useCreateProductAttribute();
  const updateMutation = useUpdateProductAttribute();
  const deleteMutation = useDeleteProductAttribute();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [formData, setFormData] = useState({ name: '', isActive: true });

  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingId(null);
    setFormData({ name: '', isActive: true });
  };

  const handleEdit = (attr: ProductAttribute) => {
    setEditingId(attr.id);
    setFormData({ name: attr.name, isActive: attr.isActive });
    setIsModalOpen(true);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const onError = (err: unknown) => alert(getErrorMessage(err));

    if (editingId) {
      updateMutation.mutate({ id: editingId, data: formData }, {
        onSuccess: () => handleCloseModal(),
        onError,
      });
    } else {
      createMutation.mutate(formData, {
        onSuccess: () => handleCloseModal(),
        onError,
      });
    }
  };

  const handleDelete = (id: string, name: string) => {
    if (window.confirm(`"${name}" özelliğini silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id, {
        onError: (err) => alert(getErrorMessage(err)),
      });
    }
  };

  if (isLoading) return <div className="text-xl text-slate-600">Özellikler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Özellikler yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
          <Tags size={28} /> Ürün Özellikleri
        </h1>
        <button
          onClick={() => setIsModalOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"
        >
          <Plus size={20} /> Yeni Özellik
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Özellik Adı</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {attributes?.length === 0 ? (
              <tr><td colSpan={3} className="p-8 text-center text-slate-500">Henüz özellik tanımı eklenmemiş.</td></tr>
            ) : (
              attributes?.map((a) => (
                <tr key={a.id} className="hover:bg-slate-50">
                  <td className="p-4 font-medium text-slate-900">{a.name}</td>
                  <td className="p-4">
                    <span className={`px-2 py-1 rounded text-xs font-semibold ${a.isActive ? 'bg-green-50 text-green-700' : 'bg-slate-100 text-slate-500'}`}>
                      {a.isActive ? 'Aktif' : 'Pasif'}
                    </span>
                  </td>
                  <td className="p-4 text-right space-x-2">
                    <button onClick={() => handleEdit(a)} className="text-blue-600 hover:text-blue-800"><Edit size={18} /></button>
                    <button onClick={() => handleDelete(a.id, a.name)} className="text-red-500 hover:text-red-700"><Trash2 size={18} /></button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <Modal isOpen={isModalOpen} onClose={handleCloseModal} title={editingId ? 'Özellik Düzenle' : 'Yeni Özellik'}>
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Özellik Adı</label>
            <input required placeholder="Renk, Beden, İşlemci..." className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.name} onChange={(e) => setFormData({ ...formData, name: e.target.value })} />
          </div>
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={formData.isActive}
              onChange={(e) => setFormData({ ...formData, isActive: e.target.checked })} />
            Aktif
          </label>
          <button type="submit" className="w-full bg-blue-600 text-white py-2 rounded-lg hover:bg-blue-700">
            {editingId ? 'Güncelle' : 'Kaydet'}
          </button>
        </form>
      </Modal>
    </div>
  );
};
