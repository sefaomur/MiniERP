import { ClipboardList, GitBranch, Receipt, Truck, Wallet } from 'lucide-react';
import type { PurchasingDashboard } from '../../types';
import { MetricStrip } from '../../components/dashboard/MetricStrip';
import { WorkQueue } from '../../components/dashboard/WorkQueue';
import { StatusBadge } from '../../components/StatusBadge';
import { formatDate, formatMoney } from '../../components/dashboard/helpers';

export function PurchasingRoleDashboard({ data }: { data: PurchasingDashboard }) {
  return (
    <div className="space-y-5">
      <MetricStrip
        items={[
          {
            label: 'Açık PO',
            value: data.openPurchaseOrderCount,
            icon: ClipboardList,
            tone: 'brand',
            href: '/purchase-orders',
          },
          {
            label: 'Kısmi teslim',
            value: data.partialReceiptCount,
            icon: Truck,
            tone: 'amber',
            href: '/purchase-orders',
          },
          {
            label: 'MRP satın alma',
            value: data.purchaseSuggestionCount,
            icon: GitBranch,
            tone: 'violet',
            href: '/planning',
          },
          {
            label: 'Bekleyen giriş',
            value: data.pendingInboundCount,
            icon: Receipt,
            tone: 'sky',
            href: '/purchases',
          },
          {
            label: 'Ödenecek',
            value: formatMoney(data.totalPayables),
            detail: `${data.openPayableCount} fatura`,
            icon: Wallet,
            tone: 'rose',
            href: '/payments',
          },
        ]}
      />

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="Açık satın alma siparişleri"
          description="Onaylı ve kısmi teslim alınanlar"
          rows={data.openPurchaseOrders}
          getKey={r => r.id}
          hrefForRow={() => '/purchase-orders'}
          viewAllHref="/purchase-orders"
          columns={[
            { key: 'no', header: 'Sipariş', render: r => r.orderNumber },
            { key: 'supplier', header: 'Tedarikçi', render: r => r.supplierName },
            {
              key: 'status',
              header: 'Durum',
              render: r => (
                <StatusBadge tone={r.status === 4 ? 'amber' : 'blue'}>
                  {r.status === 4 ? 'Kısmi' : 'Onaylı'}
                </StatusBadge>
              ),
            },
            {
              key: 'remain',
              header: 'Kalan adet',
              className: 'text-right',
              render: r => r.remainingQtySum,
            },
            { key: 'date', header: 'Tarih', render: r => formatDate(r.orderDate) },
          ]}
        />

        <WorkQueue
          title="Satın alma önerileri"
          description="MRP satın alma aksiyonları"
          rows={data.purchaseSuggestions}
          getKey={r => `${r.productId}-${r.salesOrderNumber ?? r.sku}`}
          viewAllHref="/planning"
          columns={[
            { key: 'product', header: 'Ürün', render: r => r.productName },
            { key: 'sku', header: 'SKU', render: r => r.sku },
            { key: 'qty', header: 'Miktar', className: 'text-right', render: r => r.quantity },
            { key: 'so', header: 'Sipariş', render: r => r.salesOrderNumber || '—' },
          ]}
        />
      </div>

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="Bekleyen mal girişleri"
          description="Depo onayı bekleyen alış belgeleri"
          rows={data.pendingInbound}
          getKey={r => r.id}
          hrefForRow={() => '/purchases'}
          viewAllHref="/purchases"
          columns={[
            { key: 'no', header: 'Belge', render: r => r.invoiceNumber },
            { key: 'supplier', header: 'Tedarikçi', render: r => r.customerName },
            {
              key: 'total',
              header: 'Tutar',
              className: 'text-right',
              render: r => formatMoney(r.grandTotal),
            },
            { key: 'date', header: 'Tarih', render: r => formatDate(r.issueDate) },
          ]}
        />
        <WorkQueue
          title="Açık borçlar"
          description="Kalan tutara göre en yüksek"
          rows={data.openPayables}
          getKey={r => r.id}
          hrefForRow={() => '/payments'}
          viewAllHref="/payments"
          columns={[
            { key: 'no', header: 'Fatura', render: r => r.invoiceNumber },
            { key: 'supplier', header: 'Tedarikçi', render: r => r.customerName },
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
