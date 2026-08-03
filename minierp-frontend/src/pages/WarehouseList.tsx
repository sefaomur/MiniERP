import { useState } from 'react';
import { Plus, Pencil } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useCreateWarehouse, useUpdateWarehouse, useWarehouses } from '../hooks/useWarehouses';
import { useToast } from '../components/feedback';
import { can } from '../auth/permissions';
import { WarehouseKind, type Warehouse } from '../types';

const kindLabel = (k: WarehouseKind) => {
  switch (k) {
    case WarehouseKind.Storage: return 'Depolama';
    case WarehouseKind.Wip: return 'WIP';
    case WarehouseKind.Quarantine: return 'Karantina';
    default: return '-';
  }
};

export const WarehouseList = () => {
  const toast = useToast();
  const canWrite = can('warehouseWrite');
  const { data: warehouses, isLoading, isError } = useWarehouses();
  const createMutation = useCreateWarehouse();
  const updateMutation = useUpdateWarehouse();
  const [createOpen, setCreateOpen] = useState(false);
  const [editing, setEditing] = useState<Warehouse | null>(null);
  const [form, setForm] = useState({
    code: '',
    name: '',
    kind: WarehouseKind.Storage,
    isDefault: false,
    isActive: true,
  });

  const openCreate = () => {
    setForm({ code: '', name: '', kind: WarehouseKind.Storage, isDefault: false, isActive: true });
    setCreateOpen(true);
  };

  const openEdit = (w: Warehouse) => {
    setEditing(w);
    setForm({
      code: w.code,
      name: w.name,
      kind: w.kind ?? WarehouseKind.Storage,
      isDefault: w.isDefault,
      isActive: w.isActive,
    });
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Depolar"
        description="Stok lokasyonlarını yönetin. Varsayılan depo onay ve üretimde kullanılır."
        actions={
          canWrite ? (
            <button type="button" onClick={openCreate} className="btn-primary">
              <Plus size={18} /> Depo Ekle
            </button>
          ) : undefined
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Depolar yüklenirken hata oluştu."
        emptyText="Henüz depo eklenmemiş."
        searchPlaceholder="Depo ara…"
        rows={warehouses ?? []}
        rowKey={w => w.id}
        columns={[
          {
            id: 'code',
            header: 'Kod',
            searchValue: w => w.code,
            cell: w => <span className="font-mono font-medium text-slate-900">{w.code}</span>,
          },
          {
            id: 'name',
            header: 'Ad',
            searchValue: w => w.name,
            cell: w => w.name,
          },
          {
            id: 'kind',
            header: 'Tür',
            cell: w => kindLabel(w.kind),
          },
          {
            id: 'isDefault',
            header: 'Varsayılan',
            cell: w => (w.isDefault ? <StatusBadge tone="blue">Evet</StatusBadge> : '—'),
          },
          {
            id: 'status',
            header: 'Durum',
            cell: w => (
              <StatusBadge tone={w.isActive ? 'emerald' : 'slate'}>
                {w.isActive ? 'Aktif' : 'Pasif'}
              </StatusBadge>
            ),
          },
          ...(canWrite
            ? [
                {
                  id: 'actions',
                  header: 'İşlem',
                  className: 'text-right',
                  cell: (w: Warehouse) => (
                    <div className="flex justify-end">
                      <button
                        type="button"
                        onClick={() => openEdit(w)}
                        className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                        aria-label="Düzenle"
                      >
                        <Pencil size={16} />
                      </button>
                    </div>
                  ),
                },
              ]
            : []),
        ]}
      />

      <Modal isOpen={createOpen} onClose={() => setCreateOpen(false)} title="Yeni Depo">
        <form
          className="space-y-4"
          onSubmit={e => {
            e.preventDefault();
            createMutation.mutate(
              { code: form.code, name: form.name, kind: form.kind, isDefault: form.isDefault },
              {
                onSuccess: () => setCreateOpen(false),
                onError: err => toast.apiError(err, 'Depo oluşturulamadı.'),
              }
            );
          }}
        >
          <div>
            <label className="field-label">Kod</label>
            <input required className="field-input" value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} />
          </div>
          <div>
            <label className="field-label">Ad</label>
            <input required className="field-input" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} />
          </div>
          <div>
            <label className="field-label">Tür</label>
            <select
              className="field-input"
              value={form.kind}
              onChange={e => setForm({ ...form, kind: Number(e.target.value) as WarehouseKind })}
            >
              <option value={WarehouseKind.Storage}>Depolama</option>
              <option value={WarehouseKind.Wip}>WIP</option>
              <option value={WarehouseKind.Quarantine}>Karantina</option>
            </select>
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={form.isDefault}
              onChange={e => setForm({ ...form, isDefault: e.target.checked })}
            />
            Varsayılan depo
          </label>
          <ModalFormFooter
            onCancel={() => setCreateOpen(false)}
            submitLabel="Kaydet"
            isSubmitting={createMutation.isPending}
          />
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
                onError: err => toast.apiError(err, 'Depo güncellenemedi.'),
              }
            );
          }}
        >
          <div>
            <label className="field-label">Kod</label>
            <input required className="field-input" value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} />
          </div>
          <div>
            <label className="field-label">Ad</label>
            <input required className="field-input" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} />
          </div>
          <div>
            <label className="field-label">Tür</label>
            <select
              className="field-input"
              value={form.kind}
              onChange={e => setForm({ ...form, kind: Number(e.target.value) as WarehouseKind })}
            >
              <option value={WarehouseKind.Storage}>Depolama</option>
              <option value={WarehouseKind.Wip}>WIP</option>
              <option value={WarehouseKind.Quarantine}>Karantina</option>
            </select>
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={form.isDefault}
              onChange={e => setForm({ ...form, isDefault: e.target.checked })}
            />
            Varsayılan
          </label>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={form.isActive}
              onChange={e => setForm({ ...form, isActive: e.target.checked })}
            />
            Aktif
          </label>
          <ModalFormFooter
            onCancel={() => setEditing(null)}
            submitLabel="Güncelle"
            isSubmitting={updateMutation.isPending}
          />
        </form>
      </Modal>
    </div>
  );
};
