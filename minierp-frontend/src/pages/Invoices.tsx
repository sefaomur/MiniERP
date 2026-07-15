import React, { useMemo, useState } from 'react';
import { Plus, Trash2, Calendar, CheckCircle2, FileText } from 'lucide-react';
import { useInvoices, useCreateInvoice, useUpdateInvoiceStatus, useDeleteInvoice } from '../hooks/useInvoices';
import { useProducts } from '../hooks/useProducts';
import { useCustomers } from '../hooks/useCustomers';
import { useTaxDefinitions } from '../hooks/useTaxDefinitions';
import { Modal } from '../components/Modal';
import { TaxSelector } from '../components/TaxSelector';
import { getErrorMessage } from '../services/api';
import { InvoiceType, InvoiceStatus, TaxApplicability, TaxCalculationType } from '../types';
import type { CreateInvoiceLineDto } from '../types';

const statusLabels: Record<InvoiceStatus, { text: string; className: string }> = {
  [InvoiceStatus.Draft]: { text: 'Taslak', className: 'bg-slate-100 text-slate-600' },
  [InvoiceStatus.Issued]: { text: 'Kesildi', className: 'bg-blue-50 text-blue-700' },
  [InvoiceStatus.Paid]: { text: 'Ödendi', className: 'bg-emerald-50 text-emerald-700' },
};

const emptyLine: CreateInvoiceLineDto = { productId: '', quantity: 1, unitPrice: 0, taxes: [] };

export const Invoices = () => {
  const { data: invoices, isLoading, isError } = useInvoices();
  const { data: products } = useProducts();
  const { data: customers } = useCustomers();
  const { data: taxDefinitions = [] } = useTaxDefinitions();
  const createMutation = useCreateInvoice();
  const statusMutation = useUpdateInvoiceStatus();
  const deleteMutation = useDeleteInvoice();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [type, setType] = useState<InvoiceType>(InvoiceType.Sales);
  const [customerId, setCustomerId] = useState('');
  const [externalInvoiceNumber, setExternalInvoiceNumber] = useState('');
  const [description, setDescription] = useState('');
  const [lines, setLines] = useState<CreateInvoiceLineDto[]>([{ ...emptyLine, taxes: [] }]);

  const filteredCustomers = useMemo(() => {
    const wanted = type === InvoiceType.Sales ? 1 : 2;
    return customers?.filter(c => c.type === wanted);
  }, [customers, type]);

  const totals = useMemo(() => {
    let sub = 0, tax = 0;
    for (const l of lines) {
      const net = l.quantity * l.unitPrice;
      sub += net;
      tax += l.taxes.reduce((lineTax, selected) => {
        const definition = taxDefinitions.find(t => t.id === selected.taxDefinitionId);
        if (!definition) return lineTax;
        return lineTax + (definition.calculationType === TaxCalculationType.Percentage
          ? net * selected.value / 100
          : selected.value);
      }, 0);
    }
    return { sub, tax, grand: sub + tax };
  }, [lines, taxDefinitions]);

  const resetForm = () => {
    setType(InvoiceType.Sales);
    setCustomerId('');
    setExternalInvoiceNumber('');
    setDescription('');
    setLines([{ ...emptyLine, taxes: [] }]);
  };

  const handleClose = () => {
    setIsModalOpen(false);
    resetForm();
  };

  const updateLine = (index: number, field: keyof CreateInvoiceLineDto, value: string) => {
    setLines(prev => prev.map((l, i) => {
      if (i !== index) return l;
      if (field === 'productId') {
        const product = products?.find(p => p.id === value);
        return { ...l, productId: value, unitPrice: product ? product.price : l.unitPrice };
      }
      return { ...l, [field]: field === 'quantity' ? parseInt(value) || 0 : parseFloat(value) || 0 };
    }));
  };

  const updateLineTaxes = (index: number, taxes: CreateInvoiceLineDto['taxes']) =>
    setLines(prev => prev.map((line, i) => i === index ? { ...line, taxes } : line));

  const addLine = () => setLines(prev => [...prev, { ...emptyLine, taxes: [] }]);
  const removeLine = (index: number) => setLines(prev => prev.filter((_, i) => i !== index));

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!customerId) return alert('Lütfen cari seçiniz!');
    if (type === InvoiceType.Purchase && !externalInvoiceNumber.trim()) {
      return alert('Tedarikçi fatura numarasını giriniz!');
    }
    const validLines = lines.filter(l => l.productId && l.quantity > 0);
    if (validLines.length === 0) return alert('En az bir geçerli fatura kalemi ekleyiniz!');

    createMutation.mutate(
      {
        customerId,
        type,
        externalInvoiceNumber: type === InvoiceType.Purchase ? externalInvoiceNumber.trim() : null,
        description,
        lines: validLines
      },
      {
        onSuccess: () => handleClose(),
        onError: err => alert(getErrorMessage(err, 'Fatura oluşturulurken bir hata oluştu.')),
      }
    );
  };

  const handleDelete = (id: string, number: string) => {
    if (window.confirm(`${number} numaralı faturayı silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id, {
        onError: err => alert(getErrorMessage(err, 'Fatura silinirken bir hata oluştu.')),
      });
    }
  };

  if (isLoading) return <div className="text-xl text-slate-600">Faturalar yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">Faturalandırma</h1>
        <button
          onClick={() => setIsModalOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
        >
          <Plus size={20} /> Yeni Fatura
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Fatura No</th>
              <th className="p-4 font-semibold">Tarih</th>
              <th className="p-4 font-semibold">Tür</th>
              <th className="p-4 font-semibold">Cari</th>
              <th className="p-4 font-semibold">Kalem</th>
              <th className="p-4 font-semibold">Genel Toplam</th>
              <th className="p-4 font-semibold">Durum</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {invoices?.length === 0 ? (
              <tr><td colSpan={8} className="p-8 text-center text-slate-500">Henüz fatura oluşturulmadı.</td></tr>
            ) : (
              invoices?.map(inv => {
                const st = statusLabels[inv.status];
                return (
                  <tr key={inv.id} className="hover:bg-slate-50 transition">
                    <td className="p-4 font-mono font-medium text-slate-800">
                      <span className="flex items-center gap-2"><FileText size={16} className="text-slate-400" />{inv.invoiceNumber}</span>
                      {inv.externalInvoiceNumber && (
                        <span className="block text-xs text-slate-500 mt-1">Tedarikçi: {inv.externalInvoiceNumber}</span>
                      )}
                    </td>
                    <td className="p-4 text-slate-500"><span className="flex items-center gap-1"><Calendar size={14} /> {new Date(inv.issueDate).toLocaleDateString('tr-TR')}</span></td>
                    <td className="p-4">
                      <span className={`px-2 py-1 rounded-md text-xs font-semibold ${inv.type === InvoiceType.Sales ? 'bg-blue-50 text-blue-700' : 'bg-emerald-50 text-emerald-700'}`}>
                        {inv.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                      </span>
                    </td>
                    <td className="p-4 font-medium text-slate-900">{inv.customerName}</td>
                    <td className="p-4">{inv.lines.length} kalem</td>
                    <td className="p-4 font-bold text-slate-900">₺{inv.grandTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</td>
                    <td className="p-4"><span className={`px-2 py-1 rounded-md text-xs font-semibold ${st?.className ?? ''}`}>{st?.text ?? '-'}</span></td>
                    <td className="p-4">
                      <div className="flex justify-end gap-2">
                        {inv.status !== InvoiceStatus.Paid && (
                          <button
                            onClick={() => statusMutation.mutate({ id: inv.id, status: InvoiceStatus.Paid })}
                            title="Ödendi olarak işaretle"
                            className="p-2 text-emerald-600 hover:bg-emerald-50 rounded-lg transition"
                          >
                            <CheckCircle2 size={18} />
                          </button>
                        )}
                        <button onClick={() => handleDelete(inv.id, inv.invoiceNumber)} className="p-2 text-red-600 hover:bg-red-50 rounded-lg transition"><Trash2 size={18} /></button>
                      </div>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      <Modal isOpen={isModalOpen} onClose={handleClose} title="Yeni Fatura Oluştur">
        <form onSubmit={handleSubmit} className="space-y-4">
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Fatura Türü</label>
              <select
                className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
                value={type}
                onChange={e => {
                  setType(parseInt(e.target.value));
                  setCustomerId('');
                  setLines(prev => prev.map(line => ({ ...line, taxes: [] })));
                }}
              >
                <option value={InvoiceType.Sales}>Satış Faturası (Müşteri)</option>
                <option value={InvoiceType.Purchase}>Alış Faturası (Tedarikçi)</option>
              </select>
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Cari <span className="text-red-500">*</span></label>
              <select
                className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
                value={customerId}
                onChange={e => setCustomerId(e.target.value)}
              >
                <option value="">-- Cari Seç --</option>
                {filteredCustomers?.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </div>
          </div>

          {type === InvoiceType.Purchase && (
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Tedarikçi Fatura No <span className="text-red-500">*</span>
              </label>
              <input
                type="text"
                required
                maxLength={100}
                className="w-full border border-slate-300 rounded-lg px-3 py-2"
                value={externalInvoiceNumber}
                onChange={e => setExternalInvoiceNumber(e.target.value)}
              />
            </div>
          )}

          <div className="border-t border-slate-200 pt-3">
            <div className="flex justify-between items-center mb-2">
              <label className="block text-sm font-bold text-slate-700">Fatura Kalemleri</label>
              <button type="button" onClick={addLine} className="text-xs bg-blue-50 text-blue-600 hover:bg-blue-100 font-semibold px-2 py-1 rounded transition">+ Kalem Ekle</button>
            </div>

            <div className="space-y-2 max-h-56 overflow-y-auto pr-1">
              {lines.map((line, index) => (
                <div key={index} className="border border-slate-200 rounded-lg p-3 space-y-2">
                  <div className="grid grid-cols-12 gap-2 items-center">
                    <select
                      className="col-span-6 border border-slate-300 rounded-lg px-2 py-1 text-sm bg-white"
                      value={line.productId}
                      onChange={e => updateLine(index, 'productId', e.target.value)}
                    >
                      <option value="">Ürün Seç...</option>
                      {products?.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                    </select>
                    <input type="number" min="1" title="Miktar" className="col-span-2 border border-slate-300 rounded-lg px-2 py-1 text-sm" value={line.quantity} onChange={e => updateLine(index, 'quantity', e.target.value)} />
                    <input type="number" step="0.01" min="0" title="Birim Fiyat" className="col-span-3 border border-slate-300 rounded-lg px-2 py-1 text-sm" value={line.unitPrice} onChange={e => updateLine(index, 'unitPrice', e.target.value)} />
                    <button type="button" onClick={() => removeLine(index)} className="col-span-1 text-red-500 hover:bg-red-50 p-1 rounded-lg transition flex justify-center"><Trash2 size={16} /></button>
                  </div>
                  <TaxSelector
                    definitions={taxDefinitions}
                    applicability={type === InvoiceType.Purchase ? TaxApplicability.Purchase : TaxApplicability.Sales}
                    selected={line.taxes}
                    onChange={taxes => updateLineTaxes(index, taxes)}
                  />
                </div>
              ))}
            </div>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Açıklama</label>
            <input type="text" className="w-full border border-slate-300 rounded-lg px-3 py-2" value={description} onChange={e => setDescription(e.target.value)} />
          </div>

          <div className="bg-slate-50 border border-slate-200 rounded-lg p-3 text-sm space-y-1">
            <div className="flex justify-between text-slate-600"><span>Ara Toplam</span><span>₺{totals.sub.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span></div>
            <div className="flex justify-between text-slate-600"><span>Toplam Vergi</span><span>₺{totals.tax.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span></div>
            <div className="flex justify-between font-bold text-slate-900 border-t border-slate-200 pt-1"><span>Genel Toplam</span><span>₺{totals.grand.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span></div>
          </div>

          <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100">
            <button type="button" onClick={handleClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition">İptal</button>
            <button type="submit" disabled={createMutation.isPending} className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg font-medium transition disabled:opacity-50">
              {createMutation.isPending ? 'Kaydediliyor...' : 'Faturayı Oluştur'}
            </button>
          </div>
        </form>
      </Modal>
    </div>
  );
};
