// src/pages/ProductList.tsx
import { useState } from 'react';
import { useProducts, useDeleteProduct, useCreateProduct } from '../hooks/useProducts';
import { Plus, Trash2, Edit } from 'lucide-react';
import { Modal } from '../components/Modal';

export const ProductList = () => {
  const { data: products, isLoading, isError } = useProducts();
  const deleteMutation = useDeleteProduct();
  const createMutation = useCreateProduct();

  // Modalın açık/kapalı durumunu tutan state
  const [isModalOpen, setIsModalOpen] = useState(false);

  // Form verilerini tutan state
  const [formData, setFormData] = useState({
    name: '',
    sku: '',
    category: '',
    price: 0,
    criticalStockLevel: 0
  });

  const handleDelete = (id: string, name: string) => {
    if (window.confirm(`${name} adlı ürünü silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id);
    }
  };

  // Form gönderildiğinde çalışacak fonksiyon
  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault(); // Sayfanın yenilenmesini engeller
    
    // Mutation'ı tetikleyip backend'e veriyi yolluyoruz
    createMutation.mutate(formData, {
      onSuccess: () => {
        // İşlem başarılı olursa modalı kapat ve formu sıfırla
        setIsModalOpen(false);
        setFormData({ name: '', sku: '', category: '', price: 0, criticalStockLevel: 0 });
      }
    });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Ürünler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Ürünler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">Stok Yönetimi</h1>
        <button 
          onClick={() => setIsModalOpen(true)} // Tıklanınca modalı açar
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
        >
          <Plus size={20} />
          Yeni Ürün Ekle
        </button>
      </div>

      {/* Veri Tablosu */}
      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">SKU</th>
              <th className="p-4 font-semibold">Ürün Adı</th>
              <th className="p-4 font-semibold">Kategori</th>
              <th className="p-4 font-semibold">Fiyat</th>
              <th className="p-4 font-semibold">Mevcut Stok</th>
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
                  <td className="p-4"><span className="bg-slate-100 text-slate-700 px-2 py-1 rounded-md text-xs">{product.category}</span></td>
                  <td className="p-4 font-medium text-green-600">₺{product.price.toLocaleString('tr-TR')}</td>
                  <td className="p-4">
                    <span className={`font-bold ${product.currentStock <= product.criticalStockLevel ? 'text-red-500' : 'text-slate-700'}`}>
                      {product.currentStock}
                    </span>
                  </td>
                  <td className="p-4 flex justify-end gap-2">
                    <button className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg transition"><Edit size={18} /></button>
                    <button onClick={() => handleDelete(product.id, product.name)} className="p-2 text-red-600 hover:bg-red-50 rounded-lg transition"><Trash2 size={18} /></button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {/* Ürün Ekleme Modalı ve Formu */}
      <Modal 
        isOpen={isModalOpen} 
        onClose={() => setIsModalOpen(false)} 
        title="Yeni Ürün Ekle"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Ürün Adı</label>
            <input 
              type="text" required
              className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-transparent"
              value={formData.name}
              onChange={(e) => setFormData({...formData, name: e.target.value})}
            />
          </div>
          
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Stok Kodu (SKU)</label>
              <input 
                type="text" required
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.sku}
                onChange={(e) => setFormData({...formData, sku: e.target.value})}
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Kategori</label>
              <input 
                type="text" required
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.category}
                onChange={(e) => setFormData({...formData, category: e.target.value})}
              />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Fiyat (₺)</label>
              <input 
                type="number" step="0.01" min="0.1" required
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.price}
                onChange={(e) => setFormData({...formData, price: parseFloat(e.target.value)})}
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Kritik Stok Seviyesi</label>
              <input 
                type="number" min="0" required
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.criticalStockLevel}
                onChange={(e) => setFormData({...formData, criticalStockLevel: parseInt(e.target.value)})}
              />
            </div>
          </div>

          <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100 mt-6">
            <button 
              type="button" 
              onClick={() => setIsModalOpen(false)}
              className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition"
            >
              İptal
            </button>
            <button 
              type="submit" 
              disabled={createMutation.isPending} // İstek atılırken butonu dondurur
              className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg transition disabled:opacity-50 flex items-center justify-center"
            >
              {createMutation.isPending ? 'Kaydediliyor...' : 'Kaydet'}
            </button>
          </div>
        </form>
      </Modal>

    </div>
  );
};