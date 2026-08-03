import type { Invoice } from '../types';
import { DocumentKind } from '../types';

/** Belge kaynak zinciri için ortak alanlar (Invoice veya cari belge DTO). */
export type DocumentSourceFields = {
  documentKind?: DocumentKind;
  sourceSalesOrderNumber?: string | null;
  sourcePurchaseOrderNumber?: string | null;
  sourceWaybillNumber?: string | null;
  sourceInvoiceNumber?: string | null;
};

export function orderSourceNumber(doc: DocumentSourceFields): string | null {
  return doc.sourceSalesOrderNumber ?? doc.sourcePurchaseOrderNumber ?? null;
}

export function buildSourceChainSummary(doc: DocumentSourceFields): string | null {
  const parts: string[] = [];
  const order = orderSourceNumber(doc);
  if (order) parts.push(order);
  if (doc.sourceWaybillNumber) parts.push(doc.sourceWaybillNumber);
  if (doc.sourceInvoiceNumber) parts.push(doc.sourceInvoiceNumber);
  if (parts.length === 0) return null;
  // Zincir: sipariş → irsaliye → (kaynak) fatura; mevcut belge numarasını ekleme.
  return parts.join(' → ');
}

export function DocumentSourceChain({
  doc,
  compact = false,
}: {
  doc: DocumentSourceFields;
  compact?: boolean;
}) {
  const order = orderSourceNumber(doc);
  const hasAny =
    !!order || !!doc.sourceWaybillNumber || !!doc.sourceInvoiceNumber;
  const chain = buildSourceChainSummary(doc);

  if (!hasAny) {
    return (
      <span className={compact ? 'text-xs text-slate-400' : 'block text-xs text-slate-400 mt-1'}>
        Doğrudan belge
      </span>
    );
  }

  return (
    <div className={compact ? 'space-y-0.5' : 'mt-1 space-y-0.5'}>
      {order && (
        <span className="block text-xs text-blue-600">Sipariş · {order}</span>
      )}
      {doc.sourceWaybillNumber && (
        <span className="block text-xs text-slate-500">
          İrsaliye · {doc.sourceWaybillNumber}
        </span>
      )}
      {doc.sourceInvoiceNumber && (
        <span className="block text-xs text-slate-500">
          Kaynak fatura · {doc.sourceInvoiceNumber}
        </span>
      )}
      {chain && chain.includes('→') && (
        <span className="block text-[11px] text-slate-400">{chain}</span>
      )}
    </div>
  );
}

export function invoiceHasSourceOrder(inv: Pick<Invoice, 'sourceSalesOrderNumber' | 'sourcePurchaseOrderNumber'>) {
  return !!(inv.sourceSalesOrderNumber || inv.sourcePurchaseOrderNumber);
}
