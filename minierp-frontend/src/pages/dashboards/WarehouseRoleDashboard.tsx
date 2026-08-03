import { ArrowLeftRight, ArrowRightLeft, Package, Warehouse } from 'lucide-react';
import type { WarehouseDashboard } from '../../types';
import { MetricStrip } from '../../components/dashboard/MetricStrip';
import { WorkQueue } from '../../components/dashboard/WorkQueue';
import { StatusBadge } from '../../components/StatusBadge';
import {
  documentKindLabel,
  formatDate,
  formatMoney,
  invoiceTypeLabel,
} from '../../components/dashboard/helpers';

export function WarehouseRoleDashboard({ data }: { data: WarehouseDashboard }) {
  return (
    <div className="space-y-5">
      <MetricStrip
        items={[
          {
            label: 'Onay bekleyen',
            value: data.pendingApprovalCount,
            icon: Warehouse,
            tone: 'amber',
            href: '/warehouse',
          },
          {
            label: 'Mal giriş',
            value: data.purchasePendingCount,
            icon: ArrowRightLeft,
            tone: 'emerald',
            href: '/warehouse',
          },
          {
            label: 'Mal çıkış',
            value: data.salesPendingCount,
            icon: ArrowRightLeft,
            tone: 'rose',
            href: '/warehouse',
          },
          {
            label: 'Taslak transfer',
            value: data.draftTransferCount,
            icon: ArrowLeftRight,
            tone: 'violet',
            href: '/stock-transfers',
          },
          {
            label: 'Kritik stok',
            value: data.criticalStockCount,
            icon: Package,
            tone: 'brand',
            href: '/products',
          },
        ]}
      />

      <WorkQueue
        title="Depo onay kuyruğu"
        description="Stok etkisi uygulanacak belgeler"
        rows={data.pendingApprovals}
        getKey={r => r.id}
        hrefForRow={() => '/warehouse'}
        viewAllHref="/warehouse"
        columns={[
          { key: 'no', header: 'Belge', render: r => r.invoiceNumber },
          {
            key: 'kind',
            header: 'Tür',
            render: r => (
              <StatusBadge tone={r.type === 1 ? 'rose' : 'emerald'}>
                {invoiceTypeLabel(r.type)} · {documentKindLabel(r.documentKind)}
              </StatusBadge>
            ),
          },
          { key: 'party', header: 'Cari', render: r => r.customerName },
          { key: 'lines', header: 'Kalem', className: 'text-right', render: r => r.lineCount },
          {
            key: 'total',
            header: 'Tutar',
            className: 'text-right',
            render: r => formatMoney(r.grandTotal),
          },
          { key: 'date', header: 'Tarih', render: r => formatDate(r.issueDate) },
        ]}
      />

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
        <WorkQueue
          title="Taslak transferler"
          description="Tamamlanmayı bekleyen depo transferleri"
          rows={data.draftTransfers}
          getKey={r => r.id}
          hrefForRow={() => '/stock-transfers'}
          viewAllHref="/stock-transfers"
          columns={[
            { key: 'no', header: 'Transfer', render: r => r.transferNumber },
            { key: 'from', header: 'Kaynak', render: r => r.fromWarehouseName },
            { key: 'to', header: 'Hedef', render: r => r.toWarehouseName },
            { key: 'date', header: 'Oluşturma', render: r => formatDate(r.createdAt) },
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
              header: 'Stok / Kritik',
              className: 'text-right',
              render: r => (
                <span className="font-semibold text-rose-600">
                  {r.currentStock} / {r.criticalStockLevel}
                </span>
              ),
            },
          ]}
        />
      </div>

      <WorkQueue
        title="Son stok hareketleri"
        description="En son giriş / çıkış kayıtları"
        rows={data.recentMovements}
        getKey={r => r.id}
        hrefForRow={() => '/movements'}
        viewAllHref="/movements"
        columns={[
          { key: 'when', header: 'Zaman', render: r => formatDate(r.createdAt) },
          { key: 'product', header: 'Ürün', render: r => r.productName },
          {
            key: 'type',
            header: 'Yön',
            render: r => (
              <StatusBadge tone={r.type === 1 ? 'emerald' : 'rose'}>
                {r.type === 1 ? 'Giriş' : 'Çıkış'}
              </StatusBadge>
            ),
          },
          { key: 'qty', header: 'Adet', className: 'text-right', render: r => r.quantity },
          { key: 'wh', header: 'Depo', render: r => r.warehouseName },
        ]}
      />
    </div>
  );
}
