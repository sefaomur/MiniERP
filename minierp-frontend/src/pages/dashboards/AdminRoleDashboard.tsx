import {
  ClipboardList,
  Factory,
  Package,
  ShoppingCart,
  Wallet,
  Warehouse,
} from 'lucide-react';
import type { AdminDashboard } from '../../types';
import { MetricStrip } from '../../components/dashboard/MetricStrip';
import { WorkQueue } from '../../components/dashboard/WorkQueue';
import { StatusBadge } from '../../components/StatusBadge';
import {
  documentKindLabel,
  formatDate,
  formatMoney,
  invoiceTypeLabel,
} from '../../components/dashboard/helpers';

export function AdminRoleDashboard({ data }: { data: AdminDashboard }) {
  return (
    <div className="space-y-5">
      <MetricStrip
        items={[
          {
            label: 'Depo onayı',
            value: data.pendingWarehouseCount,
            icon: Warehouse,
            tone: 'amber',
            href: '/warehouse',
          },
          {
            label: 'Açık satış SO',
            value: data.openSalesOrderCount,
            icon: ClipboardList,
            tone: 'brand',
            href: '/orders',
          },
          {
            label: 'Açık satın alma',
            value: data.openPurchaseOrderCount,
            icon: ShoppingCart,
            tone: 'violet',
            href: '/purchase-orders',
          },
          {
            label: 'Aktif üretim',
            value: data.activeProductionOrderCount,
            icon: Factory,
            tone: 'sky',
            href: '/production-orders',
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
            label: 'Stok değeri',
            value: formatMoney(data.totalStockValue),
            detail: `7g satış ${formatMoney(data.weeklySalesTotal)}`,
            icon: Package,
            tone: 'slate',
            href: '/reports',
          },
        ]}
      />

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="Depo onay kuyruğu"
          description="Stok etkisi bekleyen belgeler"
          rows={data.pendingWarehouse}
          getKey={r => r.id}
          hrefForRow={() => '/warehouse'}
          viewAllHref="/warehouse"
          columns={[
            { key: 'no', header: 'Belge', render: r => r.invoiceNumber },
            {
              key: 'kind',
              header: 'Tür',
              render: r => (
                <StatusBadge tone="blue">
                  {invoiceTypeLabel(r.type)} · {documentKindLabel(r.documentKind)}
                </StatusBadge>
              ),
            },
            { key: 'party', header: 'Cari', render: r => r.customerName },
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
          title="Kritik stok"
          description="Minimum seviyenin altındaki ürünler"
          rows={data.criticalStock}
          getKey={r => r.productId}
          hrefForRow={() => '/products'}
          viewAllHref="/products"
          columns={[
            { key: 'name', header: 'Ürün', render: r => r.name },
            { key: 'sku', header: 'SKU', render: r => r.sku },
            {
              key: 'stock',
              header: 'Stok',
              className: 'text-right',
              render: r => (
                <span className="font-semibold text-rose-600">
                  {r.currentStock} / {r.criticalStockLevel}
                </span>
              ),
            },
            {
              key: 'short',
              header: 'Eksik',
              className: 'text-right',
              render: r => r.shortage,
            },
          ]}
        />
      </div>

      <WorkQueue
        title="Son denetim kayıtları"
        description="Tenant içi kritik işlemler"
        rows={data.recentAudit}
        getKey={r => r.id}
        emptyMessage="Henüz denetim kaydı yok."
        columns={[
          { key: 'when', header: 'Zaman', render: r => formatDate(r.createdAt) },
          { key: 'action', header: 'Aksiyon', render: r => <StatusBadge tone="slate">{r.action}</StatusBadge> },
          {
            key: 'entity',
            header: 'Kayıt',
            render: r => `${r.entityType}${r.entityNumber ? ` · ${r.entityNumber}` : ''}`,
          },
          { key: 'summary', header: 'Özet', render: r => r.summary },
          { key: 'user', header: 'Kullanıcı', render: r => r.userEmail || '—' },
        ]}
      />
    </div>
  );
}
