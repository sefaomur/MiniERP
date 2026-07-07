// src/pages/CustomerList.tsx
import { useState } from 'react';
import { useCustomers, useCreateCustomer, useDeleteCustomer } from '../hooks/useCustomers';
import { Plus, Trash2, Edit, Building2, User } from 'lucide-react';
import { Modal } from '../components/Modal';

export const CustomerList = () => {
  const { data: customers, isLoading, isError } = useCustomers();
  const deleteMutation = useDeleteCustomer();
  const createMutation = useCreateCustomer();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [formData, setFormData] = useState({
    name: '',
    taxNumber: '',
    phone: '',
    email: '',
    type: 1 // Varsayılan: Müşteri
  });

  const handleDelete = (id: string, name: string) => {
    if (window.confirm(`${name} adlı cariyi silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id);
    }
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    createMutation.mutate(formData, {
      onSuccess: () => {
        setIsModalOpen(false);
        setFormData({ name: '', taxNumber: '', phone: '', email: '', type: 1 });
      }
    });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Cariler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Cariler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">Cari Yönetimi</h1>
        <button 
          onClick={() => setIsModalOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
        >
          <Plus size={20} />
          Yeni Cari Ekle
        </button>
      </div>

      {/* Cari Tablosu */}
      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Tip</th>
              <th className="p-4 font-semibold">Cari Adı / Ünvan</th>
              <th className="p-4 font-semibold">Telefon</th>
              <th className="p-4 font-semibold">E-Posta</th>
              <th className="p-4 font-semibold">Vergi No</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {customers?.length === 0 ? (
              <tr><td colSpan={6} className="p-8 text-center text-slate-500">Sistemde kayıtlı cari bulunmuyor.</td></tr>
            ) : (
              customers?.map((customer) => (
                <tr key={customer.id} className="hover:bg-slate-50 transition">
                  <td className="p-4">
                    {customer.type === 1 ? (
                      <span className="flex items-center gap-1 text-blue-600 bg-blue-50 px-2 py-1 rounded-md text-xs font-medium w-max">
                        <User size={14} /> Müşteri
                      </span>
                    ) : (
                      <span className="flex items-center gap-1 text-purple-600 bg-purple-50 px-2 py-1 rounded-md text-xs font-medium w-max">
                        <Building2 size={14} /> Tedarikçi
                      </span>
                    )}
                  </td>
                  <td className="p-4 font-medium text-slate-900">{customer.name}</td>
                  <td className="p-4">{customer.phone || '-'}</td>
                  <td className="p-4">{customer.email || '-'}</td>
                  <td className="p-4 text-slate-500">{customer.taxNumber || '-'}</td>
                  <td className="p-4 flex justify-end gap-2">
                    <button className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg transition"><Edit size={18} /></button>
                    <button onClick={() => handleDelete(customer.id, customer.name)} className="p-2 text-red-600 hover:bg-red-50 rounded-lg transition"><Trash2 size={18} /></button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {/* Cari Ekleme Modalı */}
      <Modal isOpen={isModalOpen} onClose={() => setIsModalOpen(false)} title="Yeni Cari Ekle">
        <form onSubmit={handleSubmit} className="space-y-4">
          
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Cari Tipi</label>
            <div className="flex gap-4">
              <label className="flex items-center gap-2 cursor-pointer">
                <input 
                  type="radio" 
                  checked={formData.type === 1} 
                  onChange={() => setFormData({...formData, type: 1})} 
                /> Müşteri
              </label>
              <label className="flex items-center gap-2 cursor-pointer">
                <input 
                  type="radio" 
                  checked={formData.type === 2} 
                  onChange={() => setFormData({...formData, type: 2})} 
                /> Tedarikçi
              </label>
            </div>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Cari Adı / Ünvan</label>
            <input 
              type="text" required
              className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
              value={formData.name}
              onChange={(e) => setFormData({...formData, name: e.target.value})}
            />
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Telefon</label>
              <input 
                type="text"
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.phone}
                onChange={(e) => setFormData({...formData, phone: e.target.value})}
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">E-Posta</label>
              <input 
                type="email"
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.email}
                onChange={(e) => setFormData({...formData, email: e.target.value})}
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Vergi Numarası / TCKN</label>
            <input 
              type="text"
              className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
              value={formData.taxNumber}
              onChange={(e) => setFormData({...formData, taxNumber: e.target.value})}
            />
          </div>

          <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100 mt-6">
            <button type="button" onClick={() => setIsModalOpen(false)} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition">
              İptal
            </button>
            <button type="submit" disabled={createMutation.isPending} className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg transition disabled:opacity-50">
              {createMutation.isPending ? 'Kaydediliyor...' : 'Kaydet'}
            </button>
          </div>
        </form>
      </Modal>

    </div>
  );
};