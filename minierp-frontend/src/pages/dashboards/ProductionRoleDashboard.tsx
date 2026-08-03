import { AlertTriangle, CheckCircle2, Factory, FileText, GitBranch } from 'lucide-react';
import type { ProductionDashboard } from '../../types';
import { MetricStrip } from '../../components/dashboard/MetricStrip';
import { WorkQueue } from '../../components/dashboard/WorkQueue';
import { StatusBadge } from '../../components/StatusBadge';
import { formatDate } from '../../components/dashboard/helpers';

export function ProductionRoleDashboard({ data }: { data: ProductionDashboard }) {
  return (
    <div className="space-y-5">
      <MetricStrip
        items={[
          {
            label: 'Atölye kuyruğu',
            value: data.activeOrderCount,
            icon: Factory,
            tone: 'brand',
            href: '/production-orders',
          },
          {
            label: 'Taslak emir',
            value: data.draftOrderCount,
            icon: FileText,
            tone: 'amber',
            href: '/production-orders',
          },
          {
            label: 'Bileşen blokeli',
            value: data.blockedOrderCount,
            icon: AlertTriangle,
            tone: 'rose',
            href: '/production-orders',
          },
          {
            label: 'MRP üret',
            value: data.produceSuggestionCount,
            icon: GitBranch,
            tone: 'violet',
            href: '/planning',
          },
          {
            label: 'Bu hafta tamamlanan',
            value: data.completedThisWeekCount,
            detail: `${data.completedThisWeekQty} adet`,
            icon: CheckCircle2,
            tone: 'emerald',
          },
        ]}
      />

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="Atölye kuyruğu"
          description="Serbest bırakılmış / devam eden emirler"
          rows={data.shopFloor}
          getKey={r => r.id}
          hrefForRow={() => '/production-orders'}
          viewAllHref="/production-orders"
          columns={[
            { key: 'no', header: 'Emir', render: r => r.orderNumber },
            { key: 'product', header: 'Mamül', render: r => r.productName },
            { key: 'qty', header: 'Adet', className: 'text-right', render: r => r.quantity },
            {
              key: 'ops',
              header: 'Operasyon',
              render: r =>
                r.nextOperationName
                  ? `${r.nextOperationName} (${r.completedOperationCount}/${r.totalOperationCount})`
                  : `${r.completedOperationCount}/${r.totalOperationCount}`,
            },
            {
              key: 'status',
              header: 'Durum',
              render: r => (
                <StatusBadge tone={r.status === 5 ? 'blue' : 'violet'}>
                  {r.status === 5 ? 'Devam' : 'Serbest'}
                </StatusBadge>
              ),
            },
          ]}
        />

        <WorkQueue
          title="Taslak üretim emirleri"
          description="Serbest bırakılmayı bekleyenler"
          rows={data.draftOrders}
          getKey={r => r.id}
          hrefForRow={() => '/production-orders'}
          viewAllHref="/production-orders"
          columns={[
            { key: 'no', header: 'Emir', render: r => r.orderNumber },
            { key: 'product', header: 'Mamül', render: r => r.productName },
            { key: 'qty', header: 'Adet', className: 'text-right', render: r => r.quantity },
            { key: 'date', header: 'Oluşturma', render: r => formatDate(r.createdAt) },
          ]}
        />
      </div>

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="Bileşen yetersizlikleri"
          description="Aktif emirleri bloke eden eksikler"
          rows={data.componentShortages}
          getKey={r => `${r.orderId}-${r.componentName}`}
          hrefForRow={() => '/production-orders'}
          columns={[
            { key: 'order', header: 'Emir', render: r => r.orderNumber },
            { key: 'comp', header: 'Bileşen', render: r => r.componentName },
            { key: 'need', header: 'Gerekli', className: 'text-right', render: r => r.requiredQty },
            {
              key: 'stock',
              header: 'Stok',
              className: 'text-right',
              render: r => <span className="font-semibold text-rose-600">{r.currentStock}</span>,
            },
          ]}
        />
        <WorkQueue
          title="Üretim önerileri"
          description="MRP produce aksiyonları"
          rows={data.produceSuggestions}
          getKey={r => `${r.productId}-${r.salesOrderNumber ?? r.sku}`}
          viewAllHref="/planning"
          columns={[
            { key: 'product', header: 'Ürün', render: r => r.productName },
            { key: 'qty', header: 'Miktar', className: 'text-right', render: r => r.quantity },
            { key: 'avail', header: 'Mevcut', className: 'text-right', render: r => r.availableQty },
            { key: 'so', header: 'Sipariş', render: r => r.salesOrderNumber || '—' },
          ]}
        />
      </div>
    </div>
  );
}
