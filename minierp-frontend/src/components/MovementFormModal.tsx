import React, { useState } from 'react';
import { Modal } from './Modal';
import { ModalFormFooter } from './ModalFormFooter';
import { useProducts } from '../hooks/useProducts';
import { useCreateStockMovement } from '../hooks/useStockMovements';
import { useWarehouses } from '../hooks/useWarehouses';
import { useToast } from './feedback';
import { StockMovementCategory, StockMovementType } from '../types';
import { ProductInfoCard } from './ProductInfoCard';

interface MovementFormModalProps {
  isOpen: boolean;
  onClose: () => void;
  title: string;
}

export const MovementFormModal = ({ isOpen, onClose, title }: MovementFormModalProps) => {
  const toast = useToast();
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

    if (!finalProductId) return toast.error('Lütfen işlem yapılacak ürünü/varyantı seçiniz!');

    if (trackLots && isEntry && !formData.lotNumber.trim()) {
      return toast.error('Parti takibi açık ürünlerde giriş için parti numarası zorunludur.');
    }
    if (trackLots && isEntry && !formData.expiryDate) {
      return toast.error('Parti takibi açık ürünlerde giriş için SKT zorunludur.');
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
        onError: err => toast.apiError(err, 'İşlem sırasında bir hata oluştu! Stok yetersiz olabilir.'),
      }
    );
  };

  return (
    <Modal isOpen={isOpen} onClose={handleClose} title={title}>
      <form onSubmit={handleSubmit} className="space-y-4">
        <div>
          <label className="field-label">Düzeltme Yönü</label>
          <select
            className="field-input"
            value={formData.type}
            onChange={e => setFormData({ ...formData, type: parseInt(e.target.value) })}
          >
            <option value={StockMovementType.Entry}>Stok Fazlası (Girişi Artır)</option>
            <option value={StockMovementType.Issue}>Fire / Kayıp (Stoğu Azalt)</option>
          </select>
        </div>

        <div>
          <label className="field-label">Depo</label>
          <select
            className="field-input"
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
            <label className="field-label">Ürün</label>
            <select
              required
              className="field-input"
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
                className="field-input border-blue-300 text-sm"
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
              <label className="field-label">
                Parti No {isEntry ? '(zorunlu)' : '(boş = FEFO)'}
              </label>
              <input
                type="text"
                required={isEntry}
                placeholder={isEntry ? 'Örn: LOT-2026-01' : 'Boş bırakırsanız en yakın SKT önce düşer'}
                className="field-input"
                value={formData.lotNumber}
                onChange={e => setFormData({ ...formData, lotNumber: e.target.value })}
              />
            </div>
            {isEntry && (
              <div>
                <label className="field-label">SKT *</label>
                <input
                  type="date"
                  required
                  className="field-input"
                  value={formData.expiryDate}
                  onChange={e => setFormData({ ...formData, expiryDate: e.target.value })}
                />
              </div>
            )}
          </div>
        )}

        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="field-label">Miktar (Adet)</label>
            <input
              type="number"
              min="1"
              required
              className="field-input"
              value={formData.quantity}
              onChange={e => setFormData({ ...formData, quantity: parseInt(e.target.value) })}
            />
          </div>
          <div>
            <label className="field-label">Birim Fiyat (₺)</label>
            <input
              type="number"
              step="0.01"
              min="0"
              required
              className="field-input"
              value={formData.unitPrice}
              onChange={e => setFormData({ ...formData, unitPrice: parseFloat(e.target.value) })}
            />
          </div>
        </div>

        <div>
          <label className="field-label">Açıklama</label>
          <input
            type="text"
            placeholder="Örn: Sayım farkı"
            className="field-input"
            value={formData.description}
            onChange={e => setFormData({ ...formData, description: e.target.value })}
          />
        </div>

        <ModalFormFooter
          onCancel={handleClose}
          submitLabel="Kaydet"
          isSubmitting={createMutation.isPending}
        />
      </form>
    </Modal>
  );
};
