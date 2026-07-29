import { useEffect, useMemo, useState } from 'react';
import { FileText, Plus, Trash2, Wallet } from 'lucide-react';
import { Modal } from '../components/Modal';
import { useCustomers } from '../hooks/useCustomers';
import {
  useCreatePayment,
  useCustomerBalances,
  useCustomerStatement,
  useDeletePayment,
  useOpenInvoices,
  usePayments,
} from '../hooks/usePayments';
import { getErrorMessage } from '../services/api';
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
  const [tab, setTab] = useState<'records' | 'balances'>('records');
  const [isFormOpen, setFormOpen] = useState(false);
  const [statementCustomerId, setStatementCustomerId] = useState<string | null>(null);

  const { data: payments, isLoading } = usePayments();
  const { data: balances } = useCustomerBalances();
  const deletePayment = useDeletePayment();

  const handleDelete = (payment: Payment) => {
    if (!window.confirm(`${payment.paymentNumber} silinsin mi? Mahsuplar geri alınır.`)) return;
    deletePayment.mutate(payment.id, { onError: err => alert(getErrorMessage(err)) });
  };

  const receivable = (balances ?? []).filter(b => b.customerType === 1);
  const payable = (balances ?? []).filter(b => b.customerType === 2);

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-start gap-4">
        <div>
          <h1 className="text-3xl font-bold text-slate-800">Tahsilat / Ödeme</h1>
          <p className="text-sm text-slate-500 mt-1">
            Kayıt, açık faturalara mahsup edilir; fatura tamamen kapandığında durumu otomatik "Ödendi" olur.
            Mahsup edilmeyen kısım cari avansı olarak kalır.
          </p>
        </div>
        <button
          type="button"
          onClick={() => setFormOpen(true)}
          className="inline-flex items-center gap-2 bg-blue-600 text-white px-4 py-2 rounded-lg hover:bg-blue-700"
        >
          <Plus size={18} /> Yeni kayıt
        </button>
      </div>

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
        <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
          <table className="w-full text-left text-sm text-slate-600">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
              <tr>
                <th className="p-4 font-semibold">Belge</th>
                <th className="p-4 font-semibold">Cari</th>
                <th className="p-4 font-semibold">Yöntem</th>
                <th className="p-4 font-semibold">Tarih</th>
                <th className="p-4 font-semibold text-right">Tutar</th>
                <th className="p-4 font-semibold text-right">Mahsup</th>
                <th className="p-4 font-semibold">Faturalar</th>
                <th className="p-4 font-semibold text-right">İşlem</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading ? (
                <tr>
                  <td colSpan={8} className="p-8 text-center text-slate-500">Yükleniyor...</td>
                </tr>
              ) : (payments ?? []).length === 0 ? (
                <tr>
                  <td colSpan={8} className="p-8 text-center text-slate-500">Henüz kayıt yok.</td>
                </tr>
              ) : (
                (payments ?? []).map(p => (
                  <tr key={p.id} className="hover:bg-slate-50">
                    <td className="p-4">
                      <div className="font-medium text-slate-900">{p.paymentNumber}</div>
                      <span
                        className={`inline-block mt-1 px-2 py-0.5 rounded text-xs font-semibold ${
                          p.direction === PaymentDirection.Incoming
                            ? 'bg-emerald-50 text-emerald-700'
                            : 'bg-rose-50 text-rose-700'
                        }`}
                      >
                        {p.direction === PaymentDirection.Incoming ? 'Tahsilat' : 'Ödeme'}
                      </span>
                    </td>
                    <td className="p-4">{p.customerName}</td>
                    <td className="p-4">
                      {methodLabels[p.method]}
                      {p.referenceNumber && (
                        <div className="text-xs text-slate-400">{p.referenceNumber}</div>
                      )}
                    </td>
                    <td className="p-4">{new Date(p.paymentDate).toLocaleDateString('tr-TR')}</td>
                    <td className="p-4 text-right font-semibold text-slate-900">{money(p.amount)}</td>
                    <td className="p-4 text-right">
                      {money(p.allocatedAmount)}
                      {p.unallocatedAmount > 0 && (
                        <div className="text-xs text-amber-700">avans {money(p.unallocatedAmount)}</div>
                      )}
                    </td>
                    <td className="p-4 text-xs">
                      {p.allocations.length === 0
                        ? <span className="text-slate-400">-</span>
                        : p.allocations.map(a => (
                            <div key={a.id || a.invoiceId}>
                              {a.invoiceNumber} · {money(a.amount)}
                            </div>
                          ))}
                    </td>
                    <td className="p-4 text-right space-x-3">
                      <button
                        type="button"
                        onClick={() => setStatementCustomerId(p.customerId)}
                        className="text-blue-600 hover:underline"
                      >
                        Ekstre
                      </button>
                      <button
                        type="button"
                        onClick={() => handleDelete(p)}
                        disabled={deletePayment.isPending}
                        className="text-red-600 hover:underline disabled:opacity-50"
                      >
                        <Trash2 size={14} className="inline" />
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      ) : (
        <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
          <table className="w-full text-left text-sm text-slate-600">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
              <tr>
                <th className="p-4 font-semibold">Cari</th>
                <th className="p-4 font-semibold">Tür</th>
                <th className="p-4 font-semibold text-right">Faturalanan</th>
                <th className="p-4 font-semibold text-right">Tahsil/Ödenen</th>
                <th className="p-4 font-semibold text-right">Bakiye</th>
                <th className="p-4 font-semibold text-right">Açık fatura</th>
                <th className="p-4 font-semibold text-right">İşlem</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {(balances ?? []).length === 0 ? (
                <tr>
                  <td colSpan={7} className="p-8 text-center text-slate-500">Bakiye kaydı yok.</td>
                </tr>
              ) : (
                (balances ?? []).map(b => (
                  <tr key={b.customerId} className="hover:bg-slate-50">
                    <td className="p-4 font-medium text-slate-900">{b.customerName}</td>
                    <td className="p-4">{b.customerType === 1 ? 'Müşteri' : 'Tedarikçi'}</td>
                    <td className="p-4 text-right">{money(b.totalInvoiced)}</td>
                    <td className="p-4 text-right">{money(b.totalPaid)}</td>
                    <td
                      className={`p-4 text-right font-semibold ${
                        b.balance > 0
                          ? b.customerType === 1 ? 'text-emerald-700' : 'text-rose-700'
                          : 'text-slate-500'
                      }`}
                    >
                      {money(b.balance)}
                    </td>
                    <td className="p-4 text-right">{b.openInvoiceCount}</td>
                    <td className="p-4 text-right">
                      <button
                        type="button"
                        onClick={() => setStatementCustomerId(b.customerId)}
                        className="inline-flex items-center gap-1 text-blue-600 hover:underline"
                      >
                        <FileText size={14} /> Ekstre
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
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
    setMethod(PaymentMethod.BankTransfer);
    setAmount(0);
    setPaymentDate(new Date().toISOString().slice(0, 10));
    setReferenceNumber('');
    setDescription('');
    setAutoAllocate(true);
  }, [isOpen]);

  const manualTotal = Object.values(manualAllocations).reduce((sum, v) => sum + (v || 0), 0);
  const openTotal = (openInvoices ?? []).reduce((sum, i) => sum + i.remainingAmount, 0);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!customerId) {
      alert('Cari seçin.');
      return;
    }
    if (amount <= 0) {
      alert('Tutar 0’dan büyük olmalıdır.');
      return;
    }

    let allocations: CreatePaymentAllocationDto[] | null = null;
    if (!autoAllocate) {
      allocations = Object.entries(manualAllocations)
        .filter(([, value]) => value > 0)
        .map(([invoiceId, value]) => ({ invoiceId, amount: value }));
      if (manualTotal > amount) {
        alert('Mahsup toplamı belge tutarını aşamaz.');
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
        onError: err => alert(getErrorMessage(err)),
      }
    );
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title="Tahsilat / Ödeme kaydı" maxWidthClass="max-w-2xl">
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">İşlem</label>
            <select
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={direction}
              onChange={e => setDirection(Number(e.target.value) as PaymentDirection)}
            >
              <option value={PaymentDirection.Incoming}>Tahsilat (müşteriden)</option>
              <option value={PaymentDirection.Outgoing}>Ödeme (tedarikçiye)</option>
            </select>
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Cari</label>
            <select
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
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
            <label className="block text-sm font-medium text-slate-700 mb-1">Tutar</label>
            <input
              type="number"
              min={0}
              step="0.01"
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={amount}
              onChange={e => setAmount(Number(e.target.value))}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Yöntem</label>
            <select
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={method}
              onChange={e => setMethod(Number(e.target.value) as PaymentMethod)}
            >
              {Object.entries(methodLabels).map(([value, label]) => (
                <option key={value} value={value}>{label}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Tarih</label>
            <input
              type="date"
              required
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={paymentDate}
              onChange={e => setPaymentDate(e.target.value)}
            />
          </div>
        </div>

        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Referans</label>
            <input
              type="text"
              placeholder="Havale no, çek no..."
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
              value={referenceNumber}
              onChange={e => setReferenceNumber(e.target.value)}
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Açıklama</label>
            <input
              type="text"
              className="w-full border border-slate-300 rounded-lg px-3 py-2"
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
                      className="w-32 border border-slate-300 rounded-lg px-2 py-1 text-right"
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

        <button
          type="submit"
          disabled={createPayment.isPending}
          className="w-full bg-blue-600 text-white py-2 rounded-lg hover:bg-blue-700 disabled:opacity-50"
        >
          Kaydet
        </button>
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
        <p className="text-slate-500">Yükleniyor...</p>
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

          <div className="border border-slate-200 rounded-lg overflow-hidden">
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
