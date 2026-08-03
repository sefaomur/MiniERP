import { useEffect, useMemo, useState } from 'react';
import { Ban, CheckCircle2 } from 'lucide-react';
import { Modal } from './Modal';
import { StatusBadge } from './StatusBadge';
import { LoadingBlock } from './LoadingBlock';
import { DocumentSourceChain } from './DocumentSourceChain';
import { useInvoice, useApproveWarehouse, useRejectWarehouse } from '../hooks/useInvoices';
import { useProducts } from '../hooks/useProducts';
import { useWarehouses } from '../hooks/useWarehouses';
import { useToast, useConfirm } from './feedback';
import { DocumentKind, InvoiceStatus, InvoiceType } from '../types';

interface WarehouseInvoiceDetailModalProps {
  invoiceId: string | null;
  onClose: () => void;
}

const money = (n: number) =>
  `₺${n.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`;

export const WarehouseInvoiceDetailModal = ({ invoiceId, onClose }: WarehouseInvoiceDetailModalProps) => {
  const toast = useToast();
  const confirm = useConfirm();
  const { data: invoice, isLoading, isError } = useInvoice(invoiceId);
  const { data: products } = useProducts();
  const { data: warehouses } = useWarehouses();
  const approveMutation = useApproveWarehouse();
  const rejectMutation = useRejectWarehouse();
  const [lotByLine, setLotByLine] = useState<Record<string, { lotNumber: string; expiryDate: string }>>({});
  const [warehouseId, setWarehouseId] = useState('');
  const [acceptedByLine, setAcceptedByLine] = useState<Record<string, string>>({});
  const [discrepancyNote, setDiscrepancyNote] = useState('');
  const [isRejecting, setRejecting] = useState(false);
  const [rejectReason, setRejectReason] = useState('');

  const defaultWarehouseId = useMemo(
    () => (warehouses ?? []).find(w => w.isDefault)?.id ?? (warehouses ?? [])[0]?.id ?? '',
    [warehouses]
  );

  useEffect(() => {
    setLotByLine({});
    setAcceptedByLine({});
    setDiscrepancyNote('');
    setRejecting(false);
    setRejectReason('');
    setWarehouseId(defaultWarehouseId);
  }, [invoiceId, defaultWarehouseId]);

  const stockProducts = useMemo(() => {
    const list = [];
    for (const p of products ?? []) {
      if (p.variants?.length) list.push(...p.variants);
      else list.push(p);
    }
    return list;
  }, [products]);

  const productTrackLots = (productId: string) =>
    stockProducts.find(p => p.id === productId)?.trackLots === true;

  // Stok hareketi türü backend ile aynı: girişte lot zorunlu, çıkışta FEFO.
  const isStockCreditNote =
    !!invoice &&
    invoice.documentKind === DocumentKind.CreditNote &&
    !!invoice.affectsStock;
  const isPurchaseReceipt =
    !!invoice &&
    invoice.type === InvoiceType.Purchase &&
    (invoice.documentKind === DocumentKind.Invoice ||
      invoice.documentKind === DocumentKind.Waybill);
  /** Lot/SKT girişi gereken durum: alış mal kabulü veya satış mal iadesi (stok girişi). */
  const requiresLotEntry =
    isPurchaseReceipt ||
    (!!isStockCreditNote && invoice!.type === InvoiceType.Sales);
  /** Satış sevkiyatı veya alış iadesi: lot seçmeden FEFO. */
  const usesFefoIssue =
    (!!invoice &&
      invoice.type === InvoiceType.Sales &&
      (invoice.documentKind === DocumentKind.Invoice ||
        invoice.documentKind === DocumentKind.Waybill)) ||
    (!!isStockCreditNote && invoice!.type === InvoiceType.Purchase);

  useEffect(() => {
    if (!invoice) return;
    const next: Record<string, { lotNumber: string; expiryDate: string }> = {};
    for (const line of invoice.lines) {
      if (requiresLotEntry && productTrackLots(line.productId)) {
        next[line.id] = lotByLine[line.id] ?? { lotNumber: '', expiryDate: '' };
      }
    }
    setLotByLine(next);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- reset when invoice changes
  }, [invoice?.id, products, requiresLotEntry]);

  // Eksik/fazla kabul yalnızca alış mal kabulünde; iade ve satışta belge miktarı sabittir.
  const canAdjustQuantity = isPurchaseReceipt;

  const acceptedQuantity = (lineId: string, documented: number) => {
    const raw = acceptedByLine[lineId];
    if (raw === undefined || raw === '') return documented;
    const parsed = Number(raw);
    return Number.isFinite(parsed) ? parsed : documented;
  };

  const hasDiscrepancy = !!invoice && canAdjustQuantity &&
    invoice.lines.some(l => acceptedQuantity(l.id, l.quantity) !== l.quantity);

  const handleApprove = async () => {
    if (!invoice) return;

    const lineLots =
      requiresLotEntry || canAdjustQuantity
        ? invoice.lines
            .filter(
              l =>
                (requiresLotEntry && productTrackLots(l.productId)) ||
                (canAdjustQuantity &&
                  acceptedQuantity(l.id, l.quantity) !== l.quantity)
            )
            .map(l => ({
              invoiceLineId: l.id,
              lotNumber: (lotByLine[l.id]?.lotNumber ?? '').trim(),
              expiryDate: lotByLine[l.id]?.expiryDate || null,
              acceptedQuantity: canAdjustQuantity
                ? acceptedQuantity(l.id, l.quantity)
                : undefined,
            }))
        : [];

    for (const line of invoice.lines) {
      const accepted = acceptedQuantity(line.id, line.quantity);
      if (canAdjustQuantity && (!Number.isInteger(accepted) || accepted < 0)) {
        toast.error('Kabul miktarı 0 veya daha büyük bir tam sayı olmalıdır.');
        return;
      }
      if (requiresLotEntry && productTrackLots(line.productId) && accepted > 0) {
        if (!(lotByLine[line.id]?.lotNumber ?? '').trim()) {
          toast.error('Lot takibi açık ürünler için lot numarası giriniz.');
          return;
        }
        if (!(lotByLine[line.id]?.expiryDate ?? '').trim()) {
          toast.error('Lot takibi açık ürünler için SKT giriniz.');
          return;
        }
      }
    }

    if (hasDiscrepancy) {
      if (invoice.lines.every(l => acceptedQuantity(l.id, l.quantity) === 0)) {
        toast.error('Hiçbir kalem kabul edilmedi. Onay yerine belgeyi reddedin.');
        return;
      }
      if (discrepancyNote.trim().length < 3) {
        toast.error('Eksik/fazla kabul için açıklama zorunludur.');
        return;
      }
    }

    const ok = await confirm({
      title: 'Belgeyi onayla',
      message: hasDiscrepancy
        ? `${invoice.invoiceNumber} belgesi fiili kabul miktarlarıyla onaylanacak ve belge tutarları düzeltilecek. Devam edilsin mi?`
        : `${invoice.invoiceNumber} numaralı belgeyi onaylayıp stok hareketini uygulamak istiyor musunuz?`,
      confirmLabel: 'Onayla',
      tone: 'primary',
    });
    if (!ok) return;
    approveMutation.mutate(
      {
        id: invoice.id,
        lineLots,
        warehouseId: warehouseId || null,
        discrepancyNote: hasDiscrepancy ? discrepancyNote.trim() : null,
      },
      {
        onSuccess: () => onClose(),
        onError: err => toast.apiError(err, 'Onay sırasında bir hata oluştu. Stok yetersiz olabilir.'),
      }
    );
  };

  const handleReject = () => {
    if (!invoice) return;
    if (rejectReason.trim().length < 3) {
      toast.error('Ret gerekçesi en az 3 karakter olmalıdır.');
      return;
    }
    rejectMutation.mutate(
      { id: invoice.id, reason: rejectReason.trim() },
      {
        onSuccess: () => {
          toast.success(`${invoice.invoiceNumber} reddedildi; sipariş yeniden sevke açıldı.`);
          onClose();
        },
        onError: err => toast.apiError(err),
      }
    );
  };

  const showLotColumn =
    !!invoice &&
    requiresLotEntry &&
    invoice.lines.some(l => productTrackLots(l.productId));

  return (
    <Modal
      isOpen={!!invoiceId}
      onClose={onClose}
      title={invoice ? `Belge: ${invoice.invoiceNumber}` : 'Belge detayı'}
      maxWidthClass="max-w-4xl"
    >
      {isLoading && <LoadingBlock rows={6} />}
      {isError && <div className="alert-error">Belge yüklenemedi.</div>}
      {invoice && (
        <div className="space-y-5">
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-sm">
            <div>
              <div className="text-xs text-slate-500">Belge No</div>
              <div className="font-mono font-medium text-slate-900">{invoice.invoiceNumber}</div>
            </div>
            {invoice.externalInvoiceNumber && (
              <div>
                <div className="text-xs text-slate-500">Dış / Tedarikçi No</div>
                <div className="font-medium text-slate-900">{invoice.externalInvoiceNumber}</div>
              </div>
            )}
            <div>
              <div className="text-xs text-slate-500">Tarih</div>
              <div className="text-slate-900">{new Date(invoice.issueDate).toLocaleDateString('tr-TR')}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Tür</div>
              <div className="flex flex-wrap gap-1 mt-0.5">
                <StatusBadge tone={invoice.type === InvoiceType.Sales ? 'blue' : 'emerald'}>
                  {invoice.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                </StatusBadge>
                <StatusBadge
                  tone={
                    invoice.documentKind === DocumentKind.Waybill
                      ? 'amber'
                      : invoice.documentKind === DocumentKind.CreditNote
                        ? 'emerald'
                        : invoice.documentKind === DocumentKind.DebitNote
                          ? 'rose'
                          : 'slate'
                  }
                >
                  {invoice.documentKind === DocumentKind.Waybill
                    ? 'İrsaliye'
                    : invoice.documentKind === DocumentKind.CreditNote
                      ? 'Alacak dekontu'
                      : invoice.documentKind === DocumentKind.DebitNote
                        ? 'Borç dekontu'
                        : 'Fatura'}
                </StatusBadge>
              </div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Cari</div>
              <div className="font-medium text-slate-900">{invoice.customerName}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">Durum</div>
              <div className="text-slate-900">
                {invoice.status === InvoiceStatus.PendingWarehouse ? 'Depo onayı bekliyor' : String(invoice.status)}
              </div>
            </div>
            {invoice.description && (
              <div className="col-span-2 sm:col-span-3">
                <div className="text-xs text-slate-500">Açıklama</div>
                <div className="text-slate-800">{invoice.description}</div>
              </div>
            )}
          </div>

          <div className="rounded-lg border border-slate-100 bg-slate-50 px-3 py-2">
            <div className="text-xs font-semibold text-slate-600 mb-1">Kaynak zinciri</div>
            <DocumentSourceChain doc={invoice} compact />
          </div>

          <div>
            <label className="field-label">Depo</label>
            <select
              className="field-input"
              value={warehouseId}
              onChange={e => setWarehouseId(e.target.value)}
            >
              {(warehouses ?? []).filter(w => w.isActive).map(w => (
                <option key={w.id} value={w.id}>
                  {w.name}{w.isDefault ? ' (varsayılan)' : ''}
                </option>
              ))}
            </select>
          </div>

          {usesFefoIssue && (
            <p className="text-xs text-slate-500">
              Lot takibi açık ürünlerde çıkış otomatik FEFO (önce SKT’si yakın lot) ile yapılır.
            </p>
          )}
          {requiresLotEntry && (
            <p className="text-xs text-slate-500">
              Lot takibi açık ürünlerde stok girişi için lot numarası ve SKT zorunludur.
            </p>
          )}

          <div className="card overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-slate-700 border-b border-slate-200">
                <tr>
                  <th className="px-3 py-2 font-semibold">Ürün</th>
                  <th className="px-3 py-2 font-semibold text-right">Belge Miktarı</th>
                  {canAdjustQuantity && (
                    <th className="px-3 py-2 font-semibold text-right">Kabul Edilen</th>
                  )}
                  <th className="px-3 py-2 font-semibold text-right">Birim Fiyat</th>
                  <th className="px-3 py-2 font-semibold text-right">Vergi</th>
                  <th className="px-3 py-2 font-semibold text-right">Satır Toplam</th>
                  {showLotColumn && <th className="px-3 py-2 font-semibold">Lot / SKT</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {invoice.lines.map(line => (
                  <tr key={line.id}>
                    <td className="px-3 py-2 text-slate-900 font-medium">
                      {line.productName}
                      {productTrackLots(line.productId) && (
                        <span className="ml-2 text-[10px] uppercase font-bold text-violet-600">Lot</span>
                      )}
                    </td>
                    <td className="px-3 py-2 text-right text-slate-700">{line.quantity}</td>
                    {canAdjustQuantity && (
                      <td className="px-3 py-2 text-right">
                        <input
                          type="number"
                          min={0}
                          step={1}
                          aria-label={`${line.productName} kabul edilen miktar`}
                          className={`field-input px-2 py-1 text-xs w-24 text-right ${
                            acceptedQuantity(line.id, line.quantity) !== line.quantity
                              ? 'border-amber-400 bg-amber-50'
                              : ''
                          }`}
                          value={acceptedByLine[line.id] ?? String(line.quantity)}
                          onChange={e =>
                            setAcceptedByLine(prev => ({ ...prev, [line.id]: e.target.value }))
                          }
                        />
                      </td>
                    )}
                    <td className="px-3 py-2 text-right text-slate-700">{money(line.unitPrice)}</td>
                    <td className="px-3 py-2 text-right text-slate-700">{money(line.taxAmount)}</td>
                    <td className="px-3 py-2 text-right font-medium text-slate-900">{money(line.lineTotal)}</td>
                    {showLotColumn && (
                      <td className="px-3 py-2">
                        {productTrackLots(line.productId) ? (
                          <div className="flex flex-col gap-1 min-w-[9rem]">
                            <input
                              className="field-input px-2 py-1 text-xs"
                              placeholder="Lot no *"
                              value={lotByLine[line.id]?.lotNumber ?? ''}
                              onChange={e =>
                                setLotByLine(prev => ({
                                  ...prev,
                                  [line.id]: {
                                    lotNumber: e.target.value,
                                    expiryDate: prev[line.id]?.expiryDate ?? '',
                                  },
                                }))
                              }
                            />
                            <input
                              type="date"
                              className="field-input px-2 py-1 text-xs"
                              aria-label={`${line.productName} SKT`}
                              required
                              value={lotByLine[line.id]?.expiryDate ?? ''}
                              onChange={e =>
                                setLotByLine(prev => ({
                                  ...prev,
                                  [line.id]: {
                                    lotNumber: prev[line.id]?.lotNumber ?? '',
                                    expiryDate: e.target.value,
                                  },
                                }))
                              }
                            />
                            <span className="text-[10px] text-slate-400">SKT zorunlu</span>
                          </div>
                        ) : (
                          <span className="text-slate-400 text-xs">—</span>
                        )}
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {hasDiscrepancy && (
            <div className="rounded-lg border border-amber-200 bg-amber-50 p-3 space-y-2">
              <p className="text-sm text-amber-800">
                Fiili kabul belgeden farklı. Onayda kalem miktarları ve tutarlar kabul edilen
                miktara göre düzeltilir; kalan miktar sipariş üzerinde açık kalır.
              </p>
              <label className="field-label" htmlFor="discrepancy-note">
                Eksik/fazla kabul açıklaması
              </label>
              <input
                id="discrepancy-note"
                className="field-input"
                value={discrepancyNote}
                onChange={e => setDiscrepancyNote(e.target.value)}
                placeholder="Örn. 3 adet hasarlı geldi, tedarikçiye bildirildi"
              />
            </div>
          )}

          {isRejecting && (
            <div className="rounded-lg border border-rose-200 bg-rose-50 p-3 space-y-2">
              <p className="text-sm text-rose-800">
                Belge reddedilecek. Stok işlenmez, sipariş yeniden sevke açılır ve belge kalıcı
                olarak reddedilmiş kaydedilir.
              </p>
              <label className="field-label" htmlFor="reject-reason">
                Ret gerekçesi
              </label>
              <input
                id="reject-reason"
                className="field-input"
                value={rejectReason}
                onChange={e => setRejectReason(e.target.value)}
                placeholder="Örn. Ürünler hasarlı, tamamı iade edildi"
              />
            </div>
          )}

          <div className="flex flex-col items-end gap-1 text-sm">
            <div className="flex gap-6"><span className="text-slate-500">Ara toplam</span><span className="font-medium w-28 text-right">{money(invoice.subTotal)}</span></div>
            <div className="flex gap-6"><span className="text-slate-500">Vergi</span><span className="font-medium w-28 text-right">{money(invoice.taxTotal)}</span></div>
            <div className="flex gap-6 text-base"><span className="text-slate-800 font-semibold">Genel toplam</span><span className="font-bold w-28 text-right">{money(invoice.grandTotal)}</span></div>
          </div>

          <div className="pt-2 flex justify-end gap-2 border-t border-slate-100">
            <button type="button" onClick={onClose} className="btn-secondary">
              Kapat
            </button>
            {invoice.status === InvoiceStatus.PendingWarehouse && (
              isRejecting ? (
                <>
                  <button
                    type="button"
                    onClick={() => setRejecting(false)}
                    className="btn-secondary"
                  >
                    Vazgeç
                  </button>
                  <button
                    type="button"
                    onClick={handleReject}
                    disabled={rejectMutation.isPending}
                    className="btn-danger"
                  >
                    <Ban size={18} />
                    Reddet
                  </button>
                </>
              ) : (
                <>
                  <button
                    type="button"
                    onClick={() => setRejecting(true)}
                    className="btn-danger"
                  >
                    <Ban size={18} />
                    Reddet
                  </button>
                  <button
                    type="button"
                    onClick={handleApprove}
                    disabled={approveMutation.isPending}
                    className="btn-primary"
                  >
                    <CheckCircle2 size={18} />
                    Onayla
                  </button>
                </>
              )
            )}
          </div>
        </div>
      )}
    </Modal>
  );
};
