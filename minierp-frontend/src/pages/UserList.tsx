import { useState } from 'react';
import { Plus, Pencil, UserCog } from 'lucide-react';
import { Modal } from '../components/Modal';
import { useCreateUser, useUpdateUser, useUserRoles, useUsers } from '../hooks/useUsers';
import { getErrorMessage } from '../services/api';
import { roleLabels } from '../auth/roles';
import type { TenantUser } from '../types';

const emptyCreate = { fullName: '', email: '', password: '', role: 'Sales' };

export const UserList = () => {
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
      onError: err => alert(getErrorMessage(err, 'Kullanıcı oluşturulamadı.')),
    });
  };

  const handleUpdate = (e: React.FormEvent) => {
    e.preventDefault();
    if (!editing) return;
    updateMutation.mutate(
      { id: editing.id, data: editForm },
      {
        onSuccess: () => setEditing(null),
        onError: err => alert(getErrorMessage(err, 'Kullanıcı güncellenemedi.')),
      }
    );
  };

  if (isLoading) return <div className="text-xl text-slate-600">Kullanıcılar yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Kullanıcılar yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
            <UserCog className="text-blue-600" size={32} />
            Kullanıcılar
          </h1>
          <p className="text-sm text-slate-500 mt-1">
            Aynı firmadaki kullanıcıları ekleyin ve rollerini yönetin.
          </p>
        </div>
        <button
          type="button"
          onClick={() => setCreateOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
        >
          <Plus size={20} /> Kullanıcı Ekle
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Ad Soyad</th>
              <th className="p-4 font-semibold">E-posta</th>
              <th className="p-4 font-semibold">Rol</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold text-right">İşlem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {(users ?? []).length === 0 ? (
              <tr>
                <td colSpan={5} className="p-8 text-center text-slate-500">
                  Henüz kullanıcı yok.
                </td>
              </tr>
            ) : (
              users!.map(u => (
                <tr key={u.id} className="hover:bg-slate-50">
                  <td className="p-4 font-medium text-slate-900">{u.fullName}</td>
                  <td className="p-4">{u.email}</td>
                  <td className="p-4">
                    <span className="inline-flex px-2 py-1 rounded-md text-xs font-semibold bg-blue-50 text-blue-700">
                      {roleLabels[u.role] ?? u.role}
                    </span>
                  </td>
                  <td className="p-4">
                    <span
                      className={`inline-flex px-2 py-1 rounded-md text-xs font-semibold ${
                        u.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'
                      }`}
                    >
                      {u.isActive ? 'Aktif' : 'Pasif'}
                    </span>
                  </td>
                  <td className="p-4 text-right">
                    <button
                      type="button"
                      onClick={() => openEdit(u)}
                      className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg transition"
                      title="Düzenle"
                    >
                      <Pencil size={18} />
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <Modal isOpen={createOpen} onClose={() => setCreateOpen(false)} title="Yeni Kullanıcı">
        <form onSubmit={handleCreate} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Ad Soyad</label>
            <input
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={createForm.fullName}
              onChange={e => setCreateForm({ ...createForm, fullName: e.target.value })}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">E-posta</label>
            <input
              type="email"
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={createForm.email}
              onChange={e => setCreateForm({ ...createForm, email: e.target.value })}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Şifre</label>
            <input
              type="password"
              required
              minLength={6}
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={createForm.password}
              onChange={e => setCreateForm({ ...createForm, password: e.target.value })}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Rol</label>
            <select
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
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
          <div className="pt-2 flex justify-end gap-2">
            <button type="button" onClick={() => setCreateOpen(false)} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
              İptal
            </button>
            <button
              type="submit"
              disabled={createMutation.isPending}
              className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg disabled:opacity-50"
            >
              Kaydet
            </button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={!!editing} onClose={() => setEditing(null)} title="Kullanıcıyı Düzenle">
        <form onSubmit={handleUpdate} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Ad Soyad</label>
            <input
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={editForm.fullName}
              onChange={e => setEditForm({ ...editForm, fullName: e.target.value })}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Rol</label>
            <select
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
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
              checked={editForm.isActive}
              onChange={e => setEditForm({ ...editForm, isActive: e.target.checked })}
            />
            Aktif
          </label>
          <p className="text-xs text-slate-500">E-posta değiştirilemez. Pasif kullanıcı giriş yapamaz.</p>
          <div className="pt-2 flex justify-end gap-2">
            <button type="button" onClick={() => setEditing(null)} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
              İptal
            </button>
            <button
              type="submit"
              disabled={updateMutation.isPending}
              className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg disabled:opacity-50"
            >
              Güncelle
            </button>
          </div>
        </form>
      </Modal>
    </div>
  );
};
