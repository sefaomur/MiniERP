import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  Building2,
  ChevronDown,
  ChevronRight,
  CircleDollarSign,
  Eye,
  FileText,
  PackageCheck,
  Receipt,
  Wallet,
} from 'lucide-react';
import { LoadingBlock } from '../components/LoadingBlock';
import { StatusBadge } from '../components/StatusBadge';
import { DocumentDetailModal } from '../components/DocumentDetailModal';
import { DocumentSourceChain } from '../components/DocumentSourceChain';
import { useCustomerAccountDetail } from '../hooks/useCustomers';
import {
  CustomerType,
  DocumentKind,
  InvoiceStatus,
  InvoiceType,
  PaymentDirection,
  PaymentMethod,
  type CustomerAccountSide,
  type CustomerOrderProgress,
} from '../types';

const money = (value: number) =>
  value.toLocaleString('tr-TR', {
    style: 'currency',
    currency: 'TRY',
    maximumFractionDigits: 2,
  });

const date = (value?: string | null) =>
  value ? new Date(value).toLocaleDateString('tr-TR') : '—';

const today = () => new Date().toISOString().slice(0, 10);

const roleLabel = (type: CustomerType) =>
  type === CustomerType.Customer
    ? 'Müşteri'
    : type === CustomerType.Supplier
      ? 'Tedarikçi'
      : 'Müşteri ve tedarikçi';

const documentLabel: Record<DocumentKind, string> = {
  [DocumentKind.Invoice]: 'Fatura',
  [DocumentKind.Waybill]: 'İrsaliye',
  [DocumentKind.CreditNote]: 'Alacak dekontu',
  [DocumentKind.DebitNote]: 'Borç dekontu',
};

const invoiceStatusLabel: Record<InvoiceStatus, string> = {
  [InvoiceStatus.Draft]: 'Taslak',
  [InvoiceStatus.Issued]: 'Kesinleşti',
  [InvoiceStatus.Paid]: 'Ödendi',
  [InvoiceStatus.PendingWarehouse]: 'Depo bekliyor',
  [InvoiceStatus.Cancelled]: 'İptal',
  [InvoiceStatus.Rejected]: 'Reddedildi',
};

const methodLabel: Record<PaymentMethod, string> = {
  [PaymentMethod.Cash]: 'Nakit',
  [PaymentMethod.BankTransfer]: 'Havale/EFT',
  [PaymentMethod.CreditCard]: 'Kredi kartı',
  [PaymentMethod.Check]: 'Çek',
  [PaymentMethod.PromissoryNote]: 'Senet',
};

type DetailTab = 'overview' | 'ledger' | 'orders' | 'documents' | 'payments';

export function CustomerDetail() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [asOf, setAsOf] = useState(today);
  const [tab, setTab] = useState<DetailTab>('overview');
  const [expandedOrder, setExpandedOrder] = useState<string | null>(null);
  const [documentDetailId, setDocumentDetailId] = useState<string | null>(null);
  const { data, isLoading, isError } = useCustomerAccountDetail(id, asOf);

  if (isLoading) return <LoadingBlock rows={8} />;

  if (isError || !data) {
    return (
      <div className="space-y-4">
        <button type="button" className="btn-secondary" onClick={() => navigate('/customers')}>
          <ArrowLeft size={16} /> Carilere dön
        </button>
        <div className="rounded-xl border border-rose-200 bg-rose-50 p-5 text-rose-700">
          Cari detayları alınamadı.
        </div>
      </div>
    );
  }

  const positiveReceivable = Math.max(0, data.sales.ledgerBalance);
  const positivePayable = Math.max(0, data.purchase.ledgerBalance);
  const creditUsage =
    data.creditLimit && data.creditLimit > 0
      ? Math.round((positiveReceivable / data.creditLimit) * 100)
      : null;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="flex items-start gap-3">
          <button
            type="button"
            className="mt-1 rounded-lg p-2 text-slate-500 hover:bg-slate-100"
            onClick={() => navigate('/customers')}
            aria-label="Carilere dön"
          >
            <ArrowLeft size={20} />
          </button>
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h1 className="text-2xl font-bold text-slate-900">{data.customerName}</h1>
              <StatusBadge tone={data.customerType === CustomerType.Both ? 'violet' : 'blue'}>
                {roleLabel(data.customerType)}
              </StatusBadge>
            </div>
            <div className="mt-1 flex flex-wrap gap-x-4 gap-y-1 text-sm text-slate-500">
              {data.taxNumber && <span>VKN/TCKN: {data.taxNumber}</span>}
              {data.city && <span>{data.city}</span>}
              {data.phone && <span>{data.phone}</span>}
              {data.email && <span>{data.email}</span>}
            </div>
            {(data.address || data.defaultPaymentTermDays != null) && (
              <div className="mt-1 text-xs text-slate-400">
                {data.address}
                {data.address && data.defaultPaymentTermDays != null && ' · '}
                {data.defaultPaymentTermDays != null &&
                  `Varsayılan vade ${data.defaultPaymentTermDays} gün`}
              </div>
            )}
          </div>
        </div>
        <div>
          <label className="field-label">Baz tarih</label>
          <input
            type="date"
            className="field-input"
            value={asOf}
            onChange={event => setAsOf(event.target.value)}
          />
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <MetricCard
          icon={<Receipt size={18} />}
          title="Net alacağımız"
          value={money(positiveReceivable)}
          detail={
            data.sales.ledgerBalance < 0
              ? `Müşteri avansı ${money(-data.sales.ledgerBalance)}`
              : `${data.sales.openInvoiceCount} açık satış faturası`
          }
          tone="emerald"
        />
        <MetricCard
          icon={<Wallet size={18} />}
          title="Net borcumuz"
          value={money(positivePayable)}
          detail={
            data.purchase.ledgerBalance < 0
              ? `Tedarikçi avansımız ${money(-data.purchase.ledgerBalance)}`
              : `${data.purchase.openInvoiceCount} açık alış faturası`
          }
          tone="rose"
        />
        <MetricCard
          icon={<CircleDollarSign size={18} />}
          title="Net pozisyon"
          value={money(Math.abs(data.netPosition))}
          detail={
            data.netPosition > 0
              ? 'Net alacaklıyız'
              : data.netPosition < 0
                ? 'Net borçluyuz'
                : 'Alacak ve borç dengede'
          }
          tone={data.netPosition >= 0 ? 'emerald' : 'rose'}
        />
        <MetricCard
          icon={<Building2 size={18} />}
          title="Risk / kredi limiti"
          value={data.creditLimit != null ? money(data.creditLimit) : 'Limitsiz'}
          detail={
            creditUsage == null
              ? 'Limit tanımlanmamış'
              : `Kullanım %${creditUsage}${creditUsage > 100 ? ' · limit aşıldı' : ''}`
          }
          tone={creditUsage != null && creditUsage > 100 ? 'rose' : 'slate'}
        />
      </div>

      <div className="flex gap-1 overflow-x-auto border-b border-slate-200">
        {(
          [
            ['overview', 'Genel bakış'],
            ['ledger', `Cari hareketleri (${data.entries.length})`],
            ['orders', `Siparişler (${data.orders.length})`],
            ['documents', `Faturalar / belgeler (${data.documents.length})`],
            ['payments', `Tahsilat / ödemeler (${data.payments.length})`],
          ] as const
        ).map(([key, label]) => (
          <button
            key={key}
            type="button"
            onClick={() => setTab(key)}
            className={`-mb-px whitespace-nowrap border-b-2 px-4 py-2 text-sm font-medium ${
              tab === key
                ? 'border-blue-600 text-blue-700'
                : 'border-transparent text-slate-500 hover:text-slate-700'
            }`}
          >
            {label}
          </button>
        ))}
      </div>

      {tab === 'overview' && (
        <div className="grid gap-5 xl:grid-cols-2">
          <SideBreakdown
            title="Satış / alacak görünümü"
            subtitle="Kestiğimiz faturalar ve müşteriden aldığımız tahsilatlar"
            side={data.sales}
            paymentLabel="Tahsilatlar"
            balanceLabel="Cari alacak bakiyesi"
            tone="emerald"
          />
          <SideBreakdown
            title="Alış / borç görünümü"
            subtitle="Bize kesilen faturalar ve tedarikçiye yaptığımız ödemeler"
            side={data.purchase}
            paymentLabel="Ödemeler"
            balanceLabel="Cari borç bakiyesi"
            tone="rose"
          />
          <div className="card p-5 xl:col-span-2">
            <h2 className="font-semibold text-slate-900">Vadesi geçenler</h2>
            <div className="mt-4 grid gap-4 md:grid-cols-2">
              <OverdueBar
                label="Vadesi geçen alacak"
                amount={data.sales.overdueAmount}
                total={data.sales.openInvoiceBalance}
                tone="emerald"
              />
              <OverdueBar
                label="Vadesi geçen borç"
                amount={data.purchase.overdueAmount}
                total={data.purchase.openInvoiceBalance}
                tone="rose"
              />
            </div>
          </div>
        </div>
      )}

      {tab === 'ledger' && (
        <div className="space-y-3">
          <p className="text-sm text-slate-500">
            Alacak sütunu müşteriden olan alacağımızı, borç sütunu tedarikçiye olan
            borcumuzu gösterir. Negatif hareket tahsilat, ödeme veya iade ile ilgili
            tarafın bakiyesini azaltır.
          </p>
          <div className="card overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-600">
                <tr>
                  <th className="p-3">Tarih</th>
                  <th className="p-3">Hareket</th>
                  <th className="p-3 text-right">Alacak değişimi</th>
                  <th className="p-3 text-right">Borç değişimi</th>
                  <th className="p-3 text-right">Net etki</th>
                  <th className="p-3 text-right">Net pozisyon</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {data.entries.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="p-6 text-center text-slate-500">
                      Cari hareketi bulunmuyor.
                    </td>
                  </tr>
                ) : (
                  data.entries.map((entry, index) => (
                    <tr key={`${entry.documentNumber}-${index}`}>
                      <td className="p-3">{date(entry.date)}</td>
                      <td className="p-3">
                        <div className="font-medium text-slate-900">
                          {entry.documentNumber}
                        </div>
                        <div className="text-xs text-slate-400">
                          {entry.entryType}
                          {entry.description && ` · ${entry.description}`}
                        </div>
                      </td>
                      <td className="p-3 text-right">
                        {entry.receivableChange === 0
                          ? '—'
                          : money(entry.receivableChange)}
                      </td>
                      <td className="p-3 text-right">
                        {entry.payableChange === 0 ? '—' : money(entry.payableChange)}
                      </td>
                      <td
                        className={`p-3 text-right ${
                          entry.netChange > 0
                            ? 'text-emerald-700'
                            : entry.netChange < 0
                              ? 'text-rose-700'
                              : ''
                        }`}
                      >
                        {money(entry.netChange)}
                      </td>
                      <td className="p-3 text-right font-semibold text-slate-900">
                        {money(entry.runningNetPosition)}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'orders' && (
        <div className="space-y-3">
          {data.orders.length === 0 ? (
            <EmptyState text="Bu cariye ait sipariş bulunmuyor." />
          ) : (
            data.orders.map(order => (
              <OrderProgressCard
                key={order.id}
                order={order}
                expanded={expandedOrder === order.id}
                onToggle={() =>
                  setExpandedOrder(current => (current === order.id ? null : order.id))
                }
              />
            ))
          )}
        </div>
      )}

      {tab === 'documents' && (
        <div className="card overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-600">
              <tr>
                <th className="p-3">Belge</th>
                <th className="p-3">Yön</th>
                <th className="p-3">Tarih / vade</th>
                <th className="p-3">Kaynak zinciri</th>
                <th className="p-3 text-right">Toplam</th>
                <th className="p-3 text-right">Kalan</th>
                <th className="p-3 text-right">İşlem</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {data.documents.length === 0 ? (
                <tr>
                  <td colSpan={7} className="p-6 text-center text-slate-500">
                    Belge bulunmuyor.
                  </td>
                </tr>
              ) : (
                data.documents.map(document => (
                  <tr key={document.id}>
                    <td className="p-3">
                      <div className="font-medium text-slate-900">{document.documentNumber}</div>
                      <div className="text-xs text-slate-400">
                        {documentLabel[document.documentKind]} ·{' '}
                        {invoiceStatusLabel[document.status]}
                        {document.externalDocumentNumber &&
                          ` · ${document.externalDocumentNumber}`}
                      </div>
                    </td>
                    <td className="p-3">
                      <StatusBadge tone={document.type === InvoiceType.Sales ? 'blue' : 'violet'}>
                        {document.type === InvoiceType.Sales ? 'Satış' : 'Alış'}
                      </StatusBadge>
                    </td>
                    <td className="p-3">
                      <div>{date(document.issueDate)}</div>
                      <div className="text-xs text-slate-400">
                        Vade {date(document.dueDate ?? document.issueDate)}
                        {document.daysOverdue > 0 && (
                          <span className="text-rose-600">
                            {' '}
                            · {document.daysOverdue} gün gecikmiş
                          </span>
                        )}
                      </div>
                    </td>
                    <td className="p-3 text-xs text-slate-600">
                      <DocumentSourceChain doc={document} compact />
                    </td>
                    <td className="p-3 text-right">{money(document.grandTotal)}</td>
                    <td className="p-3 text-right font-semibold text-slate-900">
                      {document.documentKind === DocumentKind.Waybill
                        ? '—'
                        : money(document.remainingAmount)}
                    </td>
                    <td className="p-3 text-right">
                      <button
                        type="button"
                        title="Görüntüle"
                        onClick={() => setDocumentDetailId(document.id)}
                        className="rounded-lg p-1.5 text-slate-600 hover:bg-slate-100"
                      >
                        <Eye size={16} />
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      <DocumentDetailModal
        invoiceId={documentDetailId}
        onClose={() => setDocumentDetailId(null)}
      />

      {tab === 'payments' && (
        <div className="card overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-600">
              <tr>
                <th className="p-3">Belge</th>
                <th className="p-3">İşlem</th>
                <th className="p-3">Yöntem / hesap</th>
                <th className="p-3">Tarih</th>
                <th className="p-3 text-right">Tutar</th>
                <th className="p-3 text-right">Mahsup</th>
                <th className="p-3 text-right">Avans</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {data.payments.length === 0 ? (
                <tr>
                  <td colSpan={7} className="p-6 text-center text-slate-500">
                    Tahsilat veya ödeme bulunmuyor.
                  </td>
                </tr>
              ) : (
                data.payments.map(payment => (
                  <tr key={payment.id} className={payment.isCancelled ? 'opacity-50' : ''}>
                    <td className="p-3">
                      <div className="font-medium text-slate-900">{payment.paymentNumber}</div>
                      {payment.isCancelled && (
                        <div className="text-xs text-slate-400">İptal</div>
                      )}
                    </td>
                    <td className="p-3">
                      <StatusBadge
                        tone={
                          payment.direction === PaymentDirection.Incoming
                            ? 'emerald'
                            : 'rose'
                        }
                      >
                        {payment.direction === PaymentDirection.Incoming
                          ? 'Tahsilat'
                          : 'Ödeme'}
                      </StatusBadge>
                    </td>
                    <td className="p-3">
                      <div>{methodLabel[payment.method]}</div>
                      <div className="text-xs text-slate-400">
                        {payment.accountName}
                        {payment.referenceNumber && ` · ${payment.referenceNumber}`}
                      </div>
                    </td>
                    <td className="p-3">{date(payment.paymentDate)}</td>
                    <td className="p-3 text-right font-medium">{money(payment.amount)}</td>
                    <td className="p-3 text-right">{money(payment.allocatedAmount)}</td>
                    <td className="p-3 text-right">
                      {payment.advanceAmount > 0 ? (
                        <span className="text-amber-700">{money(payment.advanceAmount)}</span>
                      ) : (
                        '—'
                      )}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

function MetricCard({
  icon,
  title,
  value,
  detail,
  tone,
}: {
  icon: React.ReactNode;
  title: string;
  value: string;
  detail: string;
  tone: 'emerald' | 'rose' | 'slate';
}) {
  const valueTone =
    tone === 'emerald'
      ? 'text-emerald-700'
      : tone === 'rose'
        ? 'text-rose-700'
        : 'text-slate-900';
  return (
    <div className="card p-5">
      <div className="flex items-center gap-2 text-sm text-slate-500">
        {icon} {title}
      </div>
      <div className={`mt-2 text-2xl font-bold ${valueTone}`}>{value}</div>
      <div className="mt-1 text-xs text-slate-400">{detail}</div>
    </div>
  );
}

function SideBreakdown({
  title,
  subtitle,
  side,
  paymentLabel,
  balanceLabel,
  tone,
}: {
  title: string;
  subtitle: string;
  side: CustomerAccountSide;
  paymentLabel: string;
  balanceLabel: string;
  tone: 'emerald' | 'rose';
}) {
  return (
    <div className="card p-5">
      <h2 className="font-semibold text-slate-900">{title}</h2>
      <p className="mt-1 text-xs text-slate-500">{subtitle}</p>
      <dl className="mt-4 space-y-2 text-sm">
        <BreakdownRow label="Fatura + borç dekontu" value={side.grossInvoiceAmount} />
        <BreakdownRow label="Alacak dekontu / iade" value={-side.creditNoteAmount} />
        <BreakdownRow label={paymentLabel} value={-side.paymentAmount} />
        <div className="border-t border-slate-200 pt-2">
          <BreakdownRow
            label={balanceLabel}
            value={side.ledgerBalance}
            strong
            tone={tone}
          />
        </div>
        <BreakdownRow label="Açık faturalarda kalan" value={side.openInvoiceBalance} />
        <BreakdownRow label="Faturalara mahsup" value={side.allocatedPaymentAmount} />
        <BreakdownRow label="Dağıtılmamış avans" value={side.advanceAmount} />
      </dl>
    </div>
  );
}

function BreakdownRow({
  label,
  value,
  strong,
  tone,
}: {
  label: string;
  value: number;
  strong?: boolean;
  tone?: 'emerald' | 'rose';
}) {
  const color =
    tone === 'emerald' ? 'text-emerald-700' : tone === 'rose' ? 'text-rose-700' : '';
  return (
    <div className={`flex justify-between gap-3 ${strong ? 'font-semibold' : ''}`}>
      <dt className="text-slate-500">{label}</dt>
      <dd className={`${color} text-right text-slate-900`}>{money(value)}</dd>
    </div>
  );
}

function OverdueBar({
  label,
  amount,
  total,
  tone,
}: {
  label: string;
  amount: number;
  total: number;
  tone: 'emerald' | 'rose';
}) {
  const percent = total > 0 ? Math.min(100, Math.round((amount / total) * 100)) : 0;
  return (
    <div>
      <div className="flex justify-between gap-3 text-sm">
        <span className="text-slate-500">{label}</span>
        <span className="font-semibold text-slate-900">{money(amount)}</span>
      </div>
      <div className="mt-2 h-2 overflow-hidden rounded-full bg-slate-100">
        <div
          className={`h-full ${tone === 'emerald' ? 'bg-emerald-500' : 'bg-rose-500'}`}
          style={{ width: `${percent}%` }}
        />
      </div>
      <div className="mt-1 text-right text-xs text-slate-400">
        Açık bakiyenin %{percent}'i
      </div>
    </div>
  );
}

function OrderProgressCard({
  order,
  expanded,
  onToggle,
}: {
  order: CustomerOrderProgress;
  expanded: boolean;
  onToggle: () => void;
}) {
  return (
    <div className="card overflow-hidden">
      <button
        type="button"
        onClick={onToggle}
        className="flex w-full flex-wrap items-center gap-4 p-4 text-left hover:bg-slate-50"
      >
        {expanded ? <ChevronDown size={18} /> : <ChevronRight size={18} />}
        <div className="min-w-40">
          <div className="font-semibold text-slate-900">{order.orderNumber}</div>
          <div className="text-xs text-slate-400">{date(order.orderDate)}</div>
        </div>
        <StatusBadge tone={order.type === InvoiceType.Sales ? 'blue' : 'violet'}>
          {order.type === InvoiceType.Sales ? 'Satış siparişi' : 'Satın alma siparişi'}
        </StatusBadge>
        <ProgressValue label="Sipariş" value={`${order.orderedQuantity} adet`} />
        <ProgressValue label="Teslim" value={`${order.deliveredQuantity} adet`} />
        <ProgressValue label="Faturalı" value={`${order.invoicedQuantity} adet`} />
        <ProgressValue
          label="Fatura bekleyen"
          value={`${order.remainingInvoiceQuantity} adet`}
          warn={order.remainingInvoiceQuantity > 0}
        />
        <div className="ml-auto text-right">
          <div className="font-semibold text-slate-900">{money(order.orderedNetAmount)}</div>
          <div className="text-xs text-slate-400">
            faturalanan {money(order.invoicedAmount)}
          </div>
        </div>
      </button>

      {expanded && (
        <div className="border-t border-slate-200 bg-slate-50/50 p-4">
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="text-left text-xs text-slate-500">
                <tr>
                  <th className="pb-2">Ürün</th>
                  <th className="pb-2 text-right">Sipariş</th>
                  <th className="pb-2 text-right">Teslim</th>
                  <th className="pb-2 text-right">Faturalı</th>
                  <th className="pb-2 text-right">Teslim bekleyen</th>
                  <th className="pb-2 text-right">Fatura bekleyen</th>
                  <th className="pb-2 text-right">Tutar</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {order.lines.map(line => (
                  <tr key={line.productId}>
                    <td className="py-2">
                      <div className="font-medium text-slate-800">{line.productName}</div>
                      <div className="text-xs text-slate-400">{line.sku}</div>
                    </td>
                    <td className="py-2 text-right">{line.orderedQuantity}</td>
                    <td className="py-2 text-right">
                      {line.deliveredQuantity}
                      {line.deliveryVarianceQuantity > 0 && (
                        <div className="text-xs text-rose-600">
                          +{line.deliveryVarianceQuantity} fazla
                        </div>
                      )}
                    </td>
                    <td className="py-2 text-right">
                      {line.invoicedQuantity}
                      {line.invoiceVarianceQuantity > 0 && (
                        <div className="text-xs text-rose-600">
                          +{line.invoiceVarianceQuantity} fazla
                        </div>
                      )}
                    </td>
                    <td className="py-2 text-right">{line.remainingDeliveryQuantity}</td>
                    <td className="py-2 text-right">
                      <span
                        className={
                          line.remainingInvoiceQuantity > 0
                            ? 'font-medium text-amber-700'
                            : ''
                        }
                      >
                        {line.remainingInvoiceQuantity}
                      </span>
                    </td>
                    <td className="py-2 text-right">{money(line.orderedNetAmount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="mt-4">
            <div className="mb-2 flex items-center gap-2 text-sm font-medium text-slate-700">
              <PackageCheck size={16} /> Belge zinciri
            </div>
            {order.documents.length === 0 ? (
              <div className="text-sm text-slate-400">Henüz irsaliye veya fatura yok.</div>
            ) : (
              <div className="flex flex-wrap gap-2">
                {order.documents.map(document => (
                  <div
                    key={document.id}
                    className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs"
                  >
                    <div className="font-medium text-slate-800">{document.documentNumber}</div>
                    <div className="text-slate-400">
                      {documentLabel[document.documentKind]} · {date(document.issueDate)}
                    </div>
                    {document.documentKind !== DocumentKind.Waybill && (
                      <div className="mt-1 text-slate-600">
                        {money(document.grandTotal)} · kalan {money(document.remainingAmount)}
                      </div>
                    )}
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
}

function ProgressValue({
  label,
  value,
  warn,
}: {
  label: string;
  value: string;
  warn?: boolean;
}) {
  return (
    <div className="min-w-20">
      <div className="text-xs text-slate-400">{label}</div>
      <div className={`text-sm font-medium ${warn ? 'text-amber-700' : 'text-slate-700'}`}>
        {value}
      </div>
    </div>
  );
}

function EmptyState({ text }: { text: string }) {
  return (
    <div className="card flex flex-col items-center gap-2 p-10 text-center text-slate-500">
      <FileText size={28} className="text-slate-300" />
      {text}
    </div>
  );
}
