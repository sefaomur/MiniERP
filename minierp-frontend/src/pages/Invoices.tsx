import { Trash2, Calendar, CheckCircle2, FileText, Receipt } from 'lucide-react';
import {
  useInvoices,
  useUpdateInvoiceStatus,
  useDeleteInvoice,
  useCreateInvoiceFromWaybill,
} from '../hooks/useInvoices';
import { getErrorMessage } from '../services/api';
import { InvoiceType, InvoiceStatus, DocumentKind } from '../types';

const statusLabels: Record<InvoiceStatus, { text: string; className: string }> = {
  [InvoiceStatus.Draft]: { text: 'Taslak', className: 'bg-slate-100 text-slate-600' },
  [InvoiceStatus.Issued]: { text: 'Kesildi', className: 'bg-blue-50 text-blue-700' },
  [InvoiceStatus.Paid]: { text: 'Ödendi', className: 'bg-emerald-50 text-emerald-700' },
  [InvoiceStatus.PendingWarehouse]: { text: 'Depo onayı bekliyor', className: 'bg-amber-50 text-amber-700' },
};

export const Invoices = () => {
  const { data: invoices, isLoading, isError } = useInvoices();
  const statusMutation = useUpdateInvoiceStatus();
  const deleteMutation = useDeleteInvoice();
  const createFromWaybillMutation = useCreateInvoiceFromWaybill();

  const billedWaybillIds = new Set(
    (invoices ?? [])
      .map(i => i.sourceWaybillId)
      .filter((id): id is string => !!id)
  );

  const handleDelete = (id: string, number: string) => {
    if (window.confirm(`${number} numaralı belgeyi silmek istediğinize emin misiniz? Bağlı stok hareketleri geri alınır.`)) {
      deleteMutation.mutate(id, {
        onError: err => alert(getErrorMessage(err, 'Belge silinirken bir hata oluştu.')),
      });
    }
  };

  const handleCreateFromWaybill = (waybillId: string, number: string, type: InvoiceType) => {
    const kind = type === InvoiceType.Purchase ? 'alış' : 'satış';
    if (!window.confirm(`${number} irsaliyesinden ${kind} faturası oluşturulsun mu? Stok tekrar hareket etmez.`)) {
      return;
    }
    createFromWaybillMutation.mutate(waybillId, {
      onError: err => alert(getErrorMessage(err, 'Fatura oluşturulurken bir hata oluştu.')),
    });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Belgeler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-3xl font-bold text-slate-800">Faturalandırma</h1>
        <p className="text-sm text-slate-500 mt-1">
          Belgeler Satın Alma / Satış ekranlarından oluşur. Kesilmiş satış veya alış irsaliyesinden
          fatura oluşturabilir, durum güncelleyebilir veya silebilirsiniz.
        </p>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 font-semibold">Belge No</th>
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
              <tr>
                <td colSpan={8} className="p-8 text-center text-slate-500">
                  Henüz fatura veya irsaliye yok. Satın Alma veya Satış ekranından belge oluşturun.
                </td>
              </tr>
            ) : (
              invoices?.map(inv => {
                const st = statusLabels[inv.status];
                const canBillFromWaybill =
                  (inv.type === InvoiceType.Sales || inv.type === InvoiceType.Purchase) &&
                  inv.documentKind === DocumentKind.Waybill &&
                  inv.status === InvoiceStatus.Issued &&
                  !billedWaybillIds.has(inv.id);

                return (
                  <tr key={inv.id} className="hover:bg-slate-50 transition">
                    <td className="p-4 font-mono font-medium text-slate-800">
                      <span className="flex items-center gap-2">
                        <FileText size={16} className="text-slate-400" />
                        {inv.invoiceNumber}
                      </span>
                      {inv.externalInvoiceNumber && (
                        <span className="block text-xs text-slate-500 mt-1">
                          Tedarikçi: {inv.externalInvoiceNumber}
                        </span>
                      )}
                      {inv.sourceWaybillNumber && (
                        <span className="block text-xs text-slate-500 mt-1">
                          Kaynak irsaliye: {inv.sourceWaybillNumber}
                        </span>
                      )}
                    </td>
                    <td className="p-4 text-slate-500">
                      <span className="flex items-center gap-1">
                        <Calendar size={14} /> {new Date(inv.issueDate).toLocaleDateString('tr-TR')}
                      </span>
                    </td>
                    <td className="p-4">
                      <div className="flex flex-col gap-1">
                        <span
                          className={`px-2 py-1 rounded-md text-xs font-semibold w-max ${
                            inv.type === InvoiceType.Sales
                              ? 'bg-blue-50 text-blue-700'
                              : 'bg-emerald-50 text-emerald-700'
                          }`}
                        >
                          {inv.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                        </span>
                        <span
                          className={`px-2 py-1 rounded-md text-xs font-semibold w-max ${
                            inv.documentKind === DocumentKind.Waybill
                              ? 'bg-amber-50 text-amber-700'
                              : 'bg-slate-100 text-slate-600'
                          }`}
                        >
                          {inv.documentKind === DocumentKind.Waybill ? 'İrsaliye' : 'Fatura'}
                        </span>
                      </div>
                    </td>
                    <td className="p-4 font-medium text-slate-900">{inv.customerName}</td>
                    <td className="p-4">{inv.lines.length} kalem</td>
                    <td className="p-4 font-bold text-slate-900">
                      ₺{inv.grandTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
                      {inv.documentKind !== DocumentKind.Waybill && inv.paidAmount > 0 && (
                        <span className="block text-xs font-normal text-slate-500 mt-1">
                          Tahsil: ₺{inv.paidAmount.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
                          {inv.remainingAmount > 0 && (
                            <span className="text-amber-700">
                              {' '}· kalan ₺{inv.remainingAmount.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
                            </span>
                          )}
                        </span>
                      )}
                    </td>
                    <td className="p-4">
                      <span className={`px-2 py-1 rounded-md text-xs font-semibold ${st?.className ?? ''}`}>
                        {st?.text ?? '-'}
                      </span>
                    </td>
                    <td className="p-4">
                      <div className="flex justify-end gap-2">
                        {canBillFromWaybill && (
                          <button
                            onClick={() => handleCreateFromWaybill(inv.id, inv.invoiceNumber, inv.type)}
                            disabled={createFromWaybillMutation.isPending}
                            title="İrsaliyeden fatura oluştur"
                            className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg transition disabled:opacity-50"
                          >
                            <Receipt size={18} />
                          </button>
                        )}
                        {inv.status === InvoiceStatus.Issued &&
                          inv.documentKind !== DocumentKind.Waybill &&
                          inv.paidAmount === 0 && (
                          <button
                            onClick={() => statusMutation.mutate({ id: inv.id, status: InvoiceStatus.Paid })}
                            title="Ödendi olarak işaretle (tahsilat kaydı oluşturmaz)"
                            className="p-2 text-emerald-600 hover:bg-emerald-50 rounded-lg transition"
                          >
                            <CheckCircle2 size={18} />
                          </button>
                        )}
                        {inv.status !== InvoiceStatus.Paid && inv.paidAmount === 0 && (
                          <button
                            onClick={() => handleDelete(inv.id, inv.invoiceNumber)}
                            className="p-2 text-red-600 hover:bg-red-50 rounded-lg transition"
                          >
                            <Trash2 size={18} />
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
};
