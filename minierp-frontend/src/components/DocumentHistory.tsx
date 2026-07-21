import { Calendar, ChevronDown, ChevronUp } from 'lucide-react';
import { useState } from 'react';
import { DocumentKind, InvoiceStatus, InvoiceType, type Invoice } from '../types';

interface DocumentHistoryProps {
  invoices: Invoice[];
  type: InvoiceType;
  title: string;
}

const kindLabel = (kind: DocumentKind) =>
  kind === DocumentKind.Waybill ? 'İrsaliye' : 'Fatura';

const statusLabel = (status: InvoiceStatus) => {
  switch (status) {
    case InvoiceStatus.PendingWarehouse:
      return { text: 'Depo onayı bekliyor', className: 'bg-amber-50 text-amber-700 border-amber-100' };
    case InvoiceStatus.Issued:
      return { text: 'Kesildi', className: 'bg-blue-50 text-blue-700 border-blue-100' };
    case InvoiceStatus.Paid:
      return { text: 'Ödendi', className: 'bg-emerald-50 text-emerald-700 border-emerald-100' };
    default:
      return { text: 'Taslak', className: 'bg-slate-50 text-slate-600 border-slate-100' };
  }
};

export const DocumentHistory = ({ invoices, type, title }: DocumentHistoryProps) => {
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
                <th className="p-4 font-semibold">Tür</th>
                <th className="p-4 font-semibold">Durum</th>
                <th className="p-4 font-semibold">Sistem No</th>
                {type === InvoiceType.Purchase && (
                  <th className="p-4 font-semibold">Tedarikçi Belge No</th>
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
                  <td colSpan={type === InvoiceType.Purchase ? 10 : 9} className="p-8 text-center text-slate-500">
                    Henüz kayıt yok.
                  </td>
                </tr>
              ) : (
                filtered.map(invoice => {
                  const st = statusLabel(invoice.status);
                  return (
                    <tr key={invoice.id} className="hover:bg-slate-50 transition">
                      <td className="p-4 text-slate-500">
                        <span className="flex items-center gap-1">
                          <Calendar size={14} />
                          {new Date(invoice.issueDate).toLocaleDateString('tr-TR')}
                        </span>
                      </td>
                      <td className="p-4">
                        <span className={`px-2 py-1 rounded-md text-xs font-semibold border ${
                          invoice.documentKind === DocumentKind.Waybill
                            ? 'bg-amber-50 text-amber-700 border-amber-100'
                            : 'bg-blue-50 text-blue-700 border-blue-100'
                        }`}>
                          {kindLabel(invoice.documentKind)}
                        </span>
                      </td>
                      <td className="p-4">
                        <span className={`px-2 py-1 rounded-md text-xs font-semibold border ${st.className}`}>
                          {st.text}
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
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
