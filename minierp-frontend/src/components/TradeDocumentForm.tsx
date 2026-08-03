import { useEffect, useMemo, useState } from 'react';
import { Plus, RotateCcw, Trash2 } from 'lucide-react';
import { useProducts } from '../hooks/useProducts';
import { useCustomers } from '../hooks/useCustomers';
import { useCustomerPrices } from '../hooks/useCustomerPrices';
import { useTaxDefinitions } from '../hooks/useTaxDefinitions';
import { useToast } from './feedback';
import {
  CustomerType,
  DocumentKind,
  TaxApplicability,
  type BasketLine,
  type CreatePurchaseDocumentDto,
  type CreateSalesDocumentDto,
  type SelectedTax,
} from '../types';
import { TaxSelector } from './TaxSelector';
import { CustomerInfoCard } from './CustomerInfoCard';
import { ProductInfoCard } from './ProductInfoCard';
import { DocumentTotalsPanel } from './DocumentTotalsPanel';
import { calculateTaxBreakdown, calculateTaxTotal } from '../utils/taxCalculation';

type DocumentMode = 'purchase' | 'sales';

interface TradeDocumentFormProps {
  mode: DocumentMode;
  onSubmit: (data: CreatePurchaseDocumentDto | CreateSalesDocumentDto) => void;
  isSubmitting: boolean;
  resetToken?: number;
}

const emptyLineForm = () => ({
  mainProductId: '',
  productId: '',
  quantity: 1,
  unitPrice: 0,
  taxes: [] as SelectedTax[],
});

/** input[type=date] için yerel takvim günü (UTC kayması olmaz). */
const localDateInputValue = (date = new Date()) => {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
};

export const TradeDocumentForm = ({ mode, onSubmit, isSubmitting, resetToken = 0 }: TradeDocumentFormProps) => {
  const toast = useToast();
  const isPurchase = mode === 'purchase';
  const { data: products } = useProducts();
  const { data: customers } = useCustomers();
  const { data: customerPrices } = useCustomerPrices();
  const { data: taxDefinitions = [] } = useTaxDefinitions();

  const [partyId, setPartyId] = useState('');
  const [documentKind, setDocumentKind] = useState(DocumentKind.Invoice);
  const [externalDocumentNumber, setExternalDocumentNumber] = useState('');
  const [issueDate, setIssueDate] = useState(localDateInputValue);
  const [description, setDescription] = useState('');
  const [lineForm, setLineForm] = useState(emptyLineForm);
  const [taxResetKey, setTaxResetKey] = useState(0);
  const [basket, setBasket] = useState<BasketLine[]>([]);
  const isWaybill = documentKind === DocumentKind.Waybill;

  const filteredCustomers = useMemo(() => {
    if (isPurchase) {
      return (
        customers?.filter(
          c => c.type === CustomerType.Supplier || c.type === CustomerType.Both
        ) ?? []
      );
    }
    return (
      customers?.filter(
        c => c.type === CustomerType.Customer || c.type === CustomerType.Both
      ) ?? []
    );
  }, [customers, isPurchase]);

  const selectedParty = filteredCustomers.find(c => c.id === partyId);
  const selectedMainProduct = products?.find(p => p.id === lineForm.mainProductId);
  const hasVariants = !!selectedMainProduct?.variants && selectedMainProduct.variants.length > 0;
  const finalProductId = hasVariants ? lineForm.productId : lineForm.mainProductId;

  const selectedProduct = useMemo(() => {
    if (!selectedMainProduct) return null;
    if (hasVariants) return selectedMainProduct.variants.find(v => v.id === lineForm.productId) ?? null;
    return selectedMainProduct;
  }, [selectedMainProduct, hasVariants, lineForm.productId]);

  const specialPriceEntry =
    !isPurchase && partyId && finalProductId
      ? customerPrices?.find(p => p.customerId === partyId && p.productId === finalProductId)
      : undefined;

  useEffect(() => {
    setPartyId('');
    setDocumentKind(DocumentKind.Invoice);
    setExternalDocumentNumber('');
    setIssueDate(localDateInputValue());
    setDescription('');
    setBasket([]);
    setLineForm(emptyLineForm());
    setTaxResetKey(k => k + 1);
  }, [resetToken]);

  useEffect(() => {
    if (!selectedProduct) return;
    const price = specialPriceEntry ? specialPriceEntry.specialPrice : selectedProduct.price;
    setLineForm(prev => ({ ...prev, unitPrice: price }));
  }, [selectedProduct?.id, specialPriceEntry?.specialPrice]);

  const lineNet = lineForm.quantity * lineForm.unitPrice;
  const lineTaxBreakdown = calculateTaxBreakdown(lineNet, lineForm.taxes, taxDefinitions);
  const lineTaxTotal = calculateTaxTotal(lineTaxBreakdown);
  const lineGrandTotal = lineNet + lineTaxTotal;

  const documentSubTotal = basket.reduce((sum, l) => sum + l.quantity * l.unitPrice, 0);
  const documentTaxBreakdown = basket.flatMap(line => {
    const net = line.quantity * line.unitPrice;
    return calculateTaxBreakdown(net, line.taxes, taxDefinitions);
  }).reduce<TaxBreakdownAgg[]>((acc, item) => {
    const existing = acc.find(a => a.taxDefinitionId === item.taxDefinitionId);
    if (existing) existing.amount += item.amount;
    else acc.push({ ...item });
    return acc;
  }, []);
  const documentTaxTotal = documentTaxBreakdown.reduce((sum, t) => sum + t.amount, 0);
  const documentGrandTotal = documentSubTotal + documentTaxTotal;

  const resetLineForm = () => {
    setLineForm(emptyLineForm());
    setTaxResetKey(k => k + 1);
  };

  const addToBasket = () => {
    if (!finalProductId || !selectedProduct) return toast.error('Lütfen ürün seçiniz!');
    if (lineForm.quantity < 1) return toast.error('Miktar en az 1 olmalıdır!');
    if (basket.some(b => b.productId === finalProductId)) {
      return toast.error('Bu ürün zaten sepette. Önce sepetten kaldırın veya miktarı düzenleyin.');
    }

    setBasket(prev => [...prev, {
      id: crypto.randomUUID(),
      mainProductId: lineForm.mainProductId,
      productId: finalProductId,
      productName: selectedProduct.name,
      sku: selectedProduct.sku,
      quantity: lineForm.quantity,
      unitPrice: lineForm.unitPrice,
      taxes: [...lineForm.taxes],
    }]);
    resetLineForm();
  };

  const removeFromBasket = (id: string) => setBasket(prev => prev.filter(b => b.id !== id));

  const clearAll = () => {
    setPartyId('');
    setDocumentKind(DocumentKind.Invoice);
    setExternalDocumentNumber('');
    setIssueDate(localDateInputValue());
    setDescription('');
    setBasket([]);
    resetLineForm();
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!partyId) return toast.error(isPurchase ? 'Tedarikçi seçiniz!' : 'Müşteri seçiniz!');
    if (isPurchase && !externalDocumentNumber.trim()) {
      return toast.error(isWaybill
        ? 'Tedarikçi irsaliye numarası zorunludur!'
        : 'Tedarikçi fatura numarası zorunludur!');
    }
    if (basket.length === 0) return toast.error('Sepete en az bir ürün ekleyiniz!');

    const lines = basket.map(b => ({
      productId: b.productId,
      quantity: b.quantity,
      unitPrice: b.unitPrice,
      taxes: b.taxes,
    }));

    const toUtcDate = (dateOnly: string) => {
      const [y, m, d] = dateOnly.split('-').map(Number);
      return new Date(Date.UTC(y, m - 1, d)).toISOString();
    };

    if (isPurchase) {
      onSubmit({
        supplierId: partyId,
        documentKind,
        externalDocumentNumber: externalDocumentNumber.trim(),
        issueDate: issueDate ? toUtcDate(issueDate) : null,
        description: description || null,
        lines,
      });
    } else {
      onSubmit({
        customerId: partyId,
        documentKind,
        issueDate: issueDate ? toUtcDate(issueDate) : null,
        description: description || null,
        lines,
      });
    }
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-6">
      <div className="grid grid-cols-1 xl:grid-cols-4 gap-4">
        {/* Fatura & Cari */}
        <div className="bg-emerald-50 border border-emerald-100 rounded-xl p-4 space-y-3">
          <h3 className="font-bold text-emerald-800 text-sm uppercase">Belge & Cari</h3>

          <div>
            <label className="field-label">Belge Türü</label>
            <div className="flex gap-4 field-input py-2">
              <label className="flex items-center gap-2 text-sm cursor-pointer">
                <input
                  type="radio"
                  name="documentKind"
                  checked={documentKind === DocumentKind.Invoice}
                  onChange={() => setDocumentKind(DocumentKind.Invoice)}
                />
                Fatura
              </label>
              <label className="flex items-center gap-2 text-sm cursor-pointer">
                <input
                  type="radio"
                  name="documentKind"
                  checked={documentKind === DocumentKind.Waybill}
                  onChange={() => setDocumentKind(DocumentKind.Waybill)}
                />
                İrsaliye
              </label>
            </div>
          </div>

          <div>
            <label className="field-label">
              {isPurchase ? 'Tedarikçi' : 'Müşteri'} <span className="text-rose-500">*</span>
            </label>
            <select
              className="field-input"
              value={partyId}
              onChange={e => setPartyId(e.target.value)}
            >
              <option value="">{isPurchase ? '-- Tedarikçi Seç --' : '-- Müşteri Seç --'}</option>
              {filteredCustomers.map(c => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </select>
            {selectedParty && <div className="mt-2"><CustomerInfoCard customer={selectedParty} /></div>}
          </div>

          {isPurchase && (
            <div>
              <label className="field-label">
                {isWaybill ? 'Tedarikçi İrsaliye No' : 'Tedarikçi Fatura No'} <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                maxLength={100}
                className="field-input"
                value={externalDocumentNumber}
                onChange={e => setExternalDocumentNumber(e.target.value)}
              />
            </div>
          )}

          <div>
            <label className="field-label">Belge Tarihi</label>
            <input
              type="date"
              className="field-input"
              value={issueDate}
              onChange={e => setIssueDate(e.target.value)}
            />
          </div>

          <div>
            <label className="field-label">Açıklama</label>
            <input
              type="text"
              className="field-input"
              value={description}
              onChange={e => setDescription(e.target.value)}
            />
          </div>
        </div>

        {/* Ürün */}
        <div className="bg-sky-50 border border-sky-100 rounded-xl p-4 space-y-3">
          <h3 className="font-bold text-sky-800 text-sm uppercase">Ürün Bilgileri</h3>
          <div>
            <label className="field-label">Ürün</label>
            <select
              className="field-input"
              value={lineForm.mainProductId}
              onChange={e => setLineForm({ ...lineForm, mainProductId: e.target.value, productId: '' })}
            >
              <option value="">-- Ürün Seç --</option>
              {products?.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </div>

          {hasVariants && (
            <div>
              <label className="block text-xs font-bold text-blue-700 mb-1">Varyant Seçin</label>
              <select
                className="field-input border-blue-300 text-sm"
                value={lineForm.productId}
                onChange={e => setLineForm({ ...lineForm, productId: e.target.value })}
              >
                <option value="">-- Alt Varyant Seçin --</option>
                {selectedMainProduct?.variants.map(v => {
                  const optionText = v.attributes.map(a => `${a.attributeName}: ${a.value}`).join(', ');
                  return <option key={v.id} value={v.id}>{v.name} ({optionText}) - Stok: {v.currentStock}</option>;
                })}
              </select>
            </div>
          )}

          {selectedProduct && (
            <ProductInfoCard product={selectedProduct} mainProduct={hasVariants ? selectedMainProduct : null} />
          )}

          <TaxSelector
            definitions={taxDefinitions}
            applicability={isPurchase ? TaxApplicability.Purchase : TaxApplicability.Sales}
            selected={lineForm.taxes}
            onChange={taxes => setLineForm(prev => ({ ...prev, taxes }))}
            resetKey={taxResetKey}
          />
        </div>

        {/* Fiyat */}
        <div className="bg-blue-50 border border-blue-100 rounded-xl p-4 space-y-3">
          <h3 className="font-bold text-blue-800 text-sm uppercase">Fiyat Bilgileri</h3>
          <div>
            <label className="field-label">Miktar (Adet)</label>
            <input
              type="number" min="1"
              className="field-input"
              value={lineForm.quantity}
              onChange={e => setLineForm({ ...lineForm, quantity: parseInt(e.target.value) || 1 })}
            />
          </div>
          <div>
            <label className="field-label">Birim Fiyat (KDV hariç ₺)</label>
            <input
              type="number" step="0.01" min="0"
              className="field-input"
              value={lineForm.unitPrice}
              onChange={e => setLineForm({ ...lineForm, unitPrice: parseFloat(e.target.value) || 0 })}
            />
          </div>

          <DocumentTotalsPanel
            subTotal={lineNet}
            taxBreakdown={lineTaxBreakdown}
            taxTotal={lineTaxTotal}
            grandTotal={lineGrandTotal}
          />
        </div>

        {/* İşlemler */}
        <div className="bg-amber-50 border border-amber-100 rounded-xl p-4 space-y-3">
          <h3 className="font-bold text-amber-800 text-sm uppercase">İşlemler</h3>
          <button
            type="button"
            onClick={addToBasket}
            className="w-full bg-amber-500 hover:bg-amber-600 text-white px-4 py-2 rounded-lg flex items-center justify-center gap-2 font-medium transition"
          >
            <Plus size={18} /> Ürün Ekle
          </button>
          <button
            type="button"
            onClick={clearAll}
            className="w-full bg-slate-200 hover:bg-slate-300 text-slate-700 px-4 py-2 rounded-lg flex items-center justify-center gap-2 transition"
          >
            <RotateCcw size={18} /> Formu Temizle
          </button>

          <DocumentTotalsPanel
            subTotal={documentSubTotal}
            taxBreakdown={documentTaxBreakdown}
            taxTotal={documentTaxTotal}
            grandTotal={documentGrandTotal}
            lineCount={basket.length}
          />

          <button
            type="submit"
            disabled={isSubmitting || basket.length === 0}
            className="btn-primary w-full justify-center py-3 font-bold"
          >
            {isSubmitting ? 'Kaydediliyor...' : 'Belgeyi Kaydet'}
          </button>
        </div>
      </div>

      {/* Sepet */}
      <div className="card overflow-hidden">
        <div className="px-5 py-3 bg-slate-50 border-b border-slate-200">
          <h3 className="font-bold text-slate-800">Eklenen Ürünler</h3>
        </div>
        <div className="overflow-x-auto">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200">
            <tr>
              <th className="p-4 font-semibold">SKU</th>
              <th className="p-4 font-semibold">Ürün</th>
              <th className="p-4 font-semibold">Miktar</th>
              <th className="p-4 font-semibold">Birim Fiyat</th>
              <th className="p-4 font-semibold">Satır Toplamı</th>
              <th className="p-4 font-semibold">İşlem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {basket.length === 0 ? (
              <tr>
                <td colSpan={6} className="p-8 text-center text-slate-400">
                  Henüz ürün eklenmedi. Ürün seçip &quot;Ürün Ekle&quot; butonuna basın.
                </td>
              </tr>
            ) : (
              basket.map(line => {
                const net = line.quantity * line.unitPrice;
                const taxes = calculateTaxTotal(calculateTaxBreakdown(net, line.taxes, taxDefinitions));
                const total = net + taxes;
                return (
                  <tr key={line.id} className="hover:bg-slate-50">
                    <td className="p-4">{line.sku || '—'}</td>
                    <td className="p-4 font-medium text-slate-900">{line.productName}</td>
                    <td className="p-4">{line.quantity}</td>
                    <td className="p-4">₺{line.unitPrice.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</td>
                    <td className="p-4 font-bold">₺{total.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</td>
                    <td className="p-4">
                      <button
                        type="button"
                        onClick={() => removeFromBasket(line.id)}
                        className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50 transition"
                      >
                        <Trash2 size={16} />
                      </button>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
        </div>
      </div>
    </form>
  );
};

interface TaxBreakdownAgg {
  taxDefinitionId: string;
  name: string;
  code: string;
  amount: number;
}
