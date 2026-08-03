import { Modal } from './Modal';
import { StatusBadge } from './StatusBadge';
import { LoadingBlock } from './LoadingBlock';
import { DocumentSourceChain } from './DocumentSourceChain';
import { useInvoice } from '../hooks/useInvoices';
import {
  DocumentKind,
  InvoiceStatus,
  InvoiceType,
  ThreeWayMatchStatus,
} from '../types';

interface DocumentDetailModalProps {
  invoiceId: string | null;
  onClose: () => void;
}

const money = (n: number) =>
  `₺${n.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`;

const statusLabels: Record<InvoiceStatus, { text: string; tone: 'slate' | 'blue' | 'emerald' | 'amber' | 'rose' }> = {
  [InvoiceStatus.Draft]: { text: 'Taslak', tone: 'slate' },
  [InvoiceStatus.Issued]: { text: 'Kesildi', tone: 'blue' },
  [InvoiceStatus.Paid]: { text: 'Ödendi', tone: 'emerald' },
  [InvoiceStatus.PendingWarehouse]: { text: 'Depo onayı bekliyor', tone: 'amber' },
  [InvoiceStatus.Cancelled]: { text: 'İptal edildi', tone: 'rose' },
  [InvoiceStatus.Rejected]: { text: 'Depo reddetti', tone: 'rose' },
};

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

const matchLabel = (status?: ThreeWayMatchStatus) => {
  switch (status) {
    case ThreeWayMatchStatus.Matched:
      return 'Eşleşti';
    case ThreeWayMatchStatus.PriceVarianceAccepted:
      return 'Fiyat sapması kabul';
    case ThreeWayMatchStatus.QuantityVarianceAccepted:
      return 'Miktar sapması';
    default:
      return null;
  }
};

export const DocumentDetailModal = ({ invoiceId, onClose }: DocumentDetailModalProps) => {
  const { data: invoice, isLoading, isError } = useInvoice(invoiceId);
  const kind = invoice ? kindLabel(invoice.documentKind) : null;
  const status = invoice ? statusLabels[invoice.status] : null;
  const match = invoice ? matchLabel(invoice.matchStatus) : null;

  return (
    <Modal
      isOpen={!!invoiceId}
      onClose={onClose}
      title={invoice ? `Belge: ${invoice.invoiceNumber}` : 'Belge detayı'}
      maxWidthClass="max-w-4xl"
    >
      {isLoading && <LoadingBlock rows={6} />}
      {isError && <div className="alert-error">Belge yüklenemedi.</div>}
      {invoice && kind && status && (
        <div className="space-y-5">
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-sm">
            <div>
              <div className="text-xs text-slate-500">Belge No</div>
              <div className="font-mono font-medium text-slate-900">{invoice.invoiceNumber}</div>
              {invoice.externalInvoiceNumber && (
                <div className="text-xs text-slate-500 mt-0.5">
                  Tedarikçi: {invoice.externalInvoiceNumber}
                </div>
              )}
            </div>
            <div>
              <div className="text-xs text-slate-500">Tür</div>
              <div className="flex flex-wrap gap-1 mt-0.5">
                <StatusBadge tone={invoice.type === InvoiceType.Sales ? 'blue' : 'emerald'}>
                  {invoice.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                </StatusBadge>
                <StatusBadge tone={kind.tone}>{kind.text}</StatusBadge>
              </div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Durum</div>
              <div className="flex flex-wrap gap-1 mt-0.5">
                <StatusBadge tone={status.tone}>{status.text}</StatusBadge>
                {match && <StatusBadge tone="amber">{match}</StatusBadge>}
              </div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Cari</div>
              <div className="font-medium text-slate-900">{invoice.customerName}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Tarih</div>
              <div className="text-slate-900">
                {new Date(invoice.issueDate).toLocaleDateString('tr-TR')}
              </div>
            </div>
            {invoice.dueDate && (
              <div>
                <div className="text-xs text-slate-500">Vade</div>
                <div className="text-slate-900">
                  {new Date(invoice.dueDate).toLocaleDateString('tr-TR')}
                </div>
              </div>
            )}
          </div>

          <div className="rounded-lg border border-slate-100 bg-slate-50 px-3 py-2">
            <div className="text-xs font-semibold text-slate-600 mb-1">Kaynak zinciri</div>
            <DocumentSourceChain doc={invoice} compact />
          </div>

          {(invoice.subTotal != null || invoice.grandTotal != null) && (
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-sm">
              <div>
                <div className="text-xs text-slate-500">Ara toplam</div>
                <div className="font-medium">{money(invoice.subTotal)}</div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Vergi</div>
                <div className="font-medium">{money(invoice.taxTotal)}</div>
              </div>
              <div>
                <div className="text-xs text-slate-500">Genel toplam</div>
                <div className="font-semibold text-slate-900">{money(invoice.grandTotal)}</div>
              </div>
              {invoice.documentKind !== DocumentKind.Waybill && (
                <div>
                  <div className="text-xs text-slate-500">Kalan</div>
                  <div className="font-medium">{money(invoice.remainingAmount)}</div>
                </div>
              )}
            </div>
          )}

          {invoice.description && (
            <div>
              <div className="text-xs text-slate-500 mb-1">Açıklama</div>
              <p className="text-sm text-slate-700">{invoice.description}</p>
            </div>
          )}

          {(invoice.matchNote || invoice.matchOverrideReason) && (
            <div className="rounded-lg border border-amber-100 bg-amber-50/60 px-3 py-2 text-sm text-amber-900">
              {invoice.matchNote && <div>Eşleşme: {invoice.matchNote}</div>}
              {invoice.matchOverrideReason && (
                <div>Gerekçe: {invoice.matchOverrideReason}</div>
              )}
            </div>
          )}

          {invoice.cancellationReason && (
            <div className="rounded-lg border border-rose-100 bg-rose-50/60 px-3 py-2 text-sm text-rose-800">
              İptal: {invoice.cancellationReason}
              {invoice.cancelledAt && (
                <span className="text-xs text-rose-600">
                  {' '}
                  ({new Date(invoice.cancelledAt).toLocaleString('tr-TR')})
                </span>
              )}
            </div>
          )}

          <div>
            <h3 className="text-sm font-semibold text-slate-700 mb-2">
              Kalemler ({invoice.lines.length})
            </h3>
            <div className="card overflow-x-auto">
              <table className="w-full text-sm">
                <thead className="bg-slate-50 border-b">
                  <tr>
                    <th className="px-3 py-2 text-left">Ürün</th>
                    <th className="px-3 py-2 text-right">Miktar</th>
                    <th className="px-3 py-2 text-right">Birim fiyat</th>
                    <th className="px-3 py-2 text-right">Vergi</th>
                    <th className="px-3 py-2 text-right">Satır toplam</th>
                  </tr>
                </thead>
                <tbody className="divide-y">
                  {invoice.lines.map(line => (
                    <tr key={line.id}>
                      <td className="px-3 py-2 font-medium text-slate-900">{line.productName}</td>
                      <td className="px-3 py-2 text-right">{line.quantity}</td>
                      <td className="px-3 py-2 text-right">{money(line.unitPrice)}</td>
                      <td className="px-3 py-2 text-right">{money(line.taxAmount)}</td>
                      <td className="px-3 py-2 text-right font-medium">{money(line.lineTotal)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="flex justify-end border-t border-slate-100 pt-4">
            <button type="button" className="btn-secondary" onClick={onClose}>
              Kapat
            </button>
          </div>
        </div>
      )}
    </Modal>
  );
};
