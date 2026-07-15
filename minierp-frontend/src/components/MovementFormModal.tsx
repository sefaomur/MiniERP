import React, { useEffect, useMemo, useState } from 'react';
import { Modal } from './Modal';
import { useProducts } from '../hooks/useProducts';
import { useCustomers } from '../hooks/useCustomers';
import { useCustomerPrices } from '../hooks/useCustomerPrices';
import { useTaxDefinitions } from '../hooks/useTaxDefinitions';
import { useCreateStockMovement } from '../hooks/useStockMovements';
import { getErrorMessage } from '../services/api';
import { StockMovementCategory, StockMovementType, TaxApplicability, TaxCalculationType } from '../types';
import { TaxSelector } from './TaxSelector';

interface MovementFormModalProps {
  isOpen: boolean;
  onClose: () => void;
  category: StockMovementCategory;
  title: string;
}

export const MovementFormModal = ({ isOpen, onClose, category, title }: MovementFormModalProps) => {
  const { data: products } = useProducts();
  const { data: customers } = useCustomers();
  const { data: customerPrices } = useCustomerPrices();
  const { data: taxDefinitions = [] } = useTaxDefinitions();
  const createMutation = useCreateStockMovement();

  const isPurchase = category === StockMovementCategory.Purchase;
  const isSales = category === StockMovementCategory.Sales;
  const isAdjustment = category === StockMovementCategory.Adjustment;

  const [formData, setFormData] = useState({
    mainProductId: '',
    productId: '',
    customerId: '',
    type: StockMovementType.Issue, // yalnızca sayım/düzeltmede kullanılır
    quantity: 1,
    unitPrice: 0,
    taxes: [] as { taxDefinitionId: string; value: number }[],
    supplierInvoiceNumber: '',
    description: '',
  });

  const resetForm = () =>
    setFormData({
      mainProductId: '',
      productId: '',
      customerId: '',
      type: StockMovementType.Issue,
      quantity: 1,
      unitPrice: 0,
      taxes: [],
      supplierInvoiceNumber: '',
      description: '',
    });

  const handleClose = () => {
    resetForm();
    onClose();
  };

  // Satın alma → tedarikçi, Satış → müşteri
  const filteredCustomers = useMemo(() => {
    if (isPurchase) return customers?.filter(c => c.type === 2);
    if (isSales) return customers?.filter(c => c.type === 1);
    return [];
  }, [customers, isPurchase, isSales]);

  const selectedMainProduct = products?.find(p => p.id === formData.mainProductId);
  const hasVariants = !!selectedMainProduct?.variants && selectedMainProduct.variants.length > 0;
  const finalProductId = hasVariants ? formData.productId : formData.mainProductId;

  const selectedProduct = useMemo(() => {
    if (!selectedMainProduct) return null;
    if (hasVariants) return selectedMainProduct.variants.find(v => v.id === formData.productId) ?? null;
    return selectedMainProduct;
  }, [selectedMainProduct, hasVariants, formData.productId]);

  const specialPriceEntry =
    isSales && formData.customerId && finalProductId
      ? customerPrices?.find(p => p.customerId === formData.customerId && p.productId === finalProductId)
      : undefined;

  // Ürün/cari değiştiğinde birim fiyatı otomatik doldur (sayımda fiyat 0 kalır)
  useEffect(() => {
    if (isAdjustment || !selectedProduct) return;
    const price = specialPriceEntry ? specialPriceEntry.specialPrice : selectedProduct.price;
    setFormData(prev => ({ ...prev, unitPrice: price }));
  }, [isAdjustment, selectedProduct?.id, specialPriceEntry?.specialPrice]);

  const netTotal = formData.quantity * formData.unitPrice;
  const taxAmount = formData.taxes.reduce((total, selectedTax) => {
    const definition = taxDefinitions.find(t => t.id === selectedTax.taxDefinitionId);
    if (!definition) return total;
    return total + (definition.calculationType === TaxCalculationType.Percentage
      ? netTotal * selectedTax.value / 100
      : selectedTax.value);
  }, 0);
  const grandTotal = netTotal + taxAmount;

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();

    if (!finalProductId) return alert('Lütfen işlem yapılacak ürünü/varyantı seçiniz!');
    if (isSales && !formData.customerId) return alert('Satış için müşteri seçiniz!');
    if (isPurchase && !formData.customerId) return alert('Satın alma için tedarikçi seçiniz!');
    if (isPurchase && !formData.supplierInvoiceNumber.trim()) {
      return alert('Tedarikçinin kestiği fatura numarasını giriniz!');
    }

    createMutation.mutate(
      {
        productId: finalProductId,
        customerId: formData.customerId === '' ? null : formData.customerId,
        category,
        type: isAdjustment ? formData.type : StockMovementType.Entry,
        quantity: formData.quantity,
        unitPrice: formData.unitPrice,
        taxes: isAdjustment ? [] : formData.taxes,
        supplierInvoiceNumber: isPurchase ? formData.supplierInvoiceNumber.trim() : null,
        description: formData.description,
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
        {/* Cari (sadece satın alma / satış) */}
        {!isAdjustment && (
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              {isPurchase ? 'Tedarikçi' : 'Müşteri'} <span className="text-red-500">*</span>
            </label>
            <select
              className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
              value={formData.customerId}
              onChange={e => setFormData({ ...formData, customerId: e.target.value })}
            >
              <option value="">{isPurchase ? '-- Tedarikçi Seç --' : '-- Müşteri Seç --'}</option>
              {filteredCustomers?.map(c => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </select>
          </div>
        )}

        {isPurchase && (
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Tedarikçi Fatura No <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              required
              maxLength={100}
              placeholder="Tedarikçinin düzenlediği fatura numarası"
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.supplierInvoiceNumber}
              onChange={e => setFormData({ ...formData, supplierInvoiceNumber: e.target.value })}
            />
          </div>
        )}

        {/* Depo sayım yönü */}
        {isAdjustment && (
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
        )}

        {/* Ürün seçimi */}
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
              {products?.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </div>

          {hasVariants && (
            <div>
              <label className="block text-xs font-bold text-blue-700 mb-1">Bu ürünün varyantları var. Seçenek belirtin:</label>
              <select
                required
                className="w-full border border-blue-300 rounded-lg px-3 py-2 bg-white text-sm"
                value={formData.productId}
                onChange={e => setFormData({ ...formData, productId: e.target.value })}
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
              onChange={e => setFormData({ ...formData, quantity: parseInt(e.target.value) })}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Birim Fiyat (KDV hariç ₺)</label>
            <input
              type="number" step="0.01" min="0" required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={formData.unitPrice}
              onChange={e => setFormData({ ...formData, unitPrice: parseFloat(e.target.value) })}
            />
          </div>
        </div>

        {!isAdjustment && (
          <TaxSelector
            definitions={taxDefinitions}
            applicability={isPurchase ? TaxApplicability.Purchase : TaxApplicability.Sales}
            selected={formData.taxes}
            onChange={taxes => setFormData(prev => ({ ...prev, taxes }))}
          />
        )}

        <div>
          <label className="block text-sm font-medium text-slate-700 mb-1">Açıklama / Belge No</label>
          <input
            type="text" placeholder="Örn: FAT-2026-001"
            className="w-full border border-slate-300 rounded-lg px-3 py-2"
            value={formData.description}
            onChange={e => setFormData({ ...formData, description: e.target.value })}
          />
        </div>

        {/* Tutar özeti */}
        <div className="bg-slate-50 border border-slate-200 rounded-lg p-3 text-sm space-y-1">
          <div className="flex justify-between text-slate-600">
            <span>Ara Toplam (KDV hariç)</span>
            <span>₺{netTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span>
          </div>
          <div className="flex justify-between text-slate-600">
            <span>Toplam Vergi</span>
            <span>₺{taxAmount.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span>
          </div>
          <div className="flex justify-between font-bold text-slate-900 border-t border-slate-200 pt-1">
            <span>Genel Toplam</span>
            <span>₺{grandTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span>
          </div>
        </div>

        <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100">
          <button type="button" onClick={handleClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition">İptal</button>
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
