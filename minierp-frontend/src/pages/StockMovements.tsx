// src/pages/StockMovements.tsx
import { useState } from 'react';
import { useProducts } from '../hooks/useProducts';
import { useCreateStockMovement } from '../hooks/useStockMovements';
import { MovementType } from '../types';
import { ArrowDownRight, ArrowUpRight, CheckCircle2, AlertCircle } from 'lucide-react';

export const StockMovements = () => {
  // Ürünleri açılır liste (dropdown) için çekiyoruz
  const { data: products, isLoading } = useProducts();
  const createMovement = useCreateStockMovement();

  // Bildirim mesajları için state
  const [notification, setNotification] = useState<{ type: 'success' | 'error', message: string } | null>(null);

  // Form verileri
  const [formData, setFormData] = useState({
    productId: '',
    type: MovementType.In,
    quantity: 1,
    description: ''
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setNotification(null); // Eski bildirimi temizle

    if (!formData.productId) {
      setNotification({ type: 'error', message: 'Lütfen bir ürün seçin.' });
      return;
    }

    createMovement.mutate(formData, {
      onSuccess: () => {
        setNotification({ type: 'success', message: 'Stok hareketi başarıyla işlendi!' });
        // Formu sıfırla (seçili ürünü tutabiliriz ama miktarı 1 yapalım)
        setFormData({ ...formData, quantity: 1, description: '' });
      },
      onError: (error: any) => {
        // Backend'den (C#) fırlattığımız "Yetersiz stok!" hatasını yakalıyoruz
        const errorMessage = error.response?.data?.message || 'İşlem sırasında bir hata oluştu.';
        setNotification({ type: 'error', message: errorMessage });
      }
    });
  };

  return (
    <div className="max-w-3xl mx-auto space-y-6">
      <h1 className="text-3xl font-bold text-slate-800">Stok Hareketi İşlemleri</h1>

      <div className="bg-white p-8 rounded-xl shadow-sm border border-slate-200">
        
        {/* Bildirim Ekranı */}
        {notification && (
          <div className={`p-4 mb-6 rounded-lg flex items-center gap-3 ${notification.type === 'success' ? 'bg-green-50 text-green-700 border border-green-200' : 'bg-red-50 text-red-700 border border-red-200'}`}>
            {notification.type === 'success' ? <CheckCircle2 size={20} /> : <AlertCircle size={20} />}
            <span className="font-medium">{notification.message}</span>
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-6">
          
          {/* Ürün Seçimi */}
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-2">İşlem Yapılacak Ürün</label>
            <select
              className="w-full border border-slate-300 rounded-lg px-4 py-3 focus:outline-none focus:ring-2 focus:ring-blue-500 bg-white"
              value={formData.productId}
              onChange={(e) => setFormData({ ...formData, productId: e.target.value })}
              disabled={isLoading}
            >
              <option value="">-- Ürün Seçiniz --</option>
              {products?.map(p => (
                <option key={p.id} value={p.id}>
                  {p.sku} - {p.name} (Mevcut Stok: {p.currentStock})
                </option>
              ))}
            </select>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            {/* İşlem Yönü (Radyo Butonları) */}
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-2">Hareket Yönü</label>
              <div className="flex gap-4">
                <label className={`flex-1 flex items-center justify-center gap-2 p-3 border rounded-lg cursor-pointer transition ${formData.type === MovementType.In ? 'bg-green-50 border-green-500 text-green-700 font-medium' : 'border-slate-200 text-slate-600 hover:bg-slate-50'}`}>
                  <input 
                    type="radio" className="hidden" 
                    checked={formData.type === MovementType.In} 
                    onChange={() => setFormData({ ...formData, type: MovementType.In })} 
                  />
                  <ArrowDownRight size={18} />
                  Stok Girişi (+ Artır)
                </label>
                
                <label className={`flex-1 flex items-center justify-center gap-2 p-3 border rounded-lg cursor-pointer transition ${formData.type === MovementType.Out ? 'bg-red-50 border-red-500 text-red-700 font-medium' : 'border-slate-200 text-slate-600 hover:bg-slate-50'}`}>
                  <input 
                    type="radio" className="hidden" 
                    checked={formData.type === MovementType.Out} 
                    onChange={() => setFormData({ ...formData, type: MovementType.Out })} 
                  />
                  <ArrowUpRight size={18} />
                  Stok Çıkışı (- Düş)
                </label>
              </div>
            </div>

            {/* Miktar */}
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-2">Miktar</label>
              <input 
                type="number" min="1" required
                className="w-full border border-slate-300 rounded-lg px-4 py-3 focus:outline-none focus:ring-2 focus:ring-blue-500 text-lg font-semibold"
                value={formData.quantity}
                onChange={(e) => setFormData({ ...formData, quantity: parseInt(e.target.value) || 1 })}
              />
            </div>
          </div>

          {/* Açıklama */}
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-2">Açıklama (Opsiyonel)</label>
            <input 
              type="text" placeholder="Fatura no, irsaliye no veya işlem detayı..."
              className="w-full border border-slate-300 rounded-lg px-4 py-3 focus:outline-none focus:ring-2 focus:ring-blue-500"
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
            />
          </div>

          <button 
            type="submit" 
            disabled={createMovement.isPending}
            className="w-full bg-slate-900 hover:bg-slate-800 text-white font-medium py-3 rounded-lg transition disabled:opacity-50"
          >
            {createMovement.isPending ? 'İşleniyor...' : 'Stok Hareketini Kaydet'}
          </button>
        </form>

      </div>
    </div>
  );
};