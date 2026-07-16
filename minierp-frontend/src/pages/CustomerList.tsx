// src/pages/CustomerList.tsx
import { useState } from 'react';
import { useProducts } from '../hooks/useProducts'; // 🌟 Ürünleri listelemek için
import { useCustomerPrices, useCreateCustomerPrice, useDeleteCustomerPrice } from '../hooks/useCustomerPrices'; // 🌟 Özel fiyatlar için
import { Plus, Trash2, Edit, Building2, User, Tag } from 'lucide-react';
import { Modal } from '../components/Modal';
import type { Customer } from '../types';
import { useCustomers, useCreateCustomer, useDeleteCustomer, useUpdateCustomer } from '../hooks/useCustomers'; // useUpdateCustomer eklendi

export const CustomerList = () => {

  const updateMutation = useUpdateCustomer(); // 🌟 YENİ

  // Hangi müşteriyi düzenlediğimizi tutan state
  const [editingId, setEditingId] = useState<string | null>(null); // 🌟 YENİ

  // Modalı kapatıp formu sıfırlayan yardımcı fonksiyon
  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingId(null);
    setFormData({ name: '', taxNumber: '', phone: '', email: '', type: 1 });
  };

  // 🌟 YENİ: Düzenle butonuna tıklandığında çalışacak fonksiyon
  const handleEdit = (customer: Customer) => {
    setEditingId(customer.id);
    setFormData({
      name: customer.name,
      taxNumber: customer.taxNumber || '',
      phone: customer.phone || '',
      email: customer.email || '',
      type: customer.type
    });
    setIsModalOpen(true);
  };

  // Veri Çekme İşlemleri
  const { data: customers, isLoading, isError } = useCustomers();
  const { data: products } = useProducts();
  const { data: allPrices } = useCustomerPrices();

  // Mutasyon İşlemleri (Ekle/Sil)
  const deleteMutation = useDeleteCustomer();
  const createMutation = useCreateCustomer();
  const createPriceMutation = useCreateCustomerPrice();
  const deletePriceMutation = useDeleteCustomerPrice();

  // Modal ve Form Stateleri
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [formData, setFormData] = useState({ name: '', taxNumber: '', phone: '', email: '', type: 1 });

  // 🌟 ÖZEL FİYAT STATELERİ
  const [isPriceModalOpen, setIsPriceModalOpen] = useState(false);
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [priceFormData, setPriceFormData] = useState({ mainProductId: '', productId: '', specialPrice: 0 });

  const selectedMainProduct = products?.find(p => p.id === priceFormData.mainProductId);
  const hasVariants = !!selectedMainProduct?.variants?.length;

  // 🌟 O an seçili olan müşterinin özel fiyatlarını filtrele
  const currentCustomerPrices = allPrices?.filter(p => p.customerId === selectedCustomer?.id) || [];

  const handleDelete = (id: string, name: string) => {
    if (window.confirm(`${name} adlı cariyi silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id);
    }
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    
    if (editingId) {
      // Düzenleme Modu
      updateMutation.mutate(
        { id: editingId, data: formData }, 
        { onSuccess: () => handleCloseModal() }
      );
    } else {
      // Yeni Ekleme Modu
      createMutation.mutate(formData, {
        onSuccess: () => handleCloseModal()
      });
    }
  };

  // 🌟 ÖZEL FİYAT EKLEME FONKSİYONU
  const handleAddPrice = (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCustomer) return;

    const finalProductId = hasVariants ? priceFormData.productId : priceFormData.mainProductId;
    if (!finalProductId) return alert('Lütfen ürün veya varyant seçiniz!');

    createPriceMutation.mutate(
      { customerId: selectedCustomer.id, productId: finalProductId, specialPrice: priceFormData.specialPrice },
      { onSuccess: () => setPriceFormData({ mainProductId: '', productId: '', specialPrice: 0 }) }
    );
  };

  if (isLoading) return <div className="text-xl text-slate-600">Cariler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Cariler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">Cari Yönetimi</h1>
        <button onClick={() => setIsModalOpen(true)} className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm">
          <Plus size={20} /> Yeni Cari Ekle
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Tip</th>
              <th className="p-4 font-semibold">Cari Adı / Ünvan</th>
              <th className="p-4 font-semibold">Telefon</th>
              <th className="p-4 font-semibold">E-Posta</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {customers?.length === 0 ? (
              <tr><td colSpan={5} className="p-8 text-center text-slate-500">Sistemde kayıtlı cari bulunmuyor.</td></tr>
            ) : (
              customers?.map((customer) => (
                <tr key={customer.id} className="hover:bg-slate-50 transition">
                  <td className="p-4">
                    {customer.type === 1 ? (
                      <span className="flex items-center gap-1 text-blue-600 bg-blue-50 px-2 py-1 rounded-md text-xs font-medium w-max"><User size={14} /> Müşteri</span>
                    ) : (
                      <span className="flex items-center gap-1 text-purple-600 bg-purple-50 px-2 py-1 rounded-md text-xs font-medium w-max"><Building2 size={14} /> Tedarikçi</span>
                    )}
                  </td>
                  <td className="p-4 font-medium text-slate-900">{customer.name}</td>
                  <td className="p-4">{customer.phone || '-'}</td>
                  <td className="p-4">{customer.email || '-'}</td>
                  <td className="p-4 flex justify-end gap-2">

                    {/* 🌟 YENİ: ÖZEL FİYAT BUTONU */}
                    <button
                      onClick={() => { setSelectedCustomer(customer); setIsPriceModalOpen(true); }}
                      title="Özel Fiyatlar"
                      className="p-2 text-green-600 hover:bg-green-50 rounded-lg transition flex items-center gap-1"
                    >
                      <Tag size={18} />
                    </button>

                    <button
                      onClick={() => handleEdit(customer)}
                      className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg transition"
                    >
                      <Edit size={18} />
                    </button>
                    <button onClick={() => handleDelete(customer.id, customer.name)} className="p-2 text-red-600 hover:bg-red-50 rounded-lg transition"><Trash2 size={18} /></button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {/* Mevcut Cari Ekleme Modalı (Aynı Bırakıyoruz) */}
      <Modal
        isOpen={isModalOpen}
        onClose={handleCloseModal}
        title={editingId ? "Cariyi Düzenle" : "Yeni Cari Ekle"}
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          {/* (Cari Formu Kodu Kısaltıldı, Yapı Aynı) */}
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Cari Tipi</label>
            <div className="flex gap-4">
              <label className="flex items-center gap-2 cursor-pointer"><input type="radio" checked={formData.type === 1} onChange={() => setFormData({ ...formData, type: 1 })} /> Müşteri</label>
              <label className="flex items-center gap-2 cursor-pointer"><input type="radio" checked={formData.type === 2} onChange={() => setFormData({ ...formData, type: 2 })} /> Tedarikçi</label>
            </div>
          </div>
          <div><label className="block text-sm font-medium text-slate-700 mb-1">Cari Adı / Ünvan</label><input type="text" required className="w-full border border-slate-300 rounded-lg px-3 py-2" value={formData.name} onChange={(e) => setFormData({ ...formData, name: e.target.value })} /></div>
          <div className="grid grid-cols-2 gap-4">
            <div><label className="block text-sm font-medium text-slate-700 mb-1">Telefon</label><input type="text" className="w-full border border-slate-300 rounded-lg px-3 py-2" value={formData.phone} onChange={(e) => setFormData({ ...formData, phone: e.target.value })} /></div>
            <div><label className="block text-sm font-medium text-slate-700 mb-1">E-Posta</label><input type="email" className="w-full border border-slate-300 rounded-lg px-3 py-2" value={formData.email} onChange={(e) => setFormData({ ...formData, email: e.target.value })} /></div>
          </div>
          <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100 mt-6">
            <button type="button" onClick={handleCloseModal} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition">
              İptal
            </button>
            <button
              type="submit"
              disabled={createMutation.isPending || updateMutation.isPending}
              className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg transition disabled:opacity-50"
            >
              {editingId
                ? (updateMutation.isPending ? 'Güncelleniyor...' : 'Güncelle')
                : (createMutation.isPending ? 'Kaydediliyor...' : 'Kaydet')}
            </button>
          </div>
        </form>
      </Modal>

      {/* 🌟 YENİ: ÖZEL FİYAT YÖNETİMİ MODALI */}
      <Modal
        isOpen={isPriceModalOpen}
        onClose={() => { setIsPriceModalOpen(false); setSelectedCustomer(null); setPriceFormData({ mainProductId: '', productId: '', specialPrice: 0 }); }}
        title={`${selectedCustomer?.name} - Özel Fiyatlar`}
      >
        <div className="space-y-6">
          {/* Fiyat Ekleme Formu */}
          <form onSubmit={handleAddPrice} className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200">
            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1">Ürün Seçin</label>
              <select
                required
                className="w-full border border-slate-300 rounded-lg px-3 py-2 text-sm bg-white"
                value={priceFormData.mainProductId}
                onChange={(e) => setPriceFormData({ ...priceFormData, mainProductId: e.target.value, productId: '' })}
              >
                <option value="">-- Ürün Seç --</option>
                {products?.map(p => (
                  <option key={p.id} value={p.id}>
                    {p.name}{p.variants?.length ? ` (${p.variants.length} varyant)` : ''} — Liste: ₺{p.price.toLocaleString('tr-TR')}
                  </option>
                ))}
              </select>
            </div>

            {hasVariants && (
              <div>
                <label className="block text-xs font-bold text-blue-700 mb-1">Varyant Seçin</label>
                <select
                  required
                  className="w-full border border-blue-300 rounded-lg px-3 py-2 text-sm bg-white"
                  value={priceFormData.productId}
                  onChange={(e) => setPriceFormData({ ...priceFormData, productId: e.target.value })}
                >
                  <option value="">-- Varyant Seç --</option>
                  {selectedMainProduct?.variants.map(v => {
                    const label = v.attributes.map(a => `${a.attributeName}: ${a.value}`).join(', ');
                    return (
                      <option key={v.id} value={v.id}>
                        {v.name}{label ? ` (${label})` : ''} — ₺{v.price.toLocaleString('tr-TR')}
                      </option>
                    );
                  })}
                </select>
              </div>
            )}

            <div className="flex gap-2 items-end">
            <div className="flex-1">
              <label className="block text-xs font-bold text-slate-700 mb-1">Özel Fiyat (₺)</label>
              <input
                type="number" step="0.01" required min="0.1"
                className="w-full border border-slate-300 rounded-lg px-3 py-2 text-sm"
                value={priceFormData.specialPrice}
                onChange={(e) => setPriceFormData({ ...priceFormData, specialPrice: parseFloat(e.target.value) })}
              />
            </div>
            <button
              type="submit"
              disabled={createPriceMutation.isPending}
              className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded-lg font-medium transition disabled:opacity-50"
            >
              Ekle
            </button>
            </div>
          </form>

          {/* Mevcut Özel Fiyatların Listesi */}
          <div>
            <h3 className="text-sm font-bold text-slate-800 mb-3 border-b pb-2">Tanımlı Fiyatlar</h3>
            <div className="max-h-60 overflow-y-auto pr-1 space-y-2">
              {currentCustomerPrices.length === 0 ? (
                <p className="text-sm text-slate-500 italic text-center py-4">Bu müşteriye özel bir fiyat tanımlanmamış.</p>
              ) : (
                currentCustomerPrices.map(price => (
                  <div key={price.id} className="flex justify-between items-center bg-white border border-slate-200 p-3 rounded-lg shadow-sm">
                    <div>
                      <p className="font-semibold text-slate-800 text-sm">{price.productName}</p>
                      <p className="text-xs text-slate-500">Müşteriye Özel:</p>
                    </div>
                    <div className="flex items-center gap-3">
                      <span className="font-bold text-green-600">₺{price.specialPrice.toLocaleString('tr-TR')}</span>
                      <button
                        onClick={() => deletePriceMutation.mutate(price.id)}
                        className="text-red-500 hover:bg-red-50 p-1.5 rounded-lg transition"
                      >
                        <Trash2 size={16} />
                      </button>
                    </div>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      </Modal>
    </div>
  );
};