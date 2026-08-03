import { useEffect, useMemo, useState } from 'react';
import { Trash2, Calendar, FileText, Receipt, Ban, Undo2, Eye } from 'lucide-react';
import {
  useInvoices,
  useDeleteInvoice,
  useCancelInvoice,
  useCreateInvoiceFromWaybill,
  usePreviewMatch,
} from '../hooks/useInvoices';
import { useCreateAdjustmentDocument } from '../hooks/useAdjustmentDocuments';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { Modal } from '../components/Modal';
import { DocumentDetailModal } from '../components/DocumentDetailModal';
import { DocumentSourceChain } from '../components/DocumentSourceChain';
import { useToast, useConfirm } from '../components/feedback';
import { can } from '../auth/permissions';
import {
  InvoiceType,
  InvoiceStatus,
  DocumentKind,
  ThreeWayMatchStatus,
  type CreateInvoiceFromWaybillDto,
  type Invoice,
  type ThreeWayMatchResult,
} from '../types';

type KindFilter = 'all' | 'waybill' | 'invoice' | 'note';

const statusLabels: Record<InvoiceStatus, { text: string; tone: 'slate' | 'blue' | 'emerald' | 'amber' | 'rose' }> = {
  [InvoiceStatus.Draft]: { text: 'Taslak', tone: 'slate' },
  [InvoiceStatus.Issued]: { text: 'Kesildi', tone: 'blue' },
  [InvoiceStatus.Paid]: { text: 'Ödendi', tone: 'emerald' },
  [InvoiceStatus.PendingWarehouse]: { text: 'Depo onayı bekliyor', tone: 'amber' },
  [InvoiceStatus.Cancelled]: { text: 'İptal edildi', tone: 'rose' },
  [InvoiceStatus.Rejected]: { text: 'Depo reddetti', tone: 'rose' },
};

const matchLabels: Partial<Record<ThreeWayMatchStatus, { text: string; tone: 'emerald' | 'amber' | 'slate' }>> = {
  [ThreeWayMatchStatus.Matched]: { text: 'Eşleşti', tone: 'emerald' },
  [ThreeWayMatchStatus.PriceVarianceAccepted]: { text: 'Fiyat sapması kabul', tone: 'amber' },
  [ThreeWayMatchStatus.QuantityVarianceAccepted]: { text: 'Miktar sapması', tone: 'amber' },
};

const documentKindLabel = (kind: DocumentKind) => {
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

const matchesKindFilter = (inv: Invoice, filter: KindFilter) => {
  if (filter === 'all') return true;
  if (filter === 'waybill') return inv.documentKind === DocumentKind.Waybill;
  if (filter === 'invoice') return inv.documentKind === DocumentKind.Invoice;
  return (
    inv.documentKind === DocumentKind.CreditNote || inv.documentKind === DocumentKind.DebitNote
  );
};

export const Invoices = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const canDelete = can('invoiceDelete');
  const { data: invoices, isLoading, isError } = useInvoices();
  const deleteMutation = useDeleteInvoice();
  const cancelMutation = useCancelInvoice();
  const createFromWaybillMutation = useCreateInvoiceFromWaybill();
  const createAdjustmentMutation = useCreateAdjustmentDocument();
  const [cancelTarget, setCancelTarget] = useState<Invoice | null>(null);
  const [billTarget, setBillTarget] = useState<Invoice | null>(null);
  const [adjustmentOpen, setAdjustmentOpen] = useState(false);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [kindFilter, setKindFilter] = useState<KindFilter>('all');

  const billedWaybillIds = new Set(
    (invoices ?? [])
      .map(i => i.sourceWaybillId)
      .filter((id): id is string => !!id)
  );

  const filteredInvoices = useMemo(
    () => (invoices ?? []).filter(inv => matchesKindFilter(inv, kindFilter)),
    [invoices, kindFilter]
  );

  const handleDelete = async (id: string, number: string) => {
    const ok = await confirm({
      title: 'Belgeyi sil',
      message: `${number} numaralı belge henüz depo onayı almadı ve stok hareketi yok. Silinsin mi?`,
      confirmLabel: 'Sil',
      tone: 'danger',
    });
    if (!ok) return;
    deleteMutation.mutate(id, {
      onError: err => toast.apiError(err, 'Belge silinirken bir hata oluştu.'),
    });
  };

  const handleCreateFromWaybill = async (waybill: Invoice) => {
    // Alış faturasında tedarikçinin gerçek fatura no/tarihi zorunlu → ayrı form.
    if (waybill.type === InvoiceType.Purchase) {
      setBillTarget(waybill);
      return;
    }

    const ok = await confirm({
      title: 'Fatura oluştur',
      message: `${waybill.invoiceNumber} irsaliyesinden satış faturası oluşturulsun mu? Stok tekrar hareket etmez.`,
      confirmLabel: 'Oluştur',
      tone: 'primary',
    });
    if (!ok) return;
    createFromWaybillMutation.mutate(
      { waybillId: waybill.id },
      { onError: err => toast.apiError(err, 'Fatura oluşturulurken bir hata oluştu.') }
    );
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Faturalandırma"
        description="Belgeler Satın Alma / Satış ekranlarından oluşur. İrsaliyeden fatura, iade ve fiyat farkı dekontu oluşturabilirsiniz."
        actions={
          <button
            type="button"
            onClick={() => setAdjustmentOpen(true)}
            className="inline-flex items-center gap-2 rounded-lg bg-slate-800 px-3 py-2 text-sm text-white hover:bg-slate-900"
          >
            <Undo2 size={16} />
            İade / Fiyat farkı
          </button>
        }
      />

      <div className="flex flex-wrap gap-2">
        {(
          [
            ['all', 'Tümü'],
            ['waybill', 'İrsaliye'],
            ['invoice', 'Fatura'],
            ['note', 'Dekont'],
          ] as const
        ).map(([value, label]) => (
          <button
            key={value}
            type="button"
            onClick={() => setKindFilter(value)}
            className={
              kindFilter === value
                ? 'rounded-lg bg-slate-800 px-3 py-1.5 text-sm text-white'
                : 'rounded-lg bg-slate-100 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-200'
            }
          >
            {label}
          </button>
        ))}
      </div>

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Veriler yüklenirken hata oluştu!"
        emptyText="Henüz fatura veya irsaliye yok. Satın Alma veya Satış ekranından belge oluşturun."
        searchPlaceholder="Belge no veya cari ara…"
        rows={filteredInvoices}
        rowKey={inv => inv.id}
        columns={[
          {
            id: 'invoiceNumber',
            header: 'Belge No',
            searchValue: inv =>
              [
                inv.invoiceNumber,
                inv.externalInvoiceNumber,
                inv.sourceWaybillNumber,
                inv.sourceSalesOrderNumber,
                inv.sourcePurchaseOrderNumber,
                inv.sourceInvoiceNumber,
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
            header: 'Tarih / Vade',
            cell: inv => (
              <span className="flex flex-col gap-0.5 text-slate-500 text-xs">
                <span className="flex items-center gap-1">
                  <Calendar size={14} /> {new Date(inv.issueDate).toLocaleDateString('tr-TR')}
                </span>
                {inv.dueDate && (
                  <span className="text-amber-700">
                    Vade {new Date(inv.dueDate).toLocaleDateString('tr-TR')}
                  </span>
                )}
              </span>
            ),
          },
          {
            id: 'type',
            header: 'Tür',
            cell: inv => {
              const kind = documentKindLabel(inv.documentKind);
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
              </span>
            ),
          },
          {
            id: 'status',
            header: 'Durum',
            cell: inv => {
              const st = statusLabels[inv.status];
              const match =
                inv.documentKind === DocumentKind.Invoice &&
                inv.type === InvoiceType.Purchase &&
                inv.matchStatus
                  ? matchLabels[inv.matchStatus]
                  : undefined;
              return (
                <div className="flex flex-col gap-1">
                  <StatusBadge tone={st?.tone ?? 'slate'}>{st?.text ?? '-'}</StatusBadge>
                  {match && <StatusBadge tone={match.tone}>{match.text}</StatusBadge>}
                </div>
              );
            },
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: inv => {
              const canBillFromWaybill =
                (inv.type === InvoiceType.Sales || inv.type === InvoiceType.Purchase) &&
                inv.documentKind === DocumentKind.Waybill &&
                inv.status === InvoiceStatus.Issued &&
                !billedWaybillIds.has(inv.id);

              const canCancel =
                inv.status !== InvoiceStatus.Cancelled &&
                inv.status !== InvoiceStatus.PendingWarehouse &&
                (inv.documentKind === DocumentKind.CreditNote
                  ? (inv.paidAmount ?? 0) <= (inv.appliedToSourceAmount ?? 0) + 0.001
                  : inv.paidAmount === 0);
              const canHardDelete =
                canDelete && inv.status === InvoiceStatus.PendingWarehouse && inv.paidAmount === 0;

              return (
                <div className="flex justify-end gap-1">
                  <button
                    type="button"
                    onClick={() => setDetailId(inv.id)}
                    title="Görüntüle"
                    className="rounded-lg p-1.5 text-slate-600 hover:bg-slate-100"
                  >
                    <Eye size={16} />
                  </button>
                  {canBillFromWaybill && (
                    <button
                      onClick={() => handleCreateFromWaybill(inv)}
                      disabled={createFromWaybillMutation.isPending}
                      title="İrsaliyeden fatura oluştur"
                      className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50 disabled:opacity-50"
                    >
                      <Receipt size={16} />
                    </button>
                  )}
                  {canCancel && (
                    <button
                      onClick={() => setCancelTarget(inv)}
                      title="Belgeyi iptal et (stok ters kayıtla geri alınır)"
                      className="rounded-lg p-1.5 text-amber-600 hover:bg-amber-50"
                    >
                      <Ban size={16} />
                    </button>
                  )}
                  {canHardDelete && (
                    <button
                      onClick={() => handleDelete(inv.id, inv.invoiceNumber)}
                      title="Sil (stok hareketi olmayan belge)"
                      className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                    >
                      <Trash2 size={16} />
                    </button>
                  )}
                </div>
              );
            },
          },
        ]}
      />

      <DocumentDetailModal invoiceId={detailId} onClose={() => setDetailId(null)} />

      <PurchaseBillingModal
        waybill={billTarget}
        isPending={createFromWaybillMutation.isPending}
        onClose={() => setBillTarget(null)}
        onSubmit={dto => {
          if (!billTarget) return;
          createFromWaybillMutation.mutate(
            { waybillId: billTarget.id, ...dto },
            {
              onSuccess: result => {
                const matchHint =
                  result.matchStatus === ThreeWayMatchStatus.PriceVarianceAccepted
                    ? ' (fiyat sapması gerekçeyle kabul edildi)'
                    : result.matchStatus === ThreeWayMatchStatus.Matched
                      ? ' (3-way match OK)'
                      : '';
                toast.success(
                  `Alış faturası oluşturuldu: ${result.invoiceNumber} (tedarikçi ${dto.externalInvoiceNumber})${matchHint}.`
                );
                setBillTarget(null);
              },
              onError: err => toast.apiError(err, 'Fatura oluşturulurken bir hata oluştu.'),
            }
          );
        }}
      />

      <CancelInvoiceModal
        invoice={cancelTarget}
        isPending={cancelMutation.isPending}
        onClose={() => setCancelTarget(null)}
        onCancelInvoice={reason => {
          if (!cancelTarget) return;
          cancelMutation.mutate(
            { id: cancelTarget.id, reason },
            {
              onSuccess: () => {
                toast.success(`${cancelTarget.invoiceNumber} iptal edildi; stok hareketleri ters kayıtla geri alındı.`);
                setCancelTarget(null);
              },
              onError: err => toast.apiError(err, 'Belge iptal edilirken bir hata oluştu.'),
            }
          );
        }}
      />

      <AdjustmentDocumentModal
        open={adjustmentOpen}
        invoices={invoices ?? []}
        isPending={createAdjustmentMutation.isPending}
        onClose={() => setAdjustmentOpen(false)}
        onSubmit={dto => {
          createAdjustmentMutation.mutate(dto, {
            onSuccess: result => {
              const hint = result.affectsStock
                ? ' Depo Onayı’ndan stok uygulayın.'
                : result.appliedToSourceAmount > 0
                  ? ` Kaynak faturaya ₺${result.appliedToSourceAmount.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} mahsup edildi.`
                  : '';
              toast.success(`${result.invoiceNumber} oluşturuldu.${hint}`);
              setAdjustmentOpen(false);
            },
            onError: err => toast.apiError(err, 'Dekont oluşturulurken bir hata oluştu.'),
          });
        }}
      />
    </div>
  );
};

type PurchaseBillingModalProps = {
  waybill: Invoice | null;
  isPending: boolean;
  onClose: () => void;
  onSubmit: (dto: CreateInvoiceFromWaybillDto) => void;
};

type EditableLine = { invoiceLineId: string; productName: string; quantity: number; unitPrice: number };

const PurchaseBillingModal = ({ waybill, isPending, onClose, onSubmit }: PurchaseBillingModalProps) => {
  const previewMatch = usePreviewMatch();
  const [externalInvoiceNumber, setExternalInvoiceNumber] = useState('');
  const [issueDate, setIssueDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [overrideReason, setOverrideReason] = useState('');
  const [lines, setLines] = useState<EditableLine[]>([]);
  const [match, setMatch] = useState<ThreeWayMatchResult | null>(null);

  useEffect(() => {
    if (!waybill) return;
    setExternalInvoiceNumber('');
    setIssueDate(new Date().toISOString().slice(0, 10));
    setOverrideReason('');
    setLines(
      waybill.lines.map(l => ({
        invoiceLineId: l.id,
        productName: l.productName,
        quantity: l.quantity,
        unitPrice: l.unitPrice,
      }))
    );
    setMatch(null);
  }, [waybill]);

  useEffect(() => {
    if (!waybill || lines.length === 0) return;
    const handle = window.setTimeout(() => {
      previewMatch.mutate(
        {
          waybillId: waybill.id,
          dto: {
            lines: lines.map(l => ({
              invoiceLineId: l.invoiceLineId,
              quantity: l.quantity,
              unitPrice: l.unitPrice,
            })),
          },
        },
        {
          onSuccess: setMatch,
          onError: () => setMatch(null),
        }
      );
    }, 300);
    return () => window.clearTimeout(handle);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- previewMatch.mutate identity değişebilir
  }, [waybill?.id, lines]);

  if (!waybill) return null;

  const hasPo = !!waybill.sourcePurchaseOrderId;
  const blocked = match?.hasBlockingVariance === true;
  const needsReason = match?.requiresOverrideReason === true;
  const canSubmit =
    !!externalInvoiceNumber.trim() &&
    !isPending &&
    !blocked &&
    (!needsReason || !!overrideReason.trim());

  return (
    <Modal isOpen onClose={onClose} title={`${waybill.invoiceNumber} irsaliyesini faturalandır`}>
      <div className="space-y-4 max-h-[80vh] overflow-y-auto">
        <p className="text-sm text-slate-600">
          Tedarikçi fatura no/tarihi ve kalem fiyatlarını girin. Miktar mal kabulle aynı olmalıdır;
          fiyat PO’dan saparsa gerekçe zorunludur. Stok tekrar hareket etmez.
        </p>

        {hasPo && waybill.sourcePurchaseOrderNumber && (
          <p className="text-xs text-slate-500">
            Kaynak sipariş: <span className="font-mono">{waybill.sourcePurchaseOrderNumber}</span>
          </p>
        )}

        <div>
          <label htmlFor="supplier-invoice-no" className="field-label">
            Tedarikçi fatura no <span className="text-rose-500">*</span>
          </label>
          <input
            id="supplier-invoice-no"
            className="field-input"
            value={externalInvoiceNumber}
            maxLength={64}
            autoFocus
            onChange={e => setExternalInvoiceNumber(e.target.value)}
            placeholder="Örn. ABC2026000001234"
          />
        </div>

        <div>
          <label htmlFor="supplier-invoice-date" className="field-label">Fatura tarihi</label>
          <input
            id="supplier-invoice-date"
            type="date"
            className="field-input"
            value={issueDate}
            onChange={e => setIssueDate(e.target.value)}
          />
        </div>

        <div className="border border-slate-200 rounded-lg overflow-hidden">
          <table className="w-full text-sm">
            <thead className="bg-slate-50 text-slate-600 text-left">
              <tr>
                <th className="px-3 py-2 font-medium">Ürün</th>
                <th className="px-3 py-2 font-medium w-24">Miktar</th>
                <th className="px-3 py-2 font-medium w-28">Birim fiyat</th>
                <th className="px-3 py-2 font-medium">Eşleşme</th>
              </tr>
            </thead>
            <tbody>
              {lines.map(line => {
                const mLine = match?.lines.find(l => l.invoiceLineId === line.invoiceLineId);
                return (
                  <tr key={line.invoiceLineId} className="border-t border-slate-100">
                    <td className="px-3 py-2 text-slate-800">{line.productName}</td>
                    <td className="px-3 py-2">
                      <input
                        type="number"
                        min={1}
                        className="field-input py-1"
                        value={line.quantity}
                        onChange={e => {
                          const quantity = Number(e.target.value) || 0;
                          setLines(prev =>
                            prev.map(l =>
                              l.invoiceLineId === line.invoiceLineId ? { ...l, quantity } : l
                            )
                          );
                        }}
                      />
                    </td>
                    <td className="px-3 py-2">
                      <input
                        type="number"
                        min={0}
                        step="0.01"
                        className="field-input py-1"
                        value={line.unitPrice}
                        onChange={e => {
                          const unitPrice = Number(e.target.value) || 0;
                          setLines(prev =>
                            prev.map(l =>
                              l.invoiceLineId === line.invoiceLineId ? { ...l, unitPrice } : l
                            )
                          );
                        }}
                      />
                    </td>
                    <td className="px-3 py-2 text-xs text-slate-500">
                      {mLine ? (
                        <span className={mLine.isBlocking ? 'text-rose-600' : mLine.note ? 'text-amber-700' : 'text-emerald-700'}>
                          {mLine.note ??
                            `PO ${mLine.orderedUnitPrice.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} · kabul ${mLine.receivedQuantity}`}
                        </span>
                      ) : (
                        '—'
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        {match && (
          <div
            className={`rounded-lg px-3 py-2 text-sm ${
              match.hasBlockingVariance
                ? 'bg-rose-50 text-rose-800'
                : match.requiresOverrideReason
                  ? 'bg-amber-50 text-amber-900'
                  : match.suggestedStatus === ThreeWayMatchStatus.NotApplicable
                    ? 'bg-slate-50 text-slate-600'
                    : 'bg-emerald-50 text-emerald-800'
            }`}
          >
            {match.summary}
            {match.purchaseOrderNumber && (
              <span className="block text-xs mt-1 opacity-80">Sipariş: {match.purchaseOrderNumber}</span>
            )}
          </div>
        )}

        {needsReason && (
          <div>
            <label htmlFor="match-override-reason" className="field-label">
              Fiyat sapması gerekçesi <span className="text-rose-500">*</span>
            </label>
            <textarea
              id="match-override-reason"
              className="field-input min-h-[72px]"
              value={overrideReason}
              maxLength={500}
              onChange={e => setOverrideReason(e.target.value)}
              placeholder="Örn. Kur farkı / güncel fiyat listesi"
            />
          </div>
        )}

        <div className="flex justify-end gap-2">
          <button type="button" onClick={onClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
            Vazgeç
          </button>
          <button
            type="button"
            disabled={!canSubmit}
            onClick={() =>
              onSubmit({
                externalInvoiceNumber: externalInvoiceNumber.trim(),
                issueDate,
                matchOverrideReason: needsReason ? overrideReason.trim() : null,
                lines: lines.map(l => ({
                  invoiceLineId: l.invoiceLineId,
                  quantity: l.quantity,
                  unitPrice: l.unitPrice,
                })),
              })
            }
            className="px-4 py-2 rounded-lg bg-brand-600 text-white hover:bg-brand-700 disabled:opacity-50"
          >
            Fatura oluştur
          </button>
        </div>
      </div>
    </Modal>
  );
};

type CancelInvoiceModalProps = {
  invoice: Invoice | null;
  isPending: boolean;
  onClose: () => void;
  onCancelInvoice: (reason: string) => void;
};

const CancelInvoiceModal = ({ invoice, isPending, onClose, onCancelInvoice }: CancelInvoiceModalProps) => {
  const [reason, setReason] = useState('');

  if (!invoice) return null;

  return (
    <Modal
      isOpen
      onClose={onClose}
      title={`${invoice.invoiceNumber} belgesini iptal et`}
    >
      <div className="space-y-4">
        <p className="text-sm text-slate-600">
          Belge silinmez; durumu <strong>İptal edildi</strong> olarak işaretlenir ve stok hareketleri
          ters kayıtla geri alınır. Kaynak sipariş varsa onaylı duruma döner.
        </p>

        <div>
          <label htmlFor="cancel-reason" className="field-label">
            İptal gerekçesi <span className="text-rose-500">*</span>
          </label>
          <textarea
            id="cancel-reason"
            className="field-input"
            rows={3}
            value={reason}
            maxLength={500}
            autoFocus
            onChange={e => setReason(e.target.value)}
            placeholder="Örn. Yanlış cariye kesildi"
          />
        </div>

        <div className="flex justify-end gap-2">
          <button type="button" onClick={onClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
            Vazgeç
          </button>
          <button
            type="button"
            disabled={!reason.trim() || isPending}
            onClick={() => onCancelInvoice(reason.trim())}
            className="px-4 py-2 rounded-lg bg-rose-600 text-white hover:bg-rose-700 disabled:opacity-50"
          >
            Belgeyi iptal et
          </button>
        </div>
      </div>
    </Modal>
  );
};

type AdjustmentDocumentModalProps = {
  open: boolean;
  invoices: Invoice[];
  isPending: boolean;
  onClose: () => void;
  onSubmit: (dto: {
    customerId: string;
    type: InvoiceType;
    documentKind: DocumentKind;
    sourceInvoiceId?: string | null;
    affectsStock: boolean;
    externalDocumentNumber?: string | null;
    description?: string | null;
    lines: { productId: string; quantity: number; unitPrice: number; taxes: [] }[];
  }) => void;
};

const AdjustmentDocumentModal = ({
  open,
  invoices,
  isPending,
  onClose,
  onSubmit,
}: AdjustmentDocumentModalProps) => {
  const eligibleSources = invoices.filter(
    i =>
      i.documentKind === DocumentKind.Invoice &&
      (i.status === InvoiceStatus.Issued || i.status === InvoiceStatus.Paid) &&
      i.remainingAmount >= 0
  );

  const [sourceId, setSourceId] = useState('');
  const [mode, setMode] = useState<'return' | 'credit' | 'debit'>('return');
  const [externalNo, setExternalNo] = useState('');
  const [description, setDescription] = useState('');
  const [lineQty, setLineQty] = useState(1);
  const [linePrice, setLinePrice] = useState(0);
  const [productId, setProductId] = useState('');

  const source = eligibleSources.find(i => i.id === sourceId) ?? null;

  useEffect(() => {
    if (!open) return;
    setSourceId('');
    setMode('return');
    setExternalNo('');
    setDescription('');
    setLineQty(1);
    setLinePrice(0);
    setProductId('');
  }, [open]);

  useEffect(() => {
    if (!source) {
      setProductId('');
      return;
    }
    const first = source.lines[0];
    setProductId(first?.productId ?? '');
    setLineQty(1);
    setLinePrice(first?.unitPrice ?? 0);
  }, [source]);

  if (!open) return null;

  const documentKind =
    mode === 'debit' ? DocumentKind.DebitNote : DocumentKind.CreditNote;
  const affectsStock = mode === 'return';
  const needsExternal = source?.type === InvoiceType.Purchase;
  const canSubmit =
    !!source &&
    !!productId &&
    lineQty > 0 &&
    linePrice >= 0 &&
    (!needsExternal || !!externalNo.trim()) &&
    !isPending;

  return (
    <Modal isOpen onClose={onClose} title="İade / Fiyat farkı dekontu">
      <div className="space-y-4">
        <p className="text-sm text-slate-600">
          Kaynak faturaya bağlı alacak/borç dekontu oluşturur. Mal iadesi depo onayı ister;
          fiyat farkı anında mahsup edilir.
        </p>

        <div>
          <label className="field-label" htmlFor="adj-source">Kaynak fatura</label>
          <select
            id="adj-source"
            className="field-input"
            value={sourceId}
            onChange={e => setSourceId(e.target.value)}
          >
            <option value="">Seçin…</option>
            {eligibleSources.map(inv => (
              <option key={inv.id} value={inv.id}>
                {inv.invoiceNumber} — {inv.customerName} (kalan ₺
                {inv.remainingAmount.toLocaleString('tr-TR', { minimumFractionDigits: 2 })})
              </option>
            ))}
          </select>
        </div>

        <div className="flex flex-wrap gap-2">
          {(
            [
              ['return', 'Mal iadesi'],
              ['credit', 'Fiyat farkı (alacak)'],
              ['debit', 'Fiyat farkı (borç)'],
            ] as const
          ).map(([value, label]) => (
            <button
              key={value}
              type="button"
              onClick={() => setMode(value)}
              className={`rounded-lg px-3 py-1.5 text-sm ${
                mode === value
                  ? 'bg-brand-600 text-white'
                  : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
              }`}
            >
              {label}
            </button>
          ))}
        </div>

        {source && (
          <>
            {needsExternal && (
              <div>
                <label className="field-label" htmlFor="adj-ext">
                  Tedarikçi belge no <span className="text-rose-500">*</span>
                </label>
                <input
                  id="adj-ext"
                  className="field-input"
                  value={externalNo}
                  onChange={e => setExternalNo(e.target.value)}
                />
              </div>
            )}

            <div>
              <label className="field-label" htmlFor="adj-product">Ürün</label>
              <select
                id="adj-product"
                className="field-input"
                value={productId}
                onChange={e => {
                  const id = e.target.value;
                  setProductId(id);
                  const line = source.lines.find(l => l.productId === id);
                  if (line) setLinePrice(line.unitPrice);
                }}
              >
                {source.lines.map(l => (
                  <option key={l.id} value={l.productId}>
                    {l.productName} (fatura {l.quantity} × {l.unitPrice})
                  </option>
                ))}
              </select>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="field-label" htmlFor="adj-qty">Miktar</label>
                <input
                  id="adj-qty"
                  type="number"
                  min={1}
                  className="field-input"
                  value={lineQty}
                  onChange={e => setLineQty(Number(e.target.value) || 0)}
                />
              </div>
              <div>
                <label className="field-label" htmlFor="adj-price">Birim fiyat</label>
                <input
                  id="adj-price"
                  type="number"
                  min={0}
                  step="0.01"
                  className="field-input"
                  value={linePrice}
                  onChange={e => setLinePrice(Number(e.target.value) || 0)}
                />
              </div>
            </div>

            <div>
              <label className="field-label" htmlFor="adj-desc">Açıklama</label>
              <input
                id="adj-desc"
                className="field-input"
                value={description}
                onChange={e => setDescription(e.target.value)}
                placeholder="İade / fiyat farkı gerekçesi"
              />
            </div>
          </>
        )}

        <div className="flex justify-end gap-2">
          <button type="button" onClick={onClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
            Vazgeç
          </button>
          <button
            type="button"
            disabled={!canSubmit}
            onClick={() => {
              if (!source) return;
              onSubmit({
                customerId: source.customerId,
                type: source.type,
                documentKind,
                sourceInvoiceId: source.id,
                affectsStock,
                externalDocumentNumber: needsExternal ? externalNo.trim() : null,
                description: description.trim() || null,
                lines: [
                  {
                    productId,
                    quantity: lineQty,
                    unitPrice: linePrice,
                    taxes: [],
                  },
                ],
              });
            }}
            className="px-4 py-2 rounded-lg bg-brand-600 text-white hover:bg-brand-700 disabled:opacity-50"
          >
            Dekont oluştur
          </button>
        </div>
      </div>
    </Modal>
  );
};
