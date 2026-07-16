import { useState } from 'react';
import { Plus, Trash2, Edit, FolderTree } from 'lucide-react';
import { Modal } from '../components/Modal';
import type { Category } from '../types';
import {
  useCategories,
  useCreateCategory,
  useUpdateCategory,
  useDeleteCategory,
} from '../hooks/useCategories';
import { getErrorMessage } from '../services/api';

export const CategoryList = () => {
  const { data: categories, isLoading, isError } = useCategories();
  const createMutation = useCreateCategory();
  const updateMutation = useUpdateCategory();
  const deleteMutation = useDeleteCategory();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [formData, setFormData] = useState({ name: '', description: '', isActive: true });

  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingId(null);
    setFormData({ name: '', description: '', isActive: true });
  };

  const handleEdit = (category: Category) => {
    setEditingId(category.id);
    setFormData({
      name: category.name,
      description: category.description,
      isActive: category.isActive,
    });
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
    if (window.confirm(`"${name}" kategorisini silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id, {
        onError: (err) => alert(getErrorMessage(err)),
      });
    }
  };

  if (isLoading) return <div className="text-xl text-slate-600">Kategoriler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Kategoriler yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
          <FolderTree size={28} /> Kategori Yönetimi
        </h1>
        <button
          onClick={() => setIsModalOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"
        >
          <Plus size={20} /> Yeni Kategori
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Ad</th>
              <th className="p-4 font-semibold">Açıklama</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {categories?.length === 0 ? (
              <tr><td colSpan={4} className="p-8 text-center text-slate-500">Henüz kategori eklenmemiş.</td></tr>
            ) : (
              categories?.map((c) => (
                <tr key={c.id} className="hover:bg-slate-50">
                  <td className="p-4 font-medium text-slate-900">{c.name}</td>
                  <td className="p-4">{c.description || '-'}</td>
                  <td className="p-4">
                    <span className={`px-2 py-1 rounded text-xs font-semibold ${c.isActive ? 'bg-green-50 text-green-700' : 'bg-slate-100 text-slate-500'}`}>
                      {c.isActive ? 'Aktif' : 'Pasif'}
                    </span>
                  </td>
                  <td className="p-4 text-right space-x-2">
                    <button onClick={() => handleEdit(c)} className="text-blue-600 hover:text-blue-800"><Edit size={18} /></button>
                    <button onClick={() => handleDelete(c.id, c.name)} className="text-red-500 hover:text-red-700"><Trash2 size={18} /></button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <Modal isOpen={isModalOpen} onClose={handleCloseModal} title={editingId ? 'Kategori Düzenle' : 'Yeni Kategori'}>
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Kategori Adı</label>
            <input required className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.name} onChange={(e) => setFormData({ ...formData, name: e.target.value })} />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Açıklama</label>
            <textarea className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.description} onChange={(e) => setFormData({ ...formData, description: e.target.value })} />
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
