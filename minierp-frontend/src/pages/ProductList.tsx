// src/pages/ProductList.tsx
import { useState } from 'react';
import { useProducts, useDeleteProduct, useCreateProduct, useUpdateProduct } from '../hooks/useProducts';
import { useCategories } from '../hooks/useCategories';
import { useProductAttributes } from '../hooks/useProductAttributes'; // 🌟 YENİ EKLENDİ
import { Plus, Trash2, Edit } from 'lucide-react';
import { Modal } from '../components/Modal';
import type { Product, ProductAttributeValueDto } from '../types';

export const ProductList = () => {
  const { data: products, isLoading, isError } = useProducts();
  const { data: categories } = useCategories();
  const { data: availableAttributes } = useProductAttributes(); // 🌟 ÖZELLİKLERİ ÇEKİYORUZ

  const deleteMutation = useDeleteProduct();
  const createMutation = useCreateProduct();
  const updateMutation = useUpdateProduct();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);

  const [formData, setFormData] = useState({
    name: '',
    sku: '',
    categoryId: '',
    price: 0,
    criticalStockLevel: 0,
    attributes: [] as ProductAttributeValueDto[] // 🌟 YENİ: Boş özellik listesi
  });

  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingId(null);
    setFormData({ name: '', sku: '', categoryId: '', price: 0, criticalStockLevel: 0, attributes: [] });
  };

  const handleDelete = (id: string, name: string) => {
    if (window.confirm(`${name} adlı ürünü silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id);
    }
  };

  const handleEdit = (product: Product) => {
    setEditingId(product.id);
    setFormData({
      name: product.name,
      sku: product.sku,
      categoryId: product.categoryId,
      price: product.price,
      criticalStockLevel: product.criticalStockLevel,
      attributes: product.attributes || [] // 🌟 Düzenlerken eski özellikleri doldur
    });
    setIsModalOpen(true);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!formData.categoryId) return alert("Lütfen bir kategori seçiniz!");
    
    // Boş girilmiş özellik satırları varsa temizle
    const cleanedAttributes = formData.attributes.filter(a => a.attributeId !== '' && a.value.trim() !== '');
    const dataToSend = { ...formData, attributes: cleanedAttributes };

    if (editingId) {
      updateMutation.mutate({ id: editingId, data: dataToSend }, { onSuccess: () => handleCloseModal() });
    } else {
      createMutation.mutate(dataToSend, { onSuccess: () => handleCloseModal() });
    }
  };

  // 🌟 DİNAMİK ÖZELLİK EKLEME FONKSİYONLARI
  const addAttributeRow = () => {
    setFormData({
      ...formData,
      attributes: [...formData.attributes, { attributeId: '', value: '' }]
    });
  };

  const removeAttributeRow = (index: number) => {
    const newAttrs = formData.attributes.filter((_, i) => i !== index);
    setFormData({ ...formData, attributes: newAttrs });
  };

  const handleAttributeChange = (index: number, field: 'attributeId' | 'value', val: string) => {
    const newAttrs = [...formData.attributes];
    newAttrs[index][field] = val;
    setFormData({ ...formData, attributes: newAttrs });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Ürünler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Ürünler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">Stok Yönetimi</h1>
        <button 
          onClick={() => { handleCloseModal(); setIsModalOpen(true); }}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
        >
          <Plus size={20} />
          Yeni Ürün Ekle
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">SKU</th>
              <th className="p-4 font-semibold">Ürün Adı</th>
              <th className="p-4 font-semibold">Kategori</th>
              <th className="p-4 font-semibold">Fiyat</th>
              <th className="p-4 font-semibold">Özellikler</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {products?.length === 0 ? (
              <tr><td colSpan={6} className="p-8 text-center text-slate-500">Sistemde kayıtlı ürün yok.</td></tr>
            ) : (
              products?.map((product) => (
                <tr key={product.id} className="hover:bg-slate-50 transition">
                  <td className="p-4 font-medium text-slate-900">{product.sku}</td>
                  <td className="p-4">{product.name}</td>
                  <td className="p-4"><span className="bg-slate-100 text-slate-700 px-2 py-1 rounded-md text-xs">{product.categoryName}</span></td>
                  <td className="p-4 font-medium text-green-600">₺{product.price.toLocaleString('tr-TR')}</td>
                  {/* 🌟 Tabloda özellikleri özet olarak gösteriyoruz */}
                  <td className="p-4">
                    <div className="flex flex-wrap gap-1">
                      {product.attributes?.map((attr, idx) => (
                        <span key={idx} className="bg-blue-50 text-blue-700 text-[10px] px-2 py-1 rounded border border-blue-100">
                          {attr.attributeName}: {attr.value}
                        </span>
                      ))}
                    </div>
                  </td>
                  <td className="p-4 flex justify-end gap-2">
                    <button onClick={() => handleEdit(product)} className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg transition"><Edit size={18} /></button>
                    <button onClick={() => handleDelete(product.id, product.name)} className="p-2 text-red-600 hover:bg-red-50 rounded-lg transition"><Trash2 size={18} /></button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <Modal isOpen={isModalOpen} onClose={handleCloseModal} title={editingId ? "Ürünü Düzenle" : "Yeni Ürün Ekle"}>
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Ürün Adı</label>
            <input 
              type="text" required
              className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
              value={formData.name}
              onChange={(e) => setFormData({...formData, name: e.target.value})}
            />
          </div>
          
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Stok Kodu (SKU)</label>
              <input type="text" required className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.sku} onChange={(e) => setFormData({...formData, sku: e.target.value})} />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Kategori</label>
              <select required className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500 bg-white"
                value={formData.categoryId} onChange={(e) => setFormData({...formData, categoryId: e.target.value})}>
                <option value="">Kategori Seçin...</option>
                {categories?.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Fiyat (₺)</label>
              <input type="number" step="0.01" min="0.1" required className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.price} onChange={(e) => setFormData({...formData, price: parseFloat(e.target.value)})} />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Kritik Stok Seviyesi</label>
              <input type="number" min="0" required className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.criticalStockLevel} onChange={(e) => setFormData({...formData, criticalStockLevel: parseInt(e.target.value)})} />
            </div>
          </div>

          {/* 🌟 YENİ: DİNAMİK ÖZELLİKLER BÖLÜMÜ */}
          <div className="border-t border-slate-200 pt-4 mt-6">
            <div className="flex justify-between items-center mb-3">
              <label className="block text-sm font-bold text-slate-700">Ürün Özellikleri (Opsiyonel)</label>
              <button 
                type="button" 
                onClick={addAttributeRow}
                className="text-xs bg-blue-50 text-blue-600 hover:bg-blue-100 font-semibold px-2 py-1 rounded transition"
              >
                + Özellik Satırı Ekle
              </button>
            </div>
            
            <div className="space-y-2 max-h-40 overflow-y-auto pr-1">
              {formData.attributes.map((attr, index) => (
                <div key={index} className="flex gap-2">
                  <select
                    required
                    className="flex-1 border border-slate-300 rounded-lg px-2 py-1 text-sm focus:ring-2 focus:ring-blue-500 bg-white"
                    value={attr.attributeId}
                    onChange={(e) => handleAttributeChange(index, 'attributeId', e.target.value)}
                  >
                    <option value="">Özellik Seç...</option>
                    {availableAttributes?.map(a => (
                      <option key={a.id} value={a.id}>{a.name} ({a.version})</option>
                    ))}
                  </select>
                  <input
                    type="text"
                    required
                    placeholder="Değer (Örn: Mavi, XL)"
                    className="flex-1 border border-slate-300 rounded-lg px-2 py-1 text-sm focus:ring-2 focus:ring-blue-500"
                    value={attr.value}
                    onChange={(e) => handleAttributeChange(index, 'value', e.target.value)}
                  />
                  <button 
                    type="button" 
                    onClick={() => removeAttributeRow(index)}
                    className="text-red-500 hover:bg-red-50 p-2 rounded-lg transition"
                  >
                    <Trash2 size={16} />
                  </button>
                </div>
              ))}
              {formData.attributes.length === 0 && (
                <p className="text-xs text-slate-400 italic">Bu ürüne henüz özel bir nitelik eklenmedi.</p>
              )}
            </div>
          </div>

          <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100 mt-6">
            <button type="button" onClick={handleCloseModal} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition">İptal</button>
            <button type="submit" disabled={createMutation.isPending || updateMutation.isPending} className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg transition disabled:opacity-50">
              {editingId ? (updateMutation.isPending ? 'Güncelleniyor...' : 'Güncelle') : (createMutation.isPending ? 'Kaydediliyor...' : 'Kaydet')}
            </button>
          </div>
        </form>
      </Modal>
    </div>
  );
};