import { useState } from 'react';
import { Plus, Trash2, Edit } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useToast, useConfirm } from '../components/feedback';
import type { WorkCenter } from '../types';
import {
  useWorkCenters,
  useCreateWorkCenter,
  useUpdateWorkCenter,
  useDeleteWorkCenter,
} from '../hooks/useWorkCenters';

export const WorkCenterList = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const { data: workCenters, isLoading, isError } = useWorkCenters();
  const createMutation = useCreateWorkCenter();
  const updateMutation = useUpdateWorkCenter();
  const deleteMutation = useDeleteWorkCenter();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [formData, setFormData] = useState({
    code: '',
    name: '',
    capacityPerHour: '' as string,
    isActive: true,
  });

  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingId(null);
    setFormData({ code: '', name: '', capacityPerHour: '', isActive: true });
  };

  const handleEdit = (wc: WorkCenter) => {
    setEditingId(wc.id);
    setFormData({
      code: wc.code,
      name: wc.name,
      capacityPerHour: wc.capacityPerHour != null ? String(wc.capacityPerHour) : '',
      isActive: wc.isActive,
    });
    setIsModalOpen(true);
  };

  const capacityValue = () => {
    if (formData.capacityPerHour.trim() === '') return null;
    const n = Number(formData.capacityPerHour);
    return Number.isFinite(n) ? n : null;
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const onError = (err: unknown) => toast.apiError(err);
    const capacityPerHour = capacityValue();

    if (editingId) {
      updateMutation.mutate(
        {
          id: editingId,
          data: {
            code: formData.code,
            name: formData.name,
            isActive: formData.isActive,
            capacityPerHour,
          },
        },
        { onSuccess: () => handleCloseModal(), onError }
      );
    } else {
      createMutation.mutate(
        {
          code: formData.code,
          name: formData.name,
          capacityPerHour,
        },
        { onSuccess: () => handleCloseModal(), onError }
      );
    }
  };

  const handleDelete = async (id: string, name: string) => {
    const ok = await confirm({
      title: 'İş merkezini sil',
      message: `"${name}" iş merkezini silmek istediğinize emin misiniz?`,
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
        title="İş Merkezleri"
        description="Üretim operasyonlarının atandığı iş istasyonları ve kapasite tanımları."
        actions={
          <button type="button" onClick={() => setIsModalOpen(true)} className="btn-primary">
            <Plus size={18} /> Yeni İş Merkezi
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="İş merkezleri yüklenirken hata oluştu."
        emptyText="Henüz iş merkezi tanımı eklenmemiş."
        searchPlaceholder="İş merkezi ara…"
        rows={workCenters ?? []}
        rowKey={wc => wc.id}
        columns={[
          {
            id: 'code',
            header: 'Kod',
            searchValue: wc => wc.code,
            cell: wc => <span className="font-mono font-medium text-slate-900">{wc.code}</span>,
          },
          {
            id: 'name',
            header: 'Ad',
            searchValue: wc => wc.name,
            cell: wc => <span className="font-medium text-slate-900">{wc.name}</span>,
          },
          {
            id: 'capacity',
            header: 'Kapasite / sa',
            cell: wc => (wc.capacityPerHour != null ? wc.capacityPerHour : '—'),
          },
          {
            id: 'status',
            header: 'Durum',
            cell: wc => (
              <StatusBadge tone={wc.isActive ? 'emerald' : 'slate'}>
                {wc.isActive ? 'Aktif' : 'Pasif'}
              </StatusBadge>
            ),
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: wc => (
              <div className="flex justify-end gap-1">
                <button
                  type="button"
                  onClick={() => handleEdit(wc)}
                  className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                  aria-label="Düzenle"
                >
                  <Edit size={16} />
                </button>
                <button
                  type="button"
                  onClick={() => handleDelete(wc.id, wc.name)}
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
        title={editingId ? 'İş Merkezi Düzenle' : 'Yeni İş Merkezi'}
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="field-label">Kod</label>
            <input
              required
              placeholder="WC-01"
              className="field-input"
              value={formData.code}
              onChange={e => setFormData({ ...formData, code: e.target.value })}
            />
          </div>
          <div>
            <label className="field-label">Ad</label>
            <input
              required
              placeholder="Montaj Hattı"
              className="field-input"
              value={formData.name}
              onChange={e => setFormData({ ...formData, name: e.target.value })}
            />
          </div>
          <div>
            <label className="field-label">Kapasite / saat (opsiyonel)</label>
            <input
              type="number"
              min={0}
              step="any"
              className="field-input"
              value={formData.capacityPerHour}
              onChange={e => setFormData({ ...formData, capacityPerHour: e.target.value })}
            />
          </div>
          {editingId && (
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
                checked={formData.isActive}
                onChange={e => setFormData({ ...formData, isActive: e.target.checked })}
              />
              Aktif
            </label>
          )}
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
