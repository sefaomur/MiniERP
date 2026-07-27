import { useEffect, useMemo, useState } from 'react';
import { CheckCircle2 } from 'lucide-react';
import { Modal } from './Modal';
import { useInvoice, useApproveWarehouse } from '../hooks/useInvoices';
import { useProducts } from '../hooks/useProducts';
import { useWarehouses } from '../hooks/useWarehouses';
import { getErrorMessage } from '../services/api';
import { DocumentKind, InvoiceStatus, InvoiceType } from '../types';

interface WarehouseInvoiceDetailModalProps {
  invoiceId: string | null;
  onClose: () => void;
}

const money = (n: number) =>
  `₺${n.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}`;

export const WarehouseInvoiceDetailModal = ({ invoiceId, onClose }: WarehouseInvoiceDetailModalProps) => {
  const { data: invoice, isLoading, isError } = useInvoice(invoiceId);
  const { data: products } = useProducts();
  const { data: warehouses } = useWarehouses();
  const approveMutation = useApproveWarehouse();
  const [lotByLine, setLotByLine] = useState<Record<string, { lotNumber: string; expiryDate: string }>>({});
  const [warehouseId, setWarehouseId] = useState('');

  const defaultWarehouseId = useMemo(
    () => (warehouses ?? []).find(w => w.isDefault)?.id ?? (warehouses ?? [])[0]?.id ?? '',
    [warehouses]
  );

  useEffect(() => {
    if (defaultWarehouseId && !warehouseId) setWarehouseId(defaultWarehouseId);
  }, [defaultWarehouseId, warehouseId]);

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

  useEffect(() => {
    if (!invoice) return;
    const next: Record<string, { lotNumber: string; expiryDate: string }> = {};
    for (const line of invoice.lines) {
      if (invoice.type === InvoiceType.Purchase && productTrackLots(line.productId)) {
        next[line.id] = lotByLine[line.id] ?? { lotNumber: '', expiryDate: '' };
      }
    }
    setLotByLine(next);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- reset when invoice changes
  }, [invoice?.id, products]);

  const handleApprove = () => {
    if (!invoice) return;

    const lineLots =
      invoice.type === InvoiceType.Purchase
        ? invoice.lines
            .filter(l => productTrackLots(l.productId))
            .map(l => ({
              invoiceLineId: l.id,
              lotNumber: (lotByLine[l.id]?.lotNumber ?? '').trim(),
              expiryDate: lotByLine[l.id]?.expiryDate || null,
            }))
        : [];

    for (const lot of lineLots) {
      if (!lot.lotNumber) {
        alert('Lot takibi açık ürünler için lot numarası giriniz.');
        return;
      }
    }

    if (!window.confirm(`${invoice.invoiceNumber} numaralı belgeyi onaylayıp stok hareketini uygulamak istiyor musunuz?`)) {
      return;
    }
    approveMutation.mutate(
      { id: invoice.id, lineLots, warehouseId: warehouseId || null },
      {
        onSuccess: () => onClose(),
        onError: err => alert(getErrorMessage(err, 'Onay sırasında bir hata oluştu. Stok yetersiz olabilir.')),
      }
    );
  };

  const showLotColumn =
    invoice?.type === InvoiceType.Purchase &&
    invoice.lines.some(l => productTrackLots(l.productId));

  return (
    <Modal
      isOpen={!!invoiceId}
      onClose={onClose}
      title={invoice ? `Belge: ${invoice.invoiceNumber}` : 'Belge detayı'}
      maxWidthClass="max-w-4xl"
    >
      {isLoading && <div className="text-slate-500 py-6">Yükleniyor...</div>}
      {isError && <div className="text-red-500 py-6">Belge yüklenemedi.</div>}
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
                <span className={`px-2 py-0.5 rounded text-xs font-semibold ${
                  invoice.type === InvoiceType.Sales ? 'bg-blue-50 text-blue-700' : 'bg-emerald-50 text-emerald-700'
                }`}>
                  {invoice.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                </span>
                <span className={`px-2 py-0.5 rounded text-xs font-semibold ${
                  invoice.documentKind === DocumentKind.Waybill ? 'bg-amber-50 text-amber-700' : 'bg-slate-100 text-slate-600'
                }`}>
                  {invoice.documentKind === DocumentKind.Waybill ? 'İrsaliye' : 'Fatura'}
                </span>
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

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Depo</label>
            <select
              className="w-full border border-slate-300 rounded-lg px-3 py-2 bg-white"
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

          {invoice.type === InvoiceType.Sales && (
            <p className="text-xs text-slate-500">
              Lot takibi açık ürünlerde çıkış otomatik FEFO (önce SKT’si yakın lot) ile yapılır.
            </p>
          )}

          <div className="border border-slate-200 rounded-lg overflow-hidden">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-slate-700 border-b border-slate-200">
                <tr>
                  <th className="px-3 py-2 font-semibold">Ürün</th>
                  <th className="px-3 py-2 font-semibold text-right">Miktar</th>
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
                    <td className="px-3 py-2 text-right text-slate-700">{money(line.unitPrice)}</td>
                    <td className="px-3 py-2 text-right text-slate-700">{money(line.taxAmount)}</td>
                    <td className="px-3 py-2 text-right font-medium text-slate-900">{money(line.lineTotal)}</td>
                    {showLotColumn && (
                      <td className="px-3 py-2">
                        {productTrackLots(line.productId) ? (
                          <div className="flex flex-col gap-1 min-w-[9rem]">
                            <input
                              className="border rounded px-2 py-1 text-xs"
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
                              className="border rounded px-2 py-1 text-xs"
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

          <div className="flex flex-col items-end gap-1 text-sm">
            <div className="flex gap-6"><span className="text-slate-500">Ara toplam</span><span className="font-medium w-28 text-right">{money(invoice.subTotal)}</span></div>
            <div className="flex gap-6"><span className="text-slate-500">Vergi</span><span className="font-medium w-28 text-right">{money(invoice.taxTotal)}</span></div>
            <div className="flex gap-6 text-base"><span className="text-slate-800 font-semibold">Genel toplam</span><span className="font-bold w-28 text-right">{money(invoice.grandTotal)}</span></div>
          </div>

          <div className="pt-2 flex justify-end gap-2 border-t border-slate-100">
            <button type="button" onClick={onClose} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg">
              Kapat
            </button>
            {invoice.status === InvoiceStatus.PendingWarehouse && (
              <button
                type="button"
                onClick={handleApprove}
                disabled={approveMutation.isPending}
                className="inline-flex items-center gap-2 px-4 py-2 bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 disabled:opacity-50"
              >
                <CheckCircle2 size={18} />
                Onayla
              </button>
            )}
          </div>
        </div>
      )}
    </Modal>
  );
};
