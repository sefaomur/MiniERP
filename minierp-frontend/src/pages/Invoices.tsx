import { Trash2, Calendar, CheckCircle2, FileText, Receipt } from 'lucide-react';
import {
  useInvoices,
  useUpdateInvoiceStatus,
  useDeleteInvoice,
  useCreateInvoiceFromWaybill,
} from '../hooks/useInvoices';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { useToast, useConfirm } from '../components/feedback';
import { can } from '../auth/permissions';
import { InvoiceType, InvoiceStatus, DocumentKind } from '../types';

const statusLabels: Record<InvoiceStatus, { text: string; tone: 'slate' | 'blue' | 'emerald' | 'amber' }> = {
  [InvoiceStatus.Draft]: { text: 'Taslak', tone: 'slate' },
  [InvoiceStatus.Issued]: { text: 'Kesildi', tone: 'blue' },
  [InvoiceStatus.Paid]: { text: 'Ödendi', tone: 'emerald' },
  [InvoiceStatus.PendingWarehouse]: { text: 'Depo onayı bekliyor', tone: 'amber' },
};

export const Invoices = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const canDelete = can('invoiceDelete');
  const { data: invoices, isLoading, isError } = useInvoices();
  const statusMutation = useUpdateInvoiceStatus();
  const deleteMutation = useDeleteInvoice();
  const createFromWaybillMutation = useCreateInvoiceFromWaybill();

  const billedWaybillIds = new Set(
    (invoices ?? [])
      .map(i => i.sourceWaybillId)
      .filter((id): id is string => !!id)
  );

  const handleDelete = async (id: string, number: string) => {
    const ok = await confirm({
      title: 'Belgeyi sil',
      message: `${number} numaralı belgeyi silmek istediğinize emin misiniz? Bağlı stok hareketleri geri alınır.`,
      confirmLabel: 'Sil',
      tone: 'danger',
    });
    if (!ok) return;
    deleteMutation.mutate(id, {
      onError: err => toast.apiError(err, 'Belge silinirken bir hata oluştu.'),
    });
  };

  const handleCreateFromWaybill = async (waybillId: string, number: string, type: InvoiceType) => {
    const kind = type === InvoiceType.Purchase ? 'alış' : 'satış';
    const ok = await confirm({
      title: 'Fatura oluştur',
      message: `${number} irsaliyesinden ${kind} faturası oluşturulsun mu? Stok tekrar hareket etmez.`,
      confirmLabel: 'Oluştur',
      tone: 'primary',
    });
    if (!ok) return;
    createFromWaybillMutation.mutate(waybillId, {
      onError: err => toast.apiError(err, 'Fatura oluşturulurken bir hata oluştu.'),
    });
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Faturalandırma"
        description="Belgeler Satın Alma / Satış ekranlarından oluşur. Kesilmiş satış veya alış irsaliyesinden fatura oluşturabilir, durum güncelleyebilir veya silebilirsiniz."
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Veriler yüklenirken hata oluştu!"
        emptyText="Henüz fatura veya irsaliye yok. Satın Alma veya Satış ekranından belge oluşturun."
        searchPlaceholder="Belge no veya cari ara…"
        rows={invoices ?? []}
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
                {inv.sourceWaybillNumber && (
                  <span className="block text-xs text-slate-500 mt-1">
                    Kaynak irsaliye: {inv.sourceWaybillNumber}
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
                <Calendar size={14} /> {new Date(inv.issueDate).toLocaleDateString('tr-TR')}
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
              return <StatusBadge tone={st?.tone ?? 'slate'}>{st?.text ?? '-'}</StatusBadge>;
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

              return (
                <div className="flex justify-end gap-1">
                  {canBillFromWaybill && (
                    <button
                      onClick={() => handleCreateFromWaybill(inv.id, inv.invoiceNumber, inv.type)}
                      disabled={createFromWaybillMutation.isPending}
                      title="İrsaliyeden fatura oluştur"
                      className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50 disabled:opacity-50"
                    >
                      <Receipt size={16} />
                    </button>
                  )}
                  {inv.status === InvoiceStatus.Issued &&
                    inv.documentKind !== DocumentKind.Waybill &&
                    inv.paidAmount === 0 && (
                    <button
                      onClick={() => statusMutation.mutate({ id: inv.id, status: InvoiceStatus.Paid })}
                      title="Ödendi olarak işaretle (tahsilat kaydı oluşturmaz)"
                      className="rounded-lg p-1.5 text-emerald-600 hover:bg-emerald-50"
                    >
                      <CheckCircle2 size={16} />
                    </button>
                  )}
                  {canDelete && inv.status !== InvoiceStatus.Paid && inv.paidAmount === 0 && (
                    <button
                      onClick={() => handleDelete(inv.id, inv.invoiceNumber)}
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
    </div>
  );
};
