import { useState } from 'react';
import { Plus, Pencil } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useCreateUser, useUpdateUser, useUserRoles, useUsers } from '../hooks/useUsers';
import { useToast } from '../components/feedback';
import { roleLabels } from '../auth/roles';
import type { TenantUser } from '../types';

const emptyCreate = { fullName: '', email: '', password: '', role: 'Sales' };

export const UserList = () => {
  const toast = useToast();
  const { data: users, isLoading, isError } = useUsers();
  const { data: roles } = useUserRoles();
  const createMutation = useCreateUser();
  const updateMutation = useUpdateUser();

  const [createOpen, setCreateOpen] = useState(false);
  const [editing, setEditing] = useState<TenantUser | null>(null);
  const [createForm, setCreateForm] = useState(emptyCreate);
  const [editForm, setEditForm] = useState({ fullName: '', role: '', isActive: true });

  const openEdit = (u: TenantUser) => {
    setEditing(u);
    setEditForm({ fullName: u.fullName, role: u.role, isActive: u.isActive });
  };

  const handleCreate = (e: React.FormEvent) => {
    e.preventDefault();
    createMutation.mutate(createForm, {
      onSuccess: () => {
        setCreateOpen(false);
        setCreateForm(emptyCreate);
      },
      onError: err => toast.apiError(err, 'Kullanıcı oluşturulamadı.'),
    });
  };

  const handleUpdate = (e: React.FormEvent) => {
    e.preventDefault();
    if (!editing) return;
    updateMutation.mutate(
      { id: editing.id, data: editForm },
      {
        onSuccess: () => setEditing(null),
        onError: err => toast.apiError(err, 'Kullanıcı güncellenemedi.'),
      }
    );
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Kullanıcılar"
        description="Aynı firmadaki kullanıcıları ekleyin ve rollerini yönetin."
        actions={
          <button type="button" onClick={() => setCreateOpen(true)} className="btn-primary">
            <Plus size={18} /> Kullanıcı Ekle
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Kullanıcılar yüklenirken hata oluştu."
        emptyText="Henüz kullanıcı yok."
        searchPlaceholder="Kullanıcı ara…"
        rows={users ?? []}
        rowKey={u => u.id}
        columns={[
          {
            id: 'fullName',
            header: 'Ad Soyad',
            searchValue: u => u.fullName,
            cell: u => <span className="font-medium text-slate-900">{u.fullName}</span>,
          },
          {
            id: 'email',
            header: 'E-posta',
            searchValue: u => u.email,
            cell: u => u.email,
          },
          {
            id: 'role',
            header: 'Rol',
            cell: u => <StatusBadge tone="blue">{roleLabels[u.role] ?? u.role}</StatusBadge>,
          },
          {
            id: 'status',
            header: 'Durum',
            cell: u => (
              <StatusBadge tone={u.isActive ? 'emerald' : 'slate'}>
                {u.isActive ? 'Aktif' : 'Pasif'}
              </StatusBadge>
            ),
          },
          {
            id: 'actions',
            header: 'İşlem',
            className: 'text-right',
            cell: u => (
              <div className="flex justify-end">
                <button
                  type="button"
                  onClick={() => openEdit(u)}
                  className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                  aria-label="Düzenle"
                >
                  <Pencil size={16} />
                </button>
              </div>
            ),
          },
        ]}
      />

      <Modal isOpen={createOpen} onClose={() => setCreateOpen(false)} title="Yeni Kullanıcı">
        <form onSubmit={handleCreate} className="space-y-4">
          <div>
            <label className="field-label">Ad Soyad</label>
            <input
              required
              className="field-input"
              value={createForm.fullName}
              onChange={e => setCreateForm({ ...createForm, fullName: e.target.value })}
            />
          </div>
          <div>
            <label className="field-label">E-posta</label>
            <input
              type="email"
              required
              className="field-input"
              value={createForm.email}
              onChange={e => setCreateForm({ ...createForm, email: e.target.value })}
            />
          </div>
          <div>
            <label className="field-label">Şifre</label>
            <input
              type="password"
              required
              minLength={6}
              className="field-input"
              value={createForm.password}
              onChange={e => setCreateForm({ ...createForm, password: e.target.value })}
            />
          </div>
          <div>
            <label className="field-label">Rol</label>
            <select
              required
              className="field-input bg-white"
              value={createForm.role}
              onChange={e => setCreateForm({ ...createForm, role: e.target.value })}
            >
              {(roles ?? Object.keys(roleLabels)).map(r => (
                <option key={r} value={r}>
                  {roleLabels[r] ?? r}
                </option>
              ))}
            </select>
          </div>
          <ModalFormFooter
            onCancel={() => setCreateOpen(false)}
            submitLabel="Kaydet"
            isSubmitting={createMutation.isPending}
          />
        </form>
      </Modal>

      <Modal isOpen={!!editing} onClose={() => setEditing(null)} title="Kullanıcıyı Düzenle">
        <form onSubmit={handleUpdate} className="space-y-4">
          <div>
            <label className="field-label">Ad Soyad</label>
            <input
              required
              className="field-input"
              value={editForm.fullName}
              onChange={e => setEditForm({ ...editForm, fullName: e.target.value })}
            />
          </div>
          <div>
            <label className="field-label">Rol</label>
            <select
              required
              className="field-input bg-white"
              value={editForm.role}
              onChange={e => setEditForm({ ...editForm, role: e.target.value })}
            >
              {(roles ?? Object.keys(roleLabels)).map(r => (
                <option key={r} value={r}>
                  {roleLabels[r] ?? r}
                </option>
              ))}
            </select>
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={editForm.isActive}
              onChange={e => setEditForm({ ...editForm, isActive: e.target.checked })}
            />
            Aktif
          </label>
          <p className="text-xs text-slate-500">E-posta değiştirilemez. Pasif kullanıcı giriş yapamaz.</p>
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
