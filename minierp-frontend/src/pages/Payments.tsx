import { useEffect, useMemo, useState } from 'react';
import { FileText, Plus, Trash2, Wallet } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { LoadingBlock } from '../components/LoadingBlock';
import { useToast, useConfirm } from '../components/feedback';
import { can } from '../auth/permissions';
import { useCustomers } from '../hooks/useCustomers';
import {
  useCreatePayment,
  useCustomerBalances,
  useCustomerStatement,
  useDeletePayment,
  useOpenInvoices,
  usePayments,
} from '../hooks/usePayments';
import {
  PaymentDirection,
  PaymentMethod,
  type CreatePaymentAllocationDto,
  type Payment,
} from '../types';

const money = (v: number) =>
  v.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 2 });

const methodLabels: Record<PaymentMethod, string> = {
  [PaymentMethod.Cash]: 'Nakit',
  [PaymentMethod.BankTransfer]: 'Havale/EFT',
  [PaymentMethod.CreditCard]: 'Kredi kartı',
  [PaymentMethod.Check]: 'Çek',
  [PaymentMethod.PromissoryNote]: 'Senet',
};

export const Payments = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const canManagePayments = can('paymentOps');
  const [tab, setTab] = useState<'records' | 'balances'>('records');
  const [isFormOpen, setFormOpen] = useState(false);
  const [statementCustomerId, setStatementCustomerId] = useState<string | null>(null);

  const { data: payments, isLoading, isError } = usePayments();
  const { data: balances, isLoading: balancesLoading, isError: balancesError } = useCustomerBalances();
  const deletePayment = useDeletePayment();

  const handleDelete = async (payment: Payment) => {
    const ok = await confirm({
      title: 'Kaydı sil',
      message: `${payment.paymentNumber} silinsin mi? Mahsuplar geri alınır.`,
      confirmLabel: 'Sil',
      tone: 'danger',
    });
    if (!ok) return;
    deletePayment.mutate(payment.id, { onError: err => toast.apiError(err) });
  };

  const receivable = (balances ?? []).filter(b => b.customerType === 1);
  const payable = (balances ?? []).filter(b => b.customerType === 2);

  return (
    <div className="space-y-6">
      <PageHeader
        title="Tahsilat / Ödeme"
        description={
          <>
            Kayıt, açık faturalara mahsup edilir; fatura tamamen kapandığında durumu otomatik “Ödendi” olur.
            Mahsup edilmeyen kısım cari avansı olarak kalır.
          </>
        }
        actions={
          canManagePayments ? (
            <button type="button" onClick={() => setFormOpen(true)} className="btn-primary">
              <Plus size={18} /> Yeni kayıt
            </button>
          ) : undefined
        }
      />

      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <SummaryCard
          title="Toplam alacak (müşteri)"
          amount={receivable.reduce((sum, b) => sum + Math.max(0, b.balance), 0)}
          detail={`${receivable.filter(b => b.balance > 0).length} cari`}
          tone="emerald"
        />
        <SummaryCard
          title="Toplam borç (tedarikçi)"
          amount={payable.reduce((sum, b) => sum + Math.max(0, b.balance), 0)}
          detail={`${payable.filter(b => b.balance > 0).length} cari`}
          tone="rose"
        />
      </div>

      <div className="flex gap-2 border-b border-slate-200">
        {(
          [
            ['records', 'Kayıtlar'],
            ['balances', 'Cari bakiyeler'],
          ] as const
        ).map(([key, label]) => (
          <button
            key={key}
            type="button"
            onClick={() => setTab(key)}
            className={`px-4 py-2 text-sm font-medium border-b-2 -mb-px ${
              tab === key
                ? 'border-blue-600 text-blue-700'
                : 'border-transparent text-slate-500 hover:text-slate-700'
            }`}
          >
            {label}
          </button>
        ))}
      </div>

      {tab === 'records' ? (
        <DataTable
          isLoading={isLoading}
          isError={isError}
          errorText="Kayıtlar yüklenirken hata oluştu."
          emptyText="Henüz kayıt yok."
          searchPlaceholder="Belge no veya cari ara…"
          rows={payments ?? []}
          rowKey={p => p.id}
          columns={[
            {
              id: 'document',
              header: 'Belge',
              searchValue: p => p.paymentNumber,
              cell: p => (
                <>
                  <div className="font-medium text-slate-900">{p.paymentNumber}</div>
                  <StatusBadge tone={p.direction === PaymentDirection.Incoming ? 'emerald' : 'rose'}>
                    {p.direction === PaymentDirection.Incoming ? 'Tahsilat' : 'Ödeme'}
                  </StatusBadge>
                </>
              ),
            },
            {
              id: 'customer',
              header: 'Cari',
              searchValue: p => p.customerName,
              cell: p => p.customerName,
            },
            {
              id: 'method',
              header: 'Yöntem',
              cell: p => (
                <>
                  {methodLabels[p.method]}
                  {p.referenceNumber && (
                    <div className="text-xs text-slate-400">{p.referenceNumber}</div>
                  )}
                </>
              ),
            },
            {
              id: 'date',
              header: 'Tarih',
              cell: p => new Date(p.paymentDate).toLocaleDateString('tr-TR'),
            },
            {
              id: 'amount',
              header: 'Tutar',
              className: 'text-right',
              cell: p => <span className="font-semibold text-slate-900">{money(p.amount)}</span>,
            },
            {
              id: 'allocated',
              header: 'Mahsup',
              className: 'text-right',
              cell: p => (
                <>
                  {money(p.allocatedAmount)}
                  {p.unallocatedAmount > 0 && (
                    <div className="text-xs text-amber-700">avans {money(p.unallocatedAmount)}</div>
                  )}
                </>
              ),
            },
            {
              id: 'invoices',
              header: 'Faturalar',
              cell: p => (
                <span className="text-xs">
                  {p.allocations.length === 0
                    ? <span className="text-slate-400">-</span>
                    : p.allocations.map(a => (
                        <div key={a.id || a.invoiceId}>
                          {a.invoiceNumber} · {money(a.amount)}
                        </div>
                      ))}
                </span>
              ),
            },
            {
              id: 'actions',
              header: 'İşlem',
              className: 'text-right',
              cell: p => (
                <div className="flex justify-end gap-1">
                  <button
                    type="button"
                    onClick={() => setStatementCustomerId(p.customerId)}
                    className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                    aria-label="Ekstre"
                    title="Ekstre"
                  >
                    <FileText size={16} />
                  </button>
                  {canManagePayments && (
                    <button
                      type="button"
                      onClick={() => handleDelete(p)}
                      disabled={deletePayment.isPending}
                      className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50 disabled:opacity-50"
                      aria-label="Sil"
                      title="Sil"
                    >
                      <Trash2 size={16} />
                    </button>
                  )}
                </div>
              ),
            },
          ]}
        />
      ) : (
        <DataTable
          isLoading={balancesLoading}
          isError={balancesError}
          errorText="Bakiyeler yüklenirken hata oluştu."
          emptyText="Bakiye kaydı yok."
          searchPlaceholder="Cari ara…"
          rows={balances ?? []}
          rowKey={b => b.customerId}
          columns={[
            {
              id: 'customer',
              header: 'Cari',
              searchValue: b => b.customerName,
              cell: b => <span className="font-medium text-slate-900">{b.customerName}</span>,
            },
            {
              id: 'type',
              header: 'Tür',
              cell: b => (b.customerType === 1 ? 'Müşteri' : 'Tedarikçi'),
            },
            {
              id: 'invoiced',
              header: 'Faturalanan',
              className: 'text-right',
              cell: b => money(b.totalInvoiced),
            },
            {
              id: 'paid',
              header: 'Tahsil/Ödenen',
              className: 'text-right',
              cell: b => money(b.totalPaid),
            },
            {
              id: 'balance',
              header: 'Bakiye',
              className: 'text-right',
              cell: b => (
                <span
                  className={`font-semibold ${
                    b.balance > 0
                      ? b.customerType === 1 ? 'text-emerald-700' : 'text-rose-700'
                      : 'text-slate-500'
                  }`}
                >
                  {money(b.balance)}
                </span>
              ),
            },
            {
              id: 'openInvoices',
              header: 'Açık fatura',
              className: 'text-right',
              cell: b => b.openInvoiceCount,
            },
            {
              id: 'actions',
              header: 'İşlem',
              className: 'text-right',
              cell: b => (
                <div className="flex justify-end">
                  <button
                    type="button"
                    onClick={() => setStatementCustomerId(b.customerId)}
                    className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                    aria-label="Ekstre"
                    title="Ekstre"
                  >
                    <FileText size={16} />
                  </button>
                </div>
              ),
            },
          ]}
        />
      )}

      <PaymentFormModal isOpen={isFormOpen} onClose={() => setFormOpen(false)} />
      <StatementModal
        customerId={statementCustomerId}
        onClose={() => setStatementCustomerId(null)}
      />
    </div>
  );
};

function SummaryCard({
  title,
  amount,
  detail,
  tone,
}: {
  title: string;
  amount: number;
  detail: string;
  tone: 'emerald' | 'rose';
}) {
  const toneClass = tone === 'emerald' ? 'text-emerald-700' : 'text-rose-700';
  return (
    <div className="bg-white shadow-sm rounded-xl border border-slate-200 p-5">
      <div className="flex items-center gap-2 text-sm text-slate-500">
        <Wallet size={16} /> {title}
      </div>
      <div className={`text-2xl font-bold mt-2 ${toneClass}`}>{money(amount)}</div>
      <div className="text-xs text-slate-400 mt-1">{detail}</div>
    </div>
  );
}

function PaymentFormModal({ isOpen, onClose }: { isOpen: boolean; onClose: () => void }) {
  const toast = useToast();
  const { data: customers } = useCustomers();
  const createPayment = useCreatePayment();

  const [direction, setDirection] = useState<PaymentDirection>(PaymentDirection.Incoming);
  const [customerId, setCustomerId] = useState('');
  const [method, setMethod] = useState<PaymentMethod>(PaymentMethod.BankTransfer);
  const [amount, setAmount] = useState(0);
  const [paymentDate, setPaymentDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [referenceNumber, setReferenceNumber] = useState('');
  const [description, setDescription] = useState('');
  const [autoAllocate, setAutoAllocate] = useState(true);
  const [manualAllocations, setManualAllocations] = useState<Record<string, number>>({});

  const { data: openInvoices } = useOpenInvoices(customerId || null, direction);

  const eligibleCustomers = useMemo(
    () => (customers ?? []).filter(c => c.type === (direction === PaymentDirection.Incoming ? 1 : 2)),
    [customers, direction]
  );

  useEffect(() => {
    setCustomerId('');
    setManualAllocations({});
  }, [direction]);

  useEffect(() => {
    setManualAllocations({});
  }, [customerId]);

  useEffect(() => {
    if (!isOpen) return;
    setDirection(PaymentDirection.Incoming);
    setCustomerId('');
    setMethod(PaymentMethod.BankTransfer);
    setAmount(0);
    const now = new Date();
    const y = now.getFullYear();
    const m = String(now.getMonth() + 1).padStart(2, '0');
    const d = String(now.getDate()).padStart(2, '0');
    setPaymentDate(`${y}-${m}-${d}`);
    setReferenceNumber('');
    setDescription('');
    setAutoAllocate(true);
    setManualAllocations({});
  }, [isOpen]);

  const manualTotal = Object.values(manualAllocations).reduce((sum, v) => sum + (v || 0), 0);
  const openTotal = (openInvoices ?? []).reduce((sum, i) => sum + i.remainingAmount, 0);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!customerId) {
      toast.error('Cari seçin.');
      return;
    }
    if (amount <= 0) {
      toast.error('Tutar 0’dan büyük olmalıdır.');
      return;
    }

    let allocations: CreatePaymentAllocationDto[] | null = null;
    if (!autoAllocate) {
      allocations = Object.entries(manualAllocations)
        .filter(([, value]) => value > 0)
        .map(([invoiceId, value]) => ({ invoiceId, amount: value }));
      if (manualTotal > amount) {
        toast.error('Mahsup toplamı belge tutarını aşamaz.');
        return;
      }
    }

    createPayment.mutate(
      {
        customerId,
        direction,
        method,
        amount,
        paymentDate: new Date(paymentDate).toISOString(),
        referenceNumber: referenceNumber.trim() || null,
        description: description.trim() || null,
        allocations,
      },
      {
        onSuccess: () => onClose(),
        onError: err => toast.apiError(err),
      }
    );
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title="Tahsilat / Ödeme kaydı" maxWidthClass="max-w-2xl">
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="field-label">İşlem</label>
            <select
              className="field-input"
              value={direction}
              onChange={e => setDirection(Number(e.target.value) as PaymentDirection)}
            >
              <option value={PaymentDirection.Incoming}>Tahsilat (müşteriden)</option>
              <option value={PaymentDirection.Outgoing}>Ödeme (tedarikçiye)</option>
            </select>
          </div>
          <div>
            <label className="field-label">Cari</label>
            <select
              required
              className="field-input"
              value={customerId}
              onChange={e => setCustomerId(e.target.value)}
            >
              <option value="">Seçiniz...</option>
              {eligibleCustomers.map(c => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </select>
          </div>
        </div>

        <div className="grid grid-cols-3 gap-4">
          <div>
            <label className="field-label">Tutar</label>
            <input
              type="number"
              min={0}
              step="0.01"
              required
              className="field-input"
              value={amount}
              onChange={e => setAmount(Number(e.target.value))}
            />
          </div>
          <div>
            <label className="field-label">Yöntem</label>
            <select
              className="field-input"
              value={method}
              onChange={e => setMethod(Number(e.target.value) as PaymentMethod)}
            >
              {Object.entries(methodLabels).map(([value, label]) => (
                <option key={value} value={value}>{label}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="field-label">Tarih</label>
            <input
              type="date"
              required
              className="field-input"
              value={paymentDate}
              onChange={e => setPaymentDate(e.target.value)}
            />
          </div>
        </div>

        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="field-label">Referans</label>
            <input
              type="text"
              placeholder="Havale no, çek no..."
              className="field-input"
              value={referenceNumber}
              onChange={e => setReferenceNumber(e.target.value)}
            />
          </div>
          <div>
            <label className="field-label">Açıklama</label>
            <input
              type="text"
              className="field-input"
              value={description}
              onChange={e => setDescription(e.target.value)}
            />
          </div>
        </div>

        <div className="border border-slate-200 rounded-lg p-4 space-y-3">
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              checked={autoAllocate}
              onChange={e => setAutoAllocate(e.target.checked)}
            />
            Otomatik mahsup (en eski faturadan başlayarak)
          </label>

          {customerId && (
            <p className="text-xs text-slate-500">
              Açık fatura kalanı toplamı: <strong>{money(openTotal)}</strong>
              {amount > openTotal && amount > 0 && (
                <> · {money(amount - openTotal)} avans olarak kalır.</>
              )}
            </p>
          )}

          {!autoAllocate && (
            (openInvoices ?? []).length === 0 ? (
              <p className="text-sm text-slate-500">Bu caride açık fatura yok.</p>
            ) : (
              <div className="space-y-2">
                {(openInvoices ?? []).map(inv => (
                  <div key={inv.id} className="flex items-center gap-3 text-sm">
                    <div className="flex-1">
                      <div className="font-medium text-slate-800">{inv.invoiceNumber}</div>
                      <div className="text-xs text-slate-400">
                        {new Date(inv.issueDate).toLocaleDateString('tr-TR')} · kalan {money(inv.remainingAmount)}
                      </div>
                    </div>
                    <input
                      type="number"
                      min={0}
                      max={inv.remainingAmount}
                      step="0.01"
                      className="field-input w-32 py-1 text-right"
                      value={manualAllocations[inv.id] ?? ''}
                      onChange={e =>
                        setManualAllocations(prev => ({ ...prev, [inv.id]: Number(e.target.value) }))
                      }
                    />
                  </div>
                ))}
                <div className="text-xs text-slate-500 text-right">
                  Mahsup toplamı: <strong>{money(manualTotal)}</strong>
                  {manualTotal > amount && <span className="text-red-600"> · tutarı aşıyor</span>}
                </div>
              </div>
            )
          )}
        </div>

        <ModalFormFooter
          onCancel={onClose}
          submitLabel="Kaydet"
          isSubmitting={createPayment.isPending}
        />
      </form>
    </Modal>
  );
}

function StatementModal({
  customerId,
  onClose,
}: {
  customerId: string | null;
  onClose: () => void;
}) {
  const { data, isLoading } = useCustomerStatement(customerId);

  return (
    <Modal
      isOpen={!!customerId}
      onClose={onClose}
      title={data ? `Cari ekstre: ${data.customerName}` : 'Cari ekstre'}
      maxWidthClass="max-w-3xl"
    >
      {isLoading || !data ? (
        <LoadingBlock rows={6} />
      ) : (
        <div className="space-y-4">
          <div className="grid grid-cols-3 gap-3 text-sm">
            <div className="bg-slate-50 rounded-lg p-3">
              <div className="text-slate-500">Borç (fatura)</div>
              <div className="font-semibold text-slate-800">{money(data.totalDebit)}</div>
            </div>
            <div className="bg-slate-50 rounded-lg p-3">
              <div className="text-slate-500">Alacak (tahsilat)</div>
              <div className="font-semibold text-slate-800">{money(data.totalCredit)}</div>
            </div>
            <div className="bg-slate-50 rounded-lg p-3">
              <div className="text-slate-500">Bakiye</div>
              <div className="font-semibold text-slate-900">{money(data.balance)}</div>
            </div>
          </div>

          <div className="card overflow-x-auto">
            <table className="w-full text-left text-sm text-slate-600">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
                <tr>
                  <th className="p-3 font-semibold">Tarih</th>
                  <th className="p-3 font-semibold">Belge</th>
                  <th className="p-3 font-semibold text-right">Borç</th>
                  <th className="p-3 font-semibold text-right">Alacak</th>
                  <th className="p-3 font-semibold text-right">Bakiye</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {data.lines.length === 0 ? (
                  <tr>
                    <td colSpan={5} className="p-6 text-center text-slate-500">Hareket yok.</td>
                  </tr>
                ) : (
                  data.lines.map((line, idx) => (
                    <tr key={`${line.documentNumber}-${idx}`}>
                      <td className="p-3">{new Date(line.date).toLocaleDateString('tr-TR')}</td>
                      <td className="p-3">
                        <div className="font-medium text-slate-800">{line.documentNumber}</div>
                        <div className="text-xs text-slate-400">{line.documentType}</div>
                      </td>
                      <td className="p-3 text-right">{line.debit > 0 ? money(line.debit) : '-'}</td>
                      <td className="p-3 text-right">{line.credit > 0 ? money(line.credit) : '-'}</td>
                      <td className="p-3 text-right font-medium text-slate-900">
                        {money(line.runningBalance)}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </Modal>
  );
}
