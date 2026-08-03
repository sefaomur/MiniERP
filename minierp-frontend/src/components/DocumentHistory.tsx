import { Calendar, ChevronDown, ChevronUp, Eye } from 'lucide-react';
import { useState } from 'react';
import { DataTable } from './DataTable';
import { StatusBadge } from './StatusBadge';
import { DocumentDetailModal } from './DocumentDetailModal';
import { DocumentSourceChain } from './DocumentSourceChain';
import { DocumentKind, InvoiceStatus, InvoiceType, type Invoice } from '../types';

interface DocumentHistoryProps {
  invoices: Invoice[];
  type: InvoiceType;
  title: string;
  isLoading?: boolean;
  isError?: boolean;
}

const kindLabel = (kind: DocumentKind) => {
  switch (kind) {
    case DocumentKind.Waybill:
      return 'İrsaliye';
    case DocumentKind.CreditNote:
      return 'Alacak dekontu';
    case DocumentKind.DebitNote:
      return 'Borç dekontu';
    default:
      return 'Fatura';
  }
};

const statusInfo = (status: InvoiceStatus): { text: string; tone: 'amber' | 'blue' | 'emerald' | 'slate' | 'rose' } => {
  switch (status) {
    case InvoiceStatus.PendingWarehouse:
      return { text: 'Depo onayı bekliyor', tone: 'amber' };
    case InvoiceStatus.Issued:
      return { text: 'Kesildi', tone: 'blue' };
    case InvoiceStatus.Paid:
      return { text: 'Ödendi', tone: 'emerald' };
    case InvoiceStatus.Cancelled:
      return { text: 'İptal edildi', tone: 'rose' };
    case InvoiceStatus.Rejected:
      return { text: 'Depo reddetti', tone: 'rose' };
    default:
      return { text: 'Taslak', tone: 'slate' };
  }
};

export const DocumentHistory = ({
  invoices,
  type,
  title,
  isLoading = false,
  isError = false,
}: DocumentHistoryProps) => {
  const [expanded, setExpanded] = useState(true);
  const [detailId, setDetailId] = useState<string | null>(null);
  const filtered = invoices.filter(i => i.type === type);

  return (
    <div className="card overflow-hidden">
      <button
        type="button"
        onClick={() => setExpanded(v => !v)}
        className="w-full flex items-center justify-between px-5 py-4 bg-slate-50 border-b border-slate-200 text-left"
      >
        <h2 className="text-lg font-bold text-slate-800">{title}</h2>
        {expanded ? <ChevronUp size={20} /> : <ChevronDown size={20} />}
      </button>

      {expanded && (
        <DataTable
          isLoading={isLoading}
          isError={isError}
          errorText="Belgeler yüklenirken hata oluştu."
          emptyText="Henüz kayıt yok."
          searchPlaceholder="Fatura no veya cari ara…"
          rows={filtered}
          rowKey={invoice => invoice.id}
          columns={[
            {
              id: 'date',
              header: 'Tarih',
              cell: invoice => (
                <span className="flex items-center gap-1 text-slate-500">
                  <Calendar size={14} />
                  {new Date(invoice.issueDate).toLocaleDateString('tr-TR')}
                </span>
              ),
            },
            {
              id: 'kind',
              header: 'Tür',
              cell: invoice => (
                <StatusBadge tone={invoice.documentKind === DocumentKind.Waybill ? 'amber' : 'blue'}>
                  {kindLabel(invoice.documentKind)}
                </StatusBadge>
              ),
            },
            {
              id: 'status',
              header: 'Durum',
              cell: invoice => {
                const st = statusInfo(invoice.status);
                return <StatusBadge tone={st.tone}>{st.text}</StatusBadge>;
              },
            },
            {
              id: 'invoiceNumber',
              header: 'Sistem No',
              searchValue: invoice =>
                [
                  invoice.invoiceNumber,
                  invoice.sourceSalesOrderNumber,
                  invoice.sourcePurchaseOrderNumber,
                  invoice.sourceWaybillNumber,
                  invoice.sourceInvoiceNumber,
                ]
                  .filter(Boolean)
                  .join(' '),
              cell: invoice => (
                <>
                  <span className="font-medium text-slate-900">{invoice.invoiceNumber}</span>
                  <DocumentSourceChain doc={invoice} />
                </>
              ),
            },
            ...(type === InvoiceType.Purchase
              ? [
                  {
                    id: 'externalInvoiceNumber',
                    header: 'Tedarikçi Belge No',
                    searchValue: (invoice: Invoice) => invoice.externalInvoiceNumber,
                    cell: (invoice: Invoice) => invoice.externalInvoiceNumber || '—',
                  },
                ]
              : []),
            {
              id: 'customer',
              header: 'Cari',
              searchValue: invoice => invoice.customerName,
              cell: invoice => invoice.customerName,
            },
            {
              id: 'lines',
              header: 'Satır',
              cell: invoice => invoice.lines.length,
            },
            {
              id: 'subTotal',
              header: 'Ara Toplam',
              cell: invoice => `₺${invoice.subTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`,
            },
            {
              id: 'taxTotal',
              header: 'Vergi',
              cell: invoice => `₺${invoice.taxTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`,
            },
            {
              id: 'grandTotal',
              header: 'Genel Toplam',
              cell: invoice => (
                <span className="font-bold text-slate-900">
                  ₺{invoice.grandTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
                </span>
              ),
            },
            {
              id: 'actions',
              header: '',
              className: 'text-right',
              cell: (invoice: Invoice) => (
                <button
                  type="button"
                  title="Görüntüle"
                  onClick={() => setDetailId(invoice.id)}
                  className="rounded-lg p-1.5 text-slate-600 hover:bg-slate-100"
                >
                  <Eye size={16} />
                </button>
              ),
            },
          ]}
        />
      )}

      <DocumentDetailModal invoiceId={detailId} onClose={() => setDetailId(null)} />
    </div>
  );
};
