import { AlertTriangle, ClipboardList, FileText, Wallet } from 'lucide-react';
import type { SalesDashboard } from '../../types';
import { MetricStrip } from '../../components/dashboard/MetricStrip';
import { WorkQueue } from '../../components/dashboard/WorkQueue';
import { MiniTrendChart } from '../../components/dashboard/MiniTrendChart';
import { StatusBadge } from '../../components/StatusBadge';
import { formatDate, formatMoney } from '../../components/dashboard/helpers';

export function SalesRoleDashboard({ data }: { data: SalesDashboard }) {
  return (
    <div className="space-y-5">
      <MetricStrip
        items={[
          {
            label: 'Onaylı sipariş',
            value: data.confirmedOrderCount,
            icon: ClipboardList,
            tone: 'brand',
            href: '/orders',
          },
          {
            label: 'Taslak sipariş',
            value: data.draftOrderCount,
            icon: FileText,
            tone: 'amber',
            href: '/orders',
          },
          {
            label: 'Stok uyarısı',
            value: data.shortageAlertCount,
            icon: AlertTriangle,
            tone: 'rose',
            href: '/planning',
          },
          {
            label: 'Tahsil edilecek',
            value: formatMoney(data.totalReceivables),
            detail: `${data.openReceivableCount} fatura`,
            icon: Wallet,
            tone: 'emerald',
            href: '/payments',
          },
          {
            label: '7 günlük satış',
            value: formatMoney(data.weeklySalesTotal),
            icon: ClipboardList,
            tone: 'sky',
          },
        ]}
      />

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-[minmax(0,1.4fr)_minmax(280px,0.8fr)]">
        <div className="space-y-4">
          <WorkQueue
            title="Onaylı satış siparişleri"
            description="Sevk / faturalama bekleyenler"
            rows={data.confirmedOrders}
            getKey={r => r.id}
            hrefForRow={() => '/orders'}
            viewAllHref="/orders"
            columns={[
              { key: 'no', header: 'Sipariş', render: r => r.orderNumber },
              { key: 'customer', header: 'Müşteri', render: r => r.customerName },
              { key: 'lines', header: 'Kalem', className: 'text-right', render: r => r.lineCount },
              { key: 'date', header: 'Tarih', render: r => formatDate(r.orderDate) },
            ]}
          />
          <WorkQueue
            title="Taslak siparişler"
            description="Onay bekleyen taslaklar"
            rows={data.draftOrders}
            getKey={r => r.id}
            hrefForRow={() => '/orders'}
            viewAllHref="/orders"
            columns={[
              { key: 'no', header: 'Sipariş', render: r => r.orderNumber },
              { key: 'customer', header: 'Müşteri', render: r => r.customerName },
              { key: 'date', header: 'Tarih', render: r => formatDate(r.orderDate) },
            ]}
          />
        </div>
        <MiniTrendChart data={data.weeklySales} />
      </div>

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="Stok yetersizlikleri"
          description="MRP önerilerine göre eksikler"
          rows={data.shortages}
          getKey={r => `${r.productId}-${r.salesOrderId ?? r.sku}`}
          viewAllHref="/planning"
          columns={[
            { key: 'product', header: 'Ürün', render: r => r.productName },
            { key: 'so', header: 'Sipariş', render: r => r.salesOrderNumber || '—' },
            {
              key: 'qty',
              header: 'Eksik',
              className: 'text-right',
              render: r => <span className="font-semibold text-rose-600">{r.shortageQty}</span>,
            },
            {
              key: 'action',
              header: 'Öneri',
              render: r => <StatusBadge tone="amber">{r.suggestedAction}</StatusBadge>,
            },
          ]}
        />
        <WorkQueue
          title="Açık alacaklar"
          description="Kalan tutara göre en yüksek"
          rows={data.openReceivables}
          getKey={r => r.id}
          hrefForRow={() => '/payments'}
          viewAllHref="/payments"
          columns={[
            { key: 'no', header: 'Fatura', render: r => r.invoiceNumber },
            { key: 'customer', header: 'Müşteri', render: r => r.customerName },
            {
              key: 'remain',
              header: 'Kalan',
              className: 'text-right',
              render: r => formatMoney(r.remainingAmount),
            },
            { key: 'age', header: 'Yaş', className: 'text-right', render: r => `${r.ageDays}g` },
          ]}
        />
      </div>
    </div>
  );
}
