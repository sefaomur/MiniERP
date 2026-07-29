import { useState } from 'react';
import { Plus, Trash2, Edit } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useToast, useConfirm } from '../components/feedback';
import type { Category } from '../types';
import {
  useCategories,
  useCreateCategory,
  useUpdateCategory,
  useDeleteCategory,
} from '../hooks/useCategories';

export const CategoryList = () => {
  const toast = useToast();
  const confirm = useConfirm();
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
    const onError = (err: unknown) => toast.apiError(err);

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

  const handleDelete = async (id: string, name: string) => {
    const ok = await confirm({
      title: 'Kategoriyi sil',
      message: `"${name}" kategorisini silmek istediğinize emin misiniz?`,
      confirmLabel: 'Sil',
      tone: 'danger',
    });
    if (!ok) return;
    deleteMutation.mutate(id, {
      onError: err => toast.apiError(err),
    });
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Kategori Yönetimi"
        description="Ürünleri gruplamak için kategori ağacını yönetin."
        actions={
          <button type="button" onClick={() => setIsModalOpen(true)} className="btn-primary">
            <Plus size={18} /> Yeni Kategori
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Kategoriler yüklenirken hata oluştu."
        emptyText="Henüz kategori eklenmemiş."
        searchPlaceholder="Kategori ara…"
        rows={categories ?? []}
        rowKey={c => c.id}
        columns={[
          {
            id: 'name',
            header: 'Ad',
            searchValue: c => c.name,
            cell: c => <span className="font-medium text-slate-900">{c.name}</span>,
          },
          {
            id: 'description',
            header: 'Açıklama',
            searchValue: c => c.description,
            cell: c => c.description || '—',
          },
          {
            id: 'status',
            header: 'Durum',
            cell: c => (
              <StatusBadge tone={c.isActive ? 'emerald' : 'slate'}>
                {c.isActive ? 'Aktif' : 'Pasif'}
              </StatusBadge>
            ),
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: c => (
              <div className="flex justify-end gap-1">
                <button
                  type="button"
                  onClick={() => handleEdit(c)}
                  className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                  aria-label="Düzenle"
                >
                  <Edit size={16} />
                </button>
                <button
                  type="button"
                  onClick={() => handleDelete(c.id, c.name)}
                  className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                  aria-label="Sil"
                >
                  <Trash2 size={16} />
                </button>
              </div>
            ),
          },
        ]}
      />

      <Modal
        isOpen={isModalOpen}
        onClose={handleCloseModal}
        title={editingId ? 'Kategori Düzenle' : 'Yeni Kategori'}
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="field-label">Kategori Adı</label>
            <input
              required
              className="field-input"
              value={formData.name}
              onChange={e => setFormData({ ...formData, name: e.target.value })}
            />
          </div>
          <div>
            <label className="field-label">Açıklama</label>
            <textarea
              className="field-input"
              rows={3}
              value={formData.description}
              onChange={e => setFormData({ ...formData, description: e.target.value })}
            />
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={formData.isActive}
              onChange={e => setFormData({ ...formData, isActive: e.target.checked })}
            />
            Aktif
          </label>
          <ModalFormFooter
            onCancel={handleCloseModal}
            submitLabel={editingId ? 'Güncelle' : 'Kaydet'}
            isSubmitting={createMutation.isPending || updateMutation.isPending}
          />
        </form>
      </Modal>
    </div>
  );
};
