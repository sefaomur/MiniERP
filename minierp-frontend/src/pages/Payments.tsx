import { Fragment, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Ban, Eye, FileText, Plus, Wallet } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { LoadingBlock } from '../components/LoadingBlock';
import { useToast } from '../components/feedback';
import { can } from '../auth/permissions';
import { useCustomers } from '../hooks/useCustomers';
import {
  useAging,
  useCreatePayment,
  useCustomerBalances,
  useCustomerStatement,
  useCancelPayment,
  useOpenInvoices,
  usePayments,
} from '../hooks/usePayments';
import {
  useAccountReconciliations,
  useCreateReconciliation,
  useReconciliationPreview,
  useTreasuryAccounts,
} from '../hooks/useTreasury';
import {
  PaymentDirection,
  PaymentMethod,
  CustomerType,
  TreasuryAccountType,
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
  const navigate = useNavigate();
  const canManagePayments = can('paymentOps');
  const [tab, setTab] = useState<'records' | 'balances' | 'aging' | 'reconcile'>('records');
  const [isFormOpen, setFormOpen] = useState(false);
  const [statementCustomerId, setStatementCustomerId] = useState<string | null>(null);

  const { data: payments, isLoading, isError } = usePayments();
  const { data: balances, isLoading: balancesLoading, isError: balancesError } = useCustomerBalances();
  const cancelPayment = useCancelPayment();
  const [cancelTarget, setCancelTarget] = useState<Payment | null>(null);

  const receivable = (balances ?? []).filter(
    b => b.customerType === CustomerType.Customer || b.customerType === CustomerType.Both
  );
  const payable = (balances ?? []).filter(
    b => b.customerType === CustomerType.Supplier || b.customerType === CustomerType.Both
  );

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
          amount={receivable.reduce((sum, b) => sum + Math.max(0, b.receivableBalance), 0)}
          detail={`${receivable.filter(b => b.receivableBalance > 0).length} cari`}
          tone="emerald"
        />
        <SummaryCard
          title="Toplam borç (tedarikçi)"
          amount={payable.reduce((sum, b) => sum + Math.max(0, b.payableBalance), 0)}
          detail={`${payable.filter(b => b.payableBalance > 0).length} cari`}
          tone="rose"
        />
      </div>

      <div className="flex gap-2 border-b border-slate-200">
        {(
          [
            ['records', 'Kayıtlar'],
            ['balances', 'Cari bakiyeler'],
            ['aging', 'Yaşlandırma'],
            ['reconcile', 'Kasa/banka mutabakat'],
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

      {tab === 'records' && (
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
                  <StatusBadge
                    tone={
                      p.isCancelled
                        ? 'slate'
                        : p.direction === PaymentDirection.Incoming
                          ? 'emerald'
                          : 'rose'
                    }
                  >
                    {p.isCancelled
                      ? 'İptal'
                      : p.direction === PaymentDirection.Incoming
                        ? 'Tahsilat'
                        : 'Ödeme'}
                  </StatusBadge>
                  {p.isCancelled && p.cancellationReason && (
                    <div className="text-xs text-slate-400">{p.cancellationReason}</div>
                  )}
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
              header: 'Yöntem / Hesap',
              cell: p => (
                <>
                  {methodLabels[p.method]}
                  {p.accountName && <div className="text-xs text-slate-500">{p.accountName}</div>}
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
                  {canManagePayments && !p.isCancelled && (
                    <button
                      type="button"
                      onClick={() => setCancelTarget(p)}
                      disabled={cancelPayment.isPending}
                      className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50 disabled:opacity-50"
                      aria-label="İptal et"
                      title="İptal et (mahsuplar geri alınır)"
                    >
                      <Ban size={16} />
                    </button>
                  )}
                </div>
              ),
            },
          ]}
        />
      )}

      {tab === 'balances' && (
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
              cell: b =>
                b.customerType === CustomerType.Customer
                  ? 'Müşteri'
                  : b.customerType === CustomerType.Supplier
                    ? 'Tedarikçi'
                    : 'Her ikisi',
            },
            {
              id: 'receivable',
              header: 'Alacağımız',
              className: 'text-right',
              cell: b => (
                <span className={b.receivableBalance > 0 ? 'text-emerald-700' : 'text-slate-400'}>
                  {money(Math.max(0, b.receivableBalance))}
                </span>
              ),
            },
            {
              id: 'payable',
              header: 'Borcumuz',
              className: 'text-right',
              cell: b => (
                <span className={b.payableBalance > 0 ? 'text-rose-700' : 'text-slate-400'}>
                  {money(Math.max(0, b.payableBalance))}
                </span>
              ),
            },
            {
              id: 'balance',
              header: 'Bakiye',
              className: 'text-right',
              cell: b => (
                <span
                  className={`font-semibold ${
                    b.balance > 0
                      ? 'text-emerald-700'
                      : b.balance < 0
                        ? 'text-rose-700'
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
                <div className="flex justify-end gap-1">
                  <button
                    type="button"
                    onClick={() => navigate(`/customers/${b.customerId}`)}
                    className="rounded-lg p-1.5 text-slate-600 hover:bg-slate-100"
                    aria-label="Cari detayı"
                    title="Cari detayı"
                  >
                    <Eye size={16} />
                  </button>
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

      {tab === 'aging' && <AgingPanel />}

      {tab === 'reconcile' && <TreasuryReconciliationPanel canManage={canManagePayments} />}

      <PaymentFormModal isOpen={isFormOpen} onClose={() => setFormOpen(false)} />
      <StatementModal
        customerId={statementCustomerId}
        onClose={() => setStatementCustomerId(null)}
      />
      <CancelPaymentModal payment={cancelTarget} onClose={() => setCancelTarget(null)} />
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
  const { data: accounts } = useTreasuryAccounts(true);
  const createPayment = useCreatePayment();

  const [direction, setDirection] = useState<PaymentDirection>(PaymentDirection.Incoming);
  const [customerId, setCustomerId] = useState('');
  const [method, setMethod] = useState<PaymentMethod>(PaymentMethod.BankTransfer);
  const [accountId, setAccountId] = useState('');
  const [amount, setAmount] = useState(0);
  const [paymentDate, setPaymentDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [referenceNumber, setReferenceNumber] = useState('');
  const [description, setDescription] = useState('');
  const [autoAllocate, setAutoAllocate] = useState(true);
  const [manualAllocations, setManualAllocations] = useState<Record<string, number>>({});

  const { data: openInvoices } = useOpenInvoices(customerId || null, direction);

  const eligibleCustomers = useMemo(
    () =>
      (customers ?? []).filter(c =>
        direction === PaymentDirection.Incoming
          ? c.type === CustomerType.Customer || c.type === CustomerType.Both
          : c.type === CustomerType.Supplier || c.type === CustomerType.Both
      ),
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
    setAccountId('');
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

  useEffect(() => {
    if (!accounts?.length) return;
    const preferred =
      method === PaymentMethod.Cash
        ? accounts.find(a => a.type === TreasuryAccountType.Cash)
        : accounts.find(a => a.type === TreasuryAccountType.Bank);
    setAccountId(prev => prev || preferred?.id || accounts[0].id);
  }, [accounts, method]);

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
        accountId: accountId || null,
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

        <div className="grid grid-cols-2 gap-4 md:grid-cols-4">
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
              onChange={e => {
                setMethod(Number(e.target.value) as PaymentMethod);
                setAccountId('');
              }}
            >
              {Object.entries(methodLabels).map(([value, label]) => (
                <option key={value} value={value}>{label}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="field-label">Kasa / Banka</label>
            <select
              className="field-input"
              value={accountId}
              onChange={e => setAccountId(e.target.value)}
              required
            >
              <option value="">Seçin…</option>
              {(accounts ?? []).map(a => (
                <option key={a.id} value={a.id}>
                  {a.name} ({a.type === TreasuryAccountType.Cash ? 'Kasa' : 'Banka'})
                </option>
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

function CancelPaymentModal({
  payment,
  onClose,
}: {
  payment: Payment | null;
  onClose: () => void;
}) {
  const toast = useToast();
  const cancelPayment = useCancelPayment();
  const [reason, setReason] = useState('');

  useEffect(() => {
    if (payment) setReason('');
  }, [payment]);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!payment) return;
    if (reason.trim().length < 3) {
      toast.error('İptal gerekçesi en az 3 karakter olmalıdır.');
      return;
    }
    cancelPayment.mutate(
      { id: payment.id, reason: reason.trim() },
      {
        onSuccess: () => {
          toast.success(`${payment.paymentNumber} iptal edildi.`);
          onClose();
        },
        onError: err => toast.apiError(err),
      },
    );
  };

  return (
    <Modal isOpen={!!payment} onClose={onClose} title="Kaydı iptal et">
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="rounded-lg bg-amber-50 border border-amber-200 p-3 text-sm text-amber-800">
          {payment?.paymentNumber} iptal edilecek. Mali kayıt silinmez; mahsuplar geri alınır ve
          ilgili faturalar tekrar açık duruma döner.
        </div>
        <div>
          <label className="field-label" htmlFor="cancel-reason">
            İptal gerekçesi
          </label>
          <textarea
            id="cancel-reason"
            className="field-input"
            rows={3}
            value={reason}
            onChange={e => setReason(e.target.value)}
            placeholder="Örn. Yanlış cariye kaydedildi"
            required
          />
        </div>
        <ModalFormFooter
          onCancel={onClose}
          submitLabel="İptal et"
          isSubmitting={cancelPayment.isPending}
        />
      </form>
    </Modal>
  );
}

function AgingPanel() {
  const [direction, setDirection] = useState<PaymentDirection>(PaymentDirection.Incoming);
  const [asOf, setAsOf] = useState(() => new Date().toISOString().slice(0, 10));
  const [expanded, setExpanded] = useState<string | null>(null);

  const { data, isLoading, isError } = useAging(direction, asOf);
  const isReceivable = direction === PaymentDirection.Incoming;
  const buckets = data?.buckets ?? [];
  const oldestBucket = buckets.length > 0 ? buckets[buckets.length - 1] : undefined;
  const overduePercent =
    data && data.total > 0 ? Math.round((data.overdueTotal / data.total) * 100) : 0;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <div>
          <label className="field-label">Yaşlandırma türü</label>
          <select
            className="field-input"
            value={direction}
            onChange={e => {
              setDirection(Number(e.target.value) as PaymentDirection);
              setExpanded(null);
            }}
          >
            <option value={PaymentDirection.Incoming}>Alacak (müşteri faturaları)</option>
            <option value={PaymentDirection.Outgoing}>Borç (tedarikçi faturaları)</option>
          </select>
        </div>
        <div>
          <label className="field-label">Baz tarih</label>
          <input type="date" className="field-input" value={asOf} onChange={e => setAsOf(e.target.value)} />
        </div>
      </div>

      <p className="text-sm text-slate-500">
        Vade tarihi olmayan belgeler için belge tarihi esas alınır. Tutarlar faturanın kalanıdır;
        kısmi tahsilat/ödeme düşülmüştür.
      </p>

      {isLoading && <LoadingBlock />}
      {isError && (
        <div className="rounded-lg bg-rose-50 border border-rose-200 p-3 text-sm text-rose-700">
          Yaşlandırma raporu alınamadı.
        </div>
      )}

      {data && (
        <>
          <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
            <SummaryCard
              title={isReceivable ? 'Toplam açık alacak' : 'Toplam açık borç'}
              amount={data.total}
              detail={`${data.customers.length} cari`}
              tone={isReceivable ? 'emerald' : 'rose'}
            />
            <SummaryCard
              title="Vadesi geçen"
              amount={data.overdueTotal}
              detail={`toplamın %${overduePercent}'i`}
              tone="rose"
            />
            <SummaryCard
              title="90+ gün gecikmiş"
              amount={oldestBucket?.amount ?? 0}
              detail={`${oldestBucket?.invoiceCount ?? 0} fatura`}
              tone="rose"
            />
          </div>

          <div className="grid grid-cols-2 md:grid-cols-5 gap-3">
            {buckets.map((bucket, index) => (
              <div
                key={bucket.label}
                className={`rounded-xl border p-3 ${
                  index === 0 ? 'border-slate-200 bg-white' : 'border-amber-200 bg-amber-50/50'
                }`}
              >
                <div className="text-xs text-slate-500">{bucket.label}</div>
                <div className="text-lg font-semibold text-slate-900 mt-1">{money(bucket.amount)}</div>
                <div className="text-xs text-slate-400">{bucket.invoiceCount} fatura</div>
              </div>
            ))}
          </div>

          <div className="bg-white border border-slate-200 rounded-xl overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-slate-600">
                <tr>
                  <th className="px-3 py-2 text-left">Cari</th>
                  {buckets.map(bucket => (
                    <th key={bucket.label} className="px-3 py-2 text-right whitespace-nowrap">
                      {bucket.label}
                    </th>
                  ))}
                  <th className="px-3 py-2 text-right">Toplam</th>
                </tr>
              </thead>
              <tbody>
                {data.customers.length === 0 ? (
                  <tr>
                    <td colSpan={buckets.length + 2} className="px-3 py-6 text-center text-slate-500">
                      Açık {isReceivable ? 'alacak' : 'borç'} yok.
                    </td>
                  </tr>
                ) : (
                  data.customers.map(customer => (
                    <Fragment key={customer.customerId}>
                      <tr
                        className="border-t border-slate-100 cursor-pointer hover:bg-slate-50"
                        onClick={() =>
                          setExpanded(expanded === customer.customerId ? null : customer.customerId)
                        }
                      >
                        <td className="px-3 py-2 font-medium text-slate-900">
                          {customer.customerName}
                          <span className="ml-2 text-xs text-slate-400">
                            {customer.invoices.length} fatura
                          </span>
                        </td>
                        {customer.bucketAmounts.map((amount, index) => (
                          <td
                            key={index}
                            className={`px-3 py-2 text-right ${
                              amount === 0
                                ? 'text-slate-300'
                                : index === 0
                                  ? 'text-slate-700'
                                  : index >= 3
                                    ? 'text-rose-700 font-medium'
                                    : 'text-amber-700'
                            }`}
                          >
                            {amount === 0 ? '–' : money(amount)}
                          </td>
                        ))}
                        <td className="px-3 py-2 text-right font-semibold text-slate-900">
                          {money(customer.total)}
                        </td>
                      </tr>
                      {expanded === customer.customerId &&
                        customer.invoices.map(invoice => (
                          <tr key={invoice.invoiceId} className="bg-slate-50/60 text-xs">
                            <td className="px-3 py-1.5 pl-8">
                              <span className="font-mono">{invoice.invoiceNumber}</span>
                              {invoice.externalInvoiceNumber && (
                                <span className="text-slate-400"> · {invoice.externalInvoiceNumber}</span>
                              )}
                            </td>
                            <td colSpan={buckets.length - 1} className="px-3 py-1.5 text-slate-500">
                              vade{' '}
                              {new Date(invoice.dueDate ?? invoice.issueDate).toLocaleDateString('tr-TR')}
                              {invoice.daysOverdue > 0 && (
                                <span className="text-rose-700"> · {invoice.daysOverdue} gün gecikme</span>
                              )}
                            </td>
                            <td className="px-3 py-1.5 text-right text-slate-500">
                              {invoice.paidAmount > 0 && `${money(invoice.paidAmount)} tahsil`}
                            </td>
                            <td className="px-3 py-1.5 text-right font-medium text-slate-800">
                              {money(invoice.remainingAmount)}
                            </td>
                          </tr>
                        ))}
                    </Fragment>
                  ))
                )}
              </tbody>
              {data.customers.length > 0 && (
                <tfoot className="bg-slate-50 font-semibold text-slate-900">
                  <tr>
                    <td className="px-3 py-2">Genel toplam</td>
                    {buckets.map(bucket => (
                      <td key={bucket.label} className="px-3 py-2 text-right">
                        {money(bucket.amount)}
                      </td>
                    ))}
                    <td className="px-3 py-2 text-right">{money(data.total)}</td>
                  </tr>
                </tfoot>
              )}
            </table>
          </div>
        </>
      )}
    </div>
  );
}

function TreasuryReconciliationPanel({ canManage }: { canManage: boolean }) {
  const toast = useToast();
  const { data: accounts } = useTreasuryAccounts(true);
  const [accountId, setAccountId] = useState('');
  const monthStart = () => {
    const n = new Date();
    return `${n.getFullYear()}-${String(n.getMonth() + 1).padStart(2, '0')}-01`;
  };
  const today = () => new Date().toISOString().slice(0, 10);
  const [periodStart, setPeriodStart] = useState(monthStart);
  const [periodEnd, setPeriodEnd] = useState(today);
  const [expected, setExpected] = useState(0);
  const [notes, setNotes] = useState('');
  const [force, setForce] = useState(false);

  useEffect(() => {
    if (accounts?.length && !accountId) setAccountId(accounts[0].id);
  }, [accounts, accountId]);

  const { data: preview, isFetching } = useReconciliationPreview(
    accountId || null,
    periodStart,
    periodEnd,
    !!accountId
  );
  const { data: history } = useAccountReconciliations(accountId || null);
  const createRecon = useCreateReconciliation();

  const diff = preview ? expected - preview.systemClosingBalance : 0;

  return (
    <div className="space-y-4">
      <div className="bg-white border border-slate-200 rounded-xl p-4 grid gap-3 md:grid-cols-4">
        <div>
          <label className="field-label">Hesap</label>
          <select className="field-input" value={accountId} onChange={e => setAccountId(e.target.value)}>
            {(accounts ?? []).map(a => (
              <option key={a.id} value={a.id}>
                {a.name} · bakiye {money(a.balance)}
              </option>
            ))}
          </select>
        </div>
        <div>
          <label className="field-label">Dönem başı</label>
          <input type="date" className="field-input" value={periodStart} onChange={e => setPeriodStart(e.target.value)} />
        </div>
        <div>
          <label className="field-label">Dönem sonu</label>
          <input type="date" className="field-input" value={periodEnd} onChange={e => setPeriodEnd(e.target.value)} />
        </div>
        <div>
          <label className="field-label">Ekstre kapanış</label>
          <input
            type="number"
            step="0.01"
            className="field-input"
            value={expected}
            onChange={e => setExpected(Number(e.target.value))}
          />
        </div>
      </div>

      {preview && (
        <div className="bg-white border border-slate-200 rounded-xl p-4 space-y-3">
          <div className="grid grid-cols-2 md:grid-cols-4 gap-3 text-sm">
            <div>
              <div className="text-slate-500">Açılış</div>
              <div className="font-semibold">{money(preview.openingBalance)}</div>
            </div>
            <div>
              <div className="text-slate-500">Dönem net</div>
              <div className="font-semibold">{money(preview.periodNet)}</div>
            </div>
            <div>
              <div className="text-slate-500">Sistem kapanış</div>
              <div className="font-semibold">{money(preview.systemClosingBalance)}</div>
            </div>
            <div>
              <div className="text-slate-500">Fark</div>
              <div className={`font-semibold ${Math.abs(diff) < 0.01 ? 'text-emerald-700' : 'text-rose-700'}`}>
                {money(diff)}
              </div>
            </div>
          </div>

          <div className="overflow-x-auto max-h-56 border border-slate-100 rounded-lg">
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-left text-slate-600">
                <tr>
                  <th className="px-3 py-2">Tarih</th>
                  <th className="px-3 py-2">Belge</th>
                  <th className="px-3 py-2">Cari</th>
                  <th className="px-3 py-2 text-right">Tutar</th>
                </tr>
              </thead>
              <tbody>
                {preview.movements.length === 0 ? (
                  <tr>
                    <td colSpan={4} className="px-3 py-4 text-slate-500 text-center">
                      {isFetching ? 'Yükleniyor…' : 'Dönemde hareket yok.'}
                    </td>
                  </tr>
                ) : (
                  preview.movements.map(m => (
                    <tr key={m.paymentId} className="border-t border-slate-100">
                      <td className="px-3 py-1.5">{new Date(m.paymentDate).toLocaleDateString('tr-TR')}</td>
                      <td className="px-3 py-1.5 font-mono text-xs">{m.paymentNumber}</td>
                      <td className="px-3 py-1.5">{m.customerName}</td>
                      <td className={`px-3 py-1.5 text-right ${m.signedAmount >= 0 ? 'text-emerald-700' : 'text-rose-700'}`}>
                        {money(m.signedAmount)}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>

          {canManage && (
            <div className="space-y-2 border-t border-slate-100 pt-3">
              {Math.abs(diff) >= 0.01 && (
                <>
                  <label className="flex items-center gap-2 text-sm text-slate-700">
                    <input type="checkbox" checked={force} onChange={e => setForce(e.target.checked)} />
                    Farkı kabul ederek kaydet
                  </label>
                  <input
                    className="field-input"
                    placeholder="Fark açıklaması"
                    value={notes}
                    onChange={e => setNotes(e.target.value)}
                  />
                </>
              )}
              <button
                type="button"
                disabled={createRecon.isPending}
                className="btn-primary"
                onClick={() =>
                  createRecon.mutate(
                    {
                      accountId,
                      periodStart,
                      periodEnd,
                      expectedClosingBalance: expected,
                      notes: notes.trim() || null,
                      forceReconcile: force,
                    },
                    {
                      onSuccess: () => toast.success('Mutabakat kaydedildi.'),
                      onError: err => toast.apiError(err),
                    }
                  )
                }
              >
                Mutabakatı kaydet
              </button>
            </div>
          )}
        </div>
      )}

      {(history ?? []).length > 0 && (
        <div className="bg-white border border-slate-200 rounded-xl p-4">
          <h3 className="font-medium text-slate-800 mb-2">Geçmiş mutabakatlar</h3>
          <ul className="text-sm space-y-1">
            {history!.map(h => (
              <li key={h.id} className="flex justify-between gap-2 border-b border-slate-50 py-1">
                <span>
                  {new Date(h.periodStart).toLocaleDateString('tr-TR')} –{' '}
                  {new Date(h.periodEnd).toLocaleDateString('tr-TR')}
                  {h.notes && <span className="text-slate-500"> · {h.notes}</span>}
                </span>
                <span className={Math.abs(h.difference) < 0.01 ? 'text-emerald-700' : 'text-amber-700'}>
                  fark {money(h.difference)}
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
