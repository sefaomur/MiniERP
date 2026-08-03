import { CreditCard, Percent, Wallet } from 'lucide-react';
import type { AccountingDashboard } from '../../types';
import { MetricStrip } from '../../components/dashboard/MetricStrip';
import { WorkQueue } from '../../components/dashboard/WorkQueue';
import { StatusBadge } from '../../components/StatusBadge';
import { formatDate, formatMoney, invoiceTypeLabel } from '../../components/dashboard/helpers';

export function AccountingRoleDashboard({ data }: { data: AccountingDashboard }) {
  return (
    <div className="space-y-5">
      <MetricStrip
        items={[
          {
            label: 'Tahsil edilecek',
            value: formatMoney(data.totalReceivables),
            detail: `${data.openReceivableCount} fatura`,
            icon: Wallet,
            tone: 'emerald',
            href: '/payments',
          },
          {
            label: 'Ödenecek',
            value: formatMoney(data.totalPayables),
            detail: `${data.openPayableCount} fatura`,
            icon: CreditCard,
            tone: 'rose',
            href: '/payments',
          },
          {
            label: 'Mahsup bekleyen',
            value: data.unallocatedPaymentCount,
            icon: Wallet,
            tone: 'amber',
            href: '/payments',
          },
          {
            label: 'Ay geliri',
            value: formatMoney(data.monthRevenue),
            icon: Percent,
            tone: 'brand',
            href: '/reports',
          },
          {
            label: 'Ay marjı',
            value: formatMoney(data.monthMargin),
            detail: `%${data.monthMarginPercent.toLocaleString('tr-TR', { maximumFractionDigits: 1 })}`,
            icon: Percent,
            tone: 'violet',
            href: '/reports',
          },
          {
            label: 'Ay maliyeti',
            value: formatMoney(data.monthCost),
            icon: CreditCard,
            tone: 'slate',
            href: '/reports',
          },
        ]}
      />

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="En eski açık faturalar"
          description="Yaşa göre tahsilat / ödeme önceliği"
          rows={data.oldestOpenInvoices}
          getKey={r => r.id}
          hrefForRow={() => '/invoices'}
          viewAllHref="/invoices"
          columns={[
            { key: 'no', header: 'Fatura', render: r => r.invoiceNumber },
            {
              key: 'type',
              header: 'Tür',
              render: r => <StatusBadge tone={r.type === 1 ? 'emerald' : 'rose'}>{invoiceTypeLabel(r.type)}</StatusBadge>,
            },
            { key: 'party', header: 'Cari', render: r => r.customerName },
            {
              key: 'remain',
              header: 'Kalan',
              className: 'text-right',
              render: r => formatMoney(r.remainingAmount),
            },
            { key: 'age', header: 'Yaş', className: 'text-right', render: r => `${r.ageDays}g` },
          ]}
        />

        <WorkQueue
          title="Mahsup edilmemiş ödemeler"
          description="Kalan bakiyesi olan tahsilat / ödemeler"
          rows={data.unallocatedPayments}
          getKey={r => r.id}
          hrefForRow={() => '/payments'}
          viewAllHref="/payments"
          columns={[
            { key: 'no', header: 'Ödeme', render: r => r.paymentNumber },
            { key: 'party', header: 'Cari', render: r => r.customerName },
            {
              key: 'dir',
              header: 'Yön',
              render: r => (
                <StatusBadge tone={r.direction === 1 ? 'emerald' : 'rose'}>
                  {r.direction === 1 ? 'Tahsilat' : 'Ödeme'}
                </StatusBadge>
              ),
            },
            {
              key: 'amt',
              header: 'Kalan',
              className: 'text-right',
              render: r => formatMoney(r.unallocatedAmount),
            },
            { key: 'date', header: 'Tarih', render: r => formatDate(r.paymentDate) },
          ]}
        />
      </div>

      <WorkQueue
        title="En yüksek cari bakiyeler"
        description="Mutlak bakiyeye göre ilk kayıtlar"
        rows={data.topBalances}
        getKey={r => r.customerId}
        hrefForRow={() => '/payments'}
        viewAllHref="/payments"
        columns={[
          { key: 'name', header: 'Cari', render: r => r.customerName },
          {
            key: 'type',
            header: 'Tür',
            render: r => (
              <StatusBadge tone={r.customerType === 1 ? 'blue' : 'violet'}>
                {r.customerType === 1 ? 'Müşteri' : 'Tedarikçi'}
              </StatusBadge>
            ),
          },
          {
            key: 'balance',
            header: 'Bakiye',
            className: 'text-right',
            render: r => formatMoney(r.balance),
          },
          {
            key: 'open',
            header: 'Açık fatura',
            className: 'text-right',
            render: r => r.openInvoiceCount,
          },
        ]}
      />
    </div>
  );
}
