// src/pages/StockMovements.tsx
import React, { useState, useEffect } from 'react';
import { useStockMovements, useCreateStockMovement } from '../hooks/useStockMovements';
import { useProducts } from '../hooks/useProducts';
import { useCustomers } from '../hooks/useCustomers';
import { useCustomerPrices } from '../hooks/useCustomerPrices';
import { Plus, ArrowUpRight, ArrowDownLeft, Calendar } from 'lucide-react';
import { getErrorMessage } from '../services/api';
import { Modal } from '../components/Modal';
import { StockMovementType } from '../types';

export const StockMovements = () => {
  const { data: movements, isLoading, isError } = useStockMovements();
  const { data: products } = useProducts();
  const { data: customers } = useCustomers();
  const { data: customerPrices } = useCustomerPrices();
  const createMutation = useCreateStockMovement();

  const [isModalOpen, setIsModalOpen] = useState(false);

  // Form State'i
  const [formData, setFormData] = useState({
    mainProductId: '', // Çatı ürün seçimi için
    productId: '',     // Asıl işlem görecek varyant veya düz ürün ID'si
    customerId: '',
    type: StockMovementType.Entry,
    quantity: 1,
    unitPrice: 0,
    description: ''
  });

  // Seçilen ana ürünün varyantları var mı diye kontrol et
  const selectedMainProduct = products?.find(p => p.id === formData.mainProductId);
  const hasVariants = selectedMainProduct?.variants && selectedMainProduct.variants.length > 0;

  const getSelectedProduct = () => {
    if (!selectedMainProduct) return null;
    if (hasVariants) {
      if (!formData.productId) return null;
      return selectedMainProduct.variants.find(v => v.id === formData.productId) ?? null;
    }
    return selectedMainProduct;
  };

  const selectedProduct = getSelectedProduct();
  const finalProductId = hasVariants ? formData.productId : formData.mainProductId;

  const specialPriceEntry = formData.customerId && finalProductId
    ? customerPrices?.find(p => p.customerId === formData.customerId && p.productId === finalProductId)
    : undefined;

  // Cari veya ürün değiştiğinde birim fiyatı otomatik doldur (özel fiyat varsa öncelikli)
  useEffect(() => {
    if (!selectedProduct) return;

    let price = selectedProduct.price;
    if (specialPriceEntry) {
      price = specialPriceEntry.specialPrice;
    }

    setFormData(prev => ({ ...prev, unitPrice: price }));
  }, [formData.mainProductId, formData.productId, formData.customerId, selectedProduct?.id, specialPriceEntry?.specialPrice]);

  const handleCloseModal = () => {
    setIsModalOpen(false);
    setFormData({ mainProductId: '', productId: '', customerId: '', type: StockMovementType.Entry, quantity: 1, unitPrice: 0, description: '' });
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    
    // Eğer varyantlı bir ürünse ve alt varyant seçilmediyse uyar
    if (!finalProductId) return alert("Lütfen işlem yapılacak ürünü/varyantı seçiniz!");

    createMutation.mutate({
      productId: finalProductId,
      customerId: formData.customerId === "" ? null : formData.customerId,
      type: formData.type,
      quantity: formData.quantity,
      unitPrice: formData.unitPrice,
      description: formData.description
    }, {
      onSuccess: () => handleCloseModal(),
      onError: (err) => {
        alert(getErrorMessage(err, 'Stok hareketi işlenirken bir hata oluştu! Stok yetersiz olabilir.'));
      }
    });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Stok hareketleri yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">Depo Hareketleri (Fatura / İrsaliye)</h1>
        <button 
          onClick={() => setIsModalOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
        >
          <Plus size={20} /> Stok Hareketi İşle
        </button>
      </div>

      {/* HAREKET GEÇMİŞİ TABLOSU */}
      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Tarih</th>
              <th className="p-4 font-semibold">İşlem Türü</th>
              <th className="p-4 font-semibold">Ürün / Varyant</th>
              <th className="p-4 font-semibold">Cari (Müşteri/Tedarikçi)</th>
              <th className="p-4 font-semibold">Miktar</th>
              <th className="p-4 font-semibold">Birim Fiyat</th>
              <th className="p-4 font-semibold">Toplam Tutar</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {movements?.length === 0 ? (
              <tr><td colSpan={7} className="p-8 text-center text-slate-500">Henüz bir stok hareketi kaydedilmemiş.</td></tr>
            ) : (
              movements?.map((m) => (
                <tr key={m.id} className="hover:bg-slate-50 transition">
                  <td className="p-4 text-slate-500 flex items-center gap-1">
                    <Calendar size={14} /> {new Date(m.createdAt).toLocaleDateString('tr-TR')}
                  </td>
                  <td className="p-4">
                    {m.type === StockMovementType.Entry ? (
                      <span className="bg-green-50 text-green-700 border border-green-100 px-2 py-1 rounded-md text-xs font-semibold flex items-center gap-1 w-max">
                        <ArrowDownLeft size={14} /> Giriş (Alım)
                      </span>
                    ) : (
                      <span className="bg-red-50 text-red-700 border border-red-100 px-2 py-1 rounded-md text-xs font-semibold flex items-center gap-1 w-max">
                        <ArrowUpRight size={14} /> Çıkış (Satış)
                      </span>
                    )}
                  </td>
                  <td className="p-4 font-medium text-slate-900">{m.productName}</td>
                  <td className="p-4">{m.customerName || <span className="text-slate-400 italic">Sayım / Fire</span>}</td>
                  <td className="p-4 font-bold text-slate-700">{m.quantity} Adet</td>
                  <td className="p-4">₺{m.unitPrice.toLocaleString('tr-TR')}</td>
                  <td className="p-4 font-bold text-slate-900">₺{(m.quantity * m.unitPrice).toLocaleString('tr-TR')}</td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {/* YENİ HAREKET EKLEME MODALI */}
      <Modal isOpen={isModalOpen} onClose={handleCloseModal} title="Yeni Stok Hareketi İşle">
        <form onSubmit={handleSubmit} className="space-y-4">
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Hareket Türü</label>
              <select
                className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
                value={formData.type}
                onChange={(e) => setFormData({ ...formData, type: parseInt(e.target.value) })}
              >
                <option value={StockMovementType.Entry}>Depoya Giriş (Mal Alımı / İade)</option>
                <option value={StockMovementType.Issue}>Depodan Çıkış (Ürün Satışı / Sevk)</option>
              </select>
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">İlgili Cari (Opsiyonel)</label>
              <select
                className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
                value={formData.customerId}
                onChange={(e) => setFormData({ ...formData, customerId: e.target.value })}
              >
                <option value="">-- Cari Seçilmedi (Dahili Hareket) --</option>
                {customers?.map(c => (
                  <option key={c.id} value={c.id}>{c.name} ({c.type === 1 ? 'Müşteri' : 'Tedarikçi'})</option>
                ))}
              </select>
            </div>
          </div>

          {/* ÜRÜN SEÇİM ALANI */}
          <div className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Ürün Seçin</label>
              <select
                required
                className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
                value={formData.mainProductId}
                onChange={(e) => setFormData({ ...formData, mainProductId: e.target.value, productId: '' })}
              >
                <option value="">-- Ürün Seç --</option>
                {products?.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
              </select>
            </div>

            {/* 🌟 DİNAMİK ALAN: Eğer seçilen ürünün varyantları varsa bu alt kutu açılır */}
            {hasVariants && (
              <div className="animate-fadeIn">
                <label className="block text-xs font-bold text-blue-700 mb-1">⚠️ Bu Ürünün Varyantları Var. Lütfen Seçenek Belirtin:</label>
                <select
                  required
                  className="w-full border border-blue-300 rounded-lg px-3 py-2 bg-white text-sm"
                  value={formData.productId}
                  onChange={(e) => setFormData({ ...formData, productId: e.target.value })}
                >
                  <option value="">-- Alt Varyant Seçin --</option>
                  {selectedMainProduct?.variants.map(v => {
                    const optionText = v.attributes.map(a => `${a.attributeName}: ${a.value}`).join(', ');
                    return <option key={v.id} value={v.id}>{v.name} ({optionText}) - Stok: {v.currentStock}</option>;
                  })}
                </select>
              </div>
            )}
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Miktar (Adet)</label>
              <input 
                type="number" min="1" required
                className="w-full border border-slate-300 rounded-lg px-3 py-2"
                value={formData.quantity}
                onChange={(e) => setFormData({ ...formData, quantity: parseInt(e.target.value) })}
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Birim İşlem Fiyatı (₺)</label>
              <input 
                type="number" step="0.01" min="0" required
                className="w-full border border-slate-300 rounded-lg px-3 py-2"
                value={formData.unitPrice}
                onChange={(e) => setFormData({ ...formData, unitPrice: parseFloat(e.target.value) })}
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Açıklama / Belge No (Opsiyonel)</label>
            <input 
              type="text" placeholder="Örn: FAT-2026-001 nolu fatura"
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
            />
          </div>

          <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100 mt-6">
            <button type="button" onClick={handleCloseModal} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition">İptal</button>
            <button 
              type="submit" 
              disabled={createMutation.isPending}
              className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg font-medium transition disabled:opacity-50"
            >
              {createMutation.isPending ? 'İşleniyor...' : 'Hareketi Kaydet'}
            </button>
          </div>
        </form>
      </Modal>
    </div>
  );
};