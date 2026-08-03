import { useState } from 'react';
import { Calendar, Eye, FileText } from 'lucide-react';
import { WarehouseInvoiceDetailModal } from '../components/WarehouseInvoiceDetailModal';
import { DocumentSourceChain } from '../components/DocumentSourceChain';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { useInvoices } from '../hooks/useInvoices';
import { DocumentKind, InvoiceStatus, InvoiceType } from '../types';

const kindLabel = (kind: DocumentKind) => {
  switch (kind) {
    case DocumentKind.Waybill:
      return { text: 'İrsaliye', tone: 'amber' as const };
    case DocumentKind.CreditNote:
      return { text: 'Alacak dekontu', tone: 'emerald' as const };
    case DocumentKind.DebitNote:
      return { text: 'Borç dekontu', tone: 'rose' as const };
    default:
      return { text: 'Fatura', tone: 'slate' as const };
  }
};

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
            searchValue: inv =>
              [
                inv.invoiceNumber,
                inv.externalInvoiceNumber,
                inv.sourceSalesOrderNumber,
                inv.sourcePurchaseOrderNumber,
                inv.sourceWaybillNumber,
              ]
                .filter(Boolean)
                .join(' '),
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
                <DocumentSourceChain doc={inv} />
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
            cell: inv => {
              const kind = kindLabel(inv.documentKind);
              return (
                <div className="flex flex-col gap-1">
                  <StatusBadge tone={inv.type === InvoiceType.Sales ? 'blue' : 'emerald'}>
                    {inv.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                  </StatusBadge>
                  <StatusBadge tone={kind.tone}>{kind.text}</StatusBadge>
                </div>
              );
            },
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
