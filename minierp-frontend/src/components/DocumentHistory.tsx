import { Calendar, ChevronDown, ChevronUp } from 'lucide-react';
import { useState } from 'react';
import { InvoiceType, type Invoice } from '../types';

interface DocumentHistoryProps {
  invoices: Invoice[];
  type: InvoiceType;
  title: string;
  externalNumberLabel?: string;
}

export const DocumentHistory = ({
  invoices,
  type,
  title,
  externalNumberLabel = 'Tedarikçi Fatura No',
}: DocumentHistoryProps) => {
  const [expanded, setExpanded] = useState(true);
  const filtered = invoices.filter(i => i.type === type);

  return (
    <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
      <button
        type="button"
        onClick={() => setExpanded(v => !v)}
        className="w-full flex items-center justify-between px-5 py-4 bg-slate-50 border-b border-slate-200 text-left"
      >
        <h2 className="text-lg font-bold text-slate-800">{title}</h2>
        {expanded ? <ChevronUp size={20} /> : <ChevronDown size={20} />}
      </button>

      {expanded && (
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm text-slate-600">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
              <tr>
                <th className="p-4 font-semibold">Tarih</th>
                <th className="p-4 font-semibold">Sistem No</th>
                {type === InvoiceType.Purchase && (
                  <th className="p-4 font-semibold">{externalNumberLabel}</th>
                )}
                <th className="p-4 font-semibold">Cari</th>
                <th className="p-4 font-semibold">Satır</th>
                <th className="p-4 font-semibold">Ara Toplam</th>
                <th className="p-4 font-semibold">Vergi</th>
                <th className="p-4 font-semibold">Genel Toplam</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {filtered.length === 0 ? (
                <tr>
                  <td colSpan={type === InvoiceType.Purchase ? 8 : 7} className="p-8 text-center text-slate-500">
                    Henüz kayıt yok.
                  </td>
                </tr>
              ) : (
                filtered.map(invoice => (
                  <tr key={invoice.id} className="hover:bg-slate-50 transition">
                    <td className="p-4 text-slate-500">
                      <span className="flex items-center gap-1">
                        <Calendar size={14} />
                        {new Date(invoice.issueDate).toLocaleDateString('tr-TR')}
                      </span>
                    </td>
                    <td className="p-4 font-medium text-slate-900">{invoice.invoiceNumber}</td>
                    {type === InvoiceType.Purchase && (
                      <td className="p-4">{invoice.externalInvoiceNumber || '—'}</td>
                    )}
                    <td className="p-4">{invoice.customerName}</td>
                    <td className="p-4">{invoice.lines.length}</td>
                    <td className="p-4">₺{invoice.subTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</td>
                    <td className="p-4">₺{invoice.taxTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</td>
                    <td className="p-4 font-bold text-slate-900">
                      ₺{invoice.grandTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
