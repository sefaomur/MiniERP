import React, { useState } from 'react';
import { Modal } from './Modal';
import { useProducts } from '../hooks/useProducts';
import { useCreateStockMovement } from '../hooks/useStockMovements';
import { useWarehouses } from '../hooks/useWarehouses';
import { getErrorMessage } from '../services/api';
import { StockMovementCategory, StockMovementType } from '../types';
import { ProductInfoCard } from './ProductInfoCard';

interface MovementFormModalProps {
  isOpen: boolean;
  onClose: () => void;
  title: string;
}

export const MovementFormModal = ({ isOpen, onClose, title }: MovementFormModalProps) => {
  const { data: products } = useProducts();
  const { data: warehouses } = useWarehouses();
  const createMutation = useCreateStockMovement();

  const [formData, setFormData] = useState({
    mainProductId: '',
    productId: '',
    warehouseId: '',
    type: StockMovementType.Issue,
    quantity: 1,
    unitPrice: 0,
    description: '',
    lotNumber: '',
    expiryDate: '',
  });

  const resetForm = () =>
    setFormData({
      mainProductId: '',
      productId: '',
      warehouseId: '',
      type: StockMovementType.Issue,
      quantity: 1,
      unitPrice: 0,
      description: '',
      lotNumber: '',
      expiryDate: '',
    });

  const handleClose = () => {
    resetForm();
    onClose();
  };

  const selectedMainProduct = products?.find(p => p.id === formData.mainProductId);
  const hasVariants = !!selectedMainProduct?.variants && selectedMainProduct.variants.length > 0;
  const finalProductId = hasVariants ? formData.productId : formData.mainProductId;

  const selectedProduct = (() => {
    if (!selectedMainProduct) return null;
    if (hasVariants) return selectedMainProduct.variants.find(v => v.id === formData.productId) ?? null;
    return selectedMainProduct;
  })();

  const trackLots = selectedProduct?.trackLots === true;
  const isEntry = formData.type === StockMovementType.Entry;

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();

    if (!finalProductId) return alert('Lütfen işlem yapılacak ürünü/varyantı seçiniz!');

    if (trackLots && isEntry && !formData.lotNumber.trim()) {
      return alert('Parti takibi açık ürünlerde giriş için parti numarası zorunludur.');
    }

    createMutation.mutate(
      {
        productId: finalProductId,
        customerId: null,
        category: StockMovementCategory.Adjustment,
        type: formData.type,
        quantity: formData.quantity,
        unitPrice: formData.unitPrice,
        taxes: [],
        supplierInvoiceNumber: null,
        description: formData.description,
        lotNumber: trackLots ? formData.lotNumber.trim() || null : null,
        expiryDate: trackLots && isEntry && formData.expiryDate ? formData.expiryDate : null,
        warehouseId: formData.warehouseId || null,
      },
      {
        onSuccess: () => handleClose(),
        onError: err => alert(getErrorMessage(err, 'İşlem sırasında bir hata oluştu! Stok yetersiz olabilir.')),
      }
    );
  };

  return (
    <Modal isOpen={isOpen} onClose={handleClose} title={title}>
      <form onSubmit={handleSubmit} className="space-y-4">
        <div>
          <label className="block text-sm font-medium text-slate-700 mb-1">Düzeltme Yönü</label>
          <select
            className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
            value={formData.type}
            onChange={e => setFormData({ ...formData, type: parseInt(e.target.value) })}
          >
            <option value={StockMovementType.Entry}>Stok Fazlası (Girişi Artır)</option>
            <option value={StockMovementType.Issue}>Fire / Kayıp (Stoğu Azalt)</option>
          </select>
        </div>

        <div>
          <label className="block text-sm font-medium text-slate-700 mb-1">Depo</label>
          <select
            className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
            value={formData.warehouseId}
            onChange={e => setFormData({ ...formData, warehouseId: e.target.value })}
          >
            <option value="">Varsayılan depo</option>
            {(warehouses ?? []).filter(w => w.isActive).map(w => (
              <option key={w.id} value={w.id}>
                {w.name}{w.isDefault ? ' (varsayılan)' : ''}
              </option>
            ))}
          </select>
        </div>

        <div className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Ürün</label>
            <select
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
              value={formData.mainProductId}
              onChange={e => setFormData({ ...formData, mainProductId: e.target.value, productId: '' })}
            >
              <option value="">-- Ürün Seç --</option>
              {products?.map(p => (
                <option key={p.id} value={p.id}>
                  {p.name}
                  {p.trackLots ? ' (Parti)' : ''}
                </option>
              ))}
            </select>
          </div>

          {hasVariants && (
            <div>
              <label className="block text-xs font-bold text-blue-700 mb-1">
                Bu ürünün varyantları var. Seçenek belirtin:
              </label>
              <select
                required
                className="w-full border border-blue-300 rounded-lg px-3 py-2 bg-white text-sm"
                value={formData.productId}
                onChange={e => setFormData({ ...formData, productId: e.target.value })}
              >
                <option value="">-- Alt Varyant Seçin --</option>
                {selectedMainProduct?.variants.map(v => {
                  const optionText = v.attributes.map(a => `${a.attributeName}: ${a.value}`).join(', ');
                  return (
                    <option key={v.id} value={v.id}>
                      {v.name} ({optionText}) - Stok: {v.currentStock}
                      {v.trackLots ? ' · Parti' : ''}
                    </option>
                  );
                })}
              </select>
            </div>
          )}

          {selectedProduct && (
            <ProductInfoCard product={selectedProduct} mainProduct={hasVariants ? selectedMainProduct : null} />
          )}
        </div>

        {trackLots && (
          <div className="grid grid-cols-2 gap-4 p-3 rounded-lg border border-amber-200 bg-amber-50/50">
            <div className={isEntry ? '' : 'col-span-2'}>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Parti No {isEntry ? '(zorunlu)' : '(boş = FEFO)'}
              </label>
              <input
                type="text"
                required={isEntry}
                placeholder={isEntry ? 'Örn: LOT-2026-01' : 'Boş bırakırsanız en yakın SKT önce düşer'}
                className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
                value={formData.lotNumber}
                onChange={e => setFormData({ ...formData, lotNumber: e.target.value })}
              />
            </div>
            {isEntry && (
              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">SKT (opsiyonel)</label>
                <input
                  type="date"
                  className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
                  value={formData.expiryDate}
                  onChange={e => setFormData({ ...formData, expiryDate: e.target.value })}
                />
              </div>
            )}
          </div>
        )}

        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Miktar (Adet)</label>
            <input
              type="number"
              min="1"
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.quantity}
              onChange={e => setFormData({ ...formData, quantity: parseInt(e.target.value) })}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Birim Fiyat (₺)</label>
            <input
              type="number"
              step="0.01"
              min="0"
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.unitPrice}
              onChange={e => setFormData({ ...formData, unitPrice: parseFloat(e.target.value) })}
            />
          </div>
        </div>

        <div>
          <label className="block text-sm font-medium text-slate-700 mb-1">Açıklama</label>
          <input
            type="text"
            placeholder="Örn: Sayım farkı"
            className="w-full border border-slate-300 rounded-lg px-3 py-2"
            value={formData.description}
            onChange={e => setFormData({ ...formData, description: e.target.value })}
          />
        </div>

        <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100">
          <button
            type="button"
            onClick={handleClose}
            className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition"
          >
            İptal
          </button>
          <button
            type="submit"
            disabled={createMutation.isPending}
            className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg font-medium transition disabled:opacity-50"
          >
            {createMutation.isPending ? 'İşleniyor...' : 'Kaydet'}
          </button>
        </div>
      </form>
    </Modal>
  );
};
