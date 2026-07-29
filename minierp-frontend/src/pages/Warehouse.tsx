import { useState } from 'react';
import { Calendar, Eye, FileText } from 'lucide-react';
import { WarehouseInvoiceDetailModal } from '../components/WarehouseInvoiceDetailModal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { useInvoices } from '../hooks/useInvoices';
import { DocumentKind, InvoiceStatus, InvoiceType } from '../types';

export const Warehouse = () => {
  const { data: invoices, isLoading, isError } = useInvoices();
  const [detailId, setDetailId] = useState<string | null>(null);

  const pending = (invoices ?? []).filter(i => i.status === InvoiceStatus.PendingWarehouse);

  return (
    <div className="space-y-6">
      <PageHeader
        title="Depo Onayı"
        description="Onay bekleyen fatura ve irsaliyeleri inceleyin. Onayladığınızda stok güncellenir."
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Veriler yüklenirken hata oluştu!"
        emptyText="Onay bekleyen belge yok."
        searchPlaceholder="Belge no veya cari ara…"
        rows={pending}
        rowKey={inv => inv.id}
        columns={[
          {
            id: 'invoiceNumber',
            header: 'Belge No',
            searchValue: inv => inv.invoiceNumber,
            cell: inv => (
              <>
                <span className="flex items-center gap-2 font-mono font-medium text-slate-800">
                  <FileText size={16} className="text-slate-400" />
                  {inv.invoiceNumber}
                </span>
                {inv.externalInvoiceNumber && (
                  <span className="block text-xs text-slate-500 mt-1">
                    Tedarikçi: {inv.externalInvoiceNumber}
                  </span>
                )}
              </>
            ),
          },
          {
            id: 'date',
            header: 'Tarih',
            cell: inv => (
              <span className="flex items-center gap-1 text-slate-500">
                <Calendar size={14} />
                {new Date(inv.issueDate).toLocaleDateString('tr-TR')}
              </span>
            ),
          },
          {
            id: 'type',
            header: 'Tür',
            cell: inv => (
              <div className="flex flex-col gap-1">
                <StatusBadge tone={inv.type === InvoiceType.Sales ? 'blue' : 'emerald'}>
                  {inv.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                </StatusBadge>
                <StatusBadge tone={inv.documentKind === DocumentKind.Waybill ? 'amber' : 'slate'}>
                  {inv.documentKind === DocumentKind.Waybill ? 'İrsaliye' : 'Fatura'}
                </StatusBadge>
              </div>
            ),
          },
          {
            id: 'customer',
            header: 'Cari',
            searchValue: inv => inv.customerName,
            cell: inv => <span className="font-medium text-slate-900">{inv.customerName}</span>,
          },
          {
            id: 'lines',
            header: 'Kalem',
            cell: inv => `${inv.lines.length} kalem`,
          },
          {
            id: 'grandTotal',
            header: 'Genel Toplam',
            cell: inv => (
              <span className="font-bold text-slate-900">
                ₺{inv.grandTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
              </span>
            ),
          },
          {
            id: 'actions',
            header: 'İşlem',
            className: 'text-right',
            cell: inv => (
              <div className="flex justify-end">
                <button
                  type="button"
                  onClick={() => setDetailId(inv.id)}
                  className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-50 px-3 py-2 text-sm font-medium text-emerald-700 transition hover:bg-emerald-100"
                >
                  <Eye size={16} />
                  İncele / Onayla
                </button>
              </div>
            ),
          },
        ]}
      />

      <WarehouseInvoiceDetailModal invoiceId={detailId} onClose={() => setDetailId(null)} />
    </div>
  );
};
