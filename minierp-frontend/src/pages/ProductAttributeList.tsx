import { useState } from 'react';
import { Plus, Trash2, Edit } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useToast, useConfirm } from '../components/feedback';
import type { ProductAttribute } from '../types';
import {
  useProductAttributes,
  useCreateProductAttribute,
  useUpdateProductAttribute,
  useDeleteProductAttribute,
} from '../hooks/useProductAttributes';

export const ProductAttributeList = () => {
  const toast = useToast();
  const confirm = useConfirm();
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
      title: 'Özelliği sil',
      message: `"${name}" özelliğini silmek istediğinize emin misiniz?`,
      confirmLabel: 'Sil',
      tone: 'danger',
    });
    if (!ok) return;
    deleteMutation.mutate(id, {
      onError: (err) => toast.apiError(err),
    });
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Ürün Özellikleri"
        description="Varyant üretmek için kullanılan renk, beden gibi özellik tanımları."
        actions={
          <button type="button" onClick={() => setIsModalOpen(true)} className="btn-primary">
            <Plus size={18} /> Yeni Özellik
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Özellikler yüklenirken hata oluştu."
        emptyText="Henüz özellik tanımı eklenmemiş."
        searchPlaceholder="Özellik ara…"
        rows={attributes ?? []}
        rowKey={a => a.id}
        columns={[
          {
            id: 'name',
            header: 'Özellik Adı',
            searchValue: a => a.name,
            cell: a => <span className="font-medium text-slate-900">{a.name}</span>,
          },
          {
            id: 'status',
            header: 'Durum',
            cell: a => (
              <StatusBadge tone={a.isActive ? 'emerald' : 'slate'}>
                {a.isActive ? 'Aktif' : 'Pasif'}
              </StatusBadge>
            ),
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: a => (
              <div className="flex justify-end gap-1">
                <button
                  type="button"
                  onClick={() => handleEdit(a)}
                  className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                  aria-label="Düzenle"
                >
                  <Edit size={16} />
                </button>
                <button
                  type="button"
                  onClick={() => handleDelete(a.id, a.name)}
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

      <Modal isOpen={isModalOpen} onClose={handleCloseModal} title={editingId ? 'Özellik Düzenle' : 'Yeni Özellik'}>
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="field-label">Özellik Adı</label>
            <input
              required
              placeholder="Renk, Beden, İşlemci..."
              className="field-input"
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
            />
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={formData.isActive}
              onChange={(e) => setFormData({ ...formData, isActive: e.target.checked })}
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
