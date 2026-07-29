import { useDashboardKpis, useWeeklySales } from '../hooks/useDashboard';
import { Package, Users, Truck, DollarSign, Wallet, CreditCard, type LucideIcon } from 'lucide-react';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer } from 'recharts';
import { PageHeader } from '../components/PageHeader';
import { useToast } from '../components/feedback';
import { useEffect } from 'react';

type KpiTone = 'brand' | 'emerald' | 'amber' | 'violet' | 'rose' | 'sky';

const toneStyles: Record<KpiTone, { wrap: string; icon: string }> = {
  brand: { wrap: 'bg-brand-50', icon: 'text-brand-600' },
  emerald: { wrap: 'bg-emerald-50', icon: 'text-emerald-600' },
  amber: { wrap: 'bg-amber-50', icon: 'text-amber-600' },
  violet: { wrap: 'bg-violet-50', icon: 'text-violet-600' },
  rose: { wrap: 'bg-rose-50', icon: 'text-rose-600' },
  sky: { wrap: 'bg-sky-50', icon: 'text-sky-600' },
};

function KpiCard({
  title,
  value,
  detail,
  icon: Icon,
  tone,
}: {
  title: string;
  value: string | number;
  detail?: string;
  icon: LucideIcon;
  tone: KpiTone;
}) {
  const t = toneStyles[tone];
  return (
    <div className="card flex items-start gap-4 p-5 transition hover:shadow-card-hover">
      <div className={`flex h-11 w-11 shrink-0 items-center justify-center rounded-xl ${t.wrap} ${t.icon}`}>
        <Icon size={22} />
      </div>
      <div className="min-w-0">
        <p className="text-sm font-medium text-slate-500">{title}</p>
        <p className="mt-0.5 truncate text-2xl font-bold tracking-tight text-slate-900">{value}</p>
        {detail && <p className="mt-1 text-xs text-slate-400">{detail}</p>}
      </div>
    </div>
  );
}

function KpiSkeleton() {
  return (
    <div className="card flex items-start gap-4 p-5">
      <div className="skeleton h-11 w-11 shrink-0 rounded-xl" />
      <div className="min-w-0 flex-1 space-y-2">
        <div className="skeleton h-3 w-24" />
        <div className="skeleton h-7 w-32" />
        <div className="skeleton h-3 w-40" />
      </div>
    </div>
  );
}

export const Dashboard = () => {
  const toast = useToast();
  const { data, isLoading, isError } = useDashboardKpis();
  const { data: weeklySales, isLoading: chartLoading } = useWeeklySales();

  useEffect(() => {
    if (isError) toast.error('Gösterge paneli yüklenemedi. Backend çalışıyor mu?');
  }, [isError, toast]);

  const chartData = weeklySales?.map(d => ({ name: d.day, satis: d.total })) ?? [];
  const money = (n: number) =>
    n.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 0 });

  return (
    <div className="space-y-6">
      <PageHeader
        title="Sistem Özeti"
        description="Stok, cari ve finans göstergelerinin anlık durumu."
      />

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {isLoading || !data ? (
          <>
            <KpiSkeleton /><KpiSkeleton /><KpiSkeleton /><KpiSkeleton />
          </>
        ) : (
          <>
            <KpiCard title="Ana ürün" value={data.totalProducts} icon={Package} tone="brand" />
            <KpiCard
              title="Stok maliyet değeri"
              value={money(data.totalStockValue)}
              detail={`Liste: ${money(data.totalStockSalesValue)}`}
              icon={DollarSign}
              tone="emerald"
            />
            <KpiCard title="Müşteri" value={data.totalCustomers} icon={Users} tone="amber" />
            <KpiCard title="Tedarikçi" value={data.totalSuppliers} icon={Truck} tone="violet" />
          </>
        )}
      </div>

      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        {isLoading || !data ? (
          <><KpiSkeleton /><KpiSkeleton /></>
        ) : (
          <>
            <KpiCard
              title="Tahsil edilecek (alacak)"
              value={money(data.totalReceivables)}
              detail={`${data.openReceivableCount} açık satış faturası`}
              icon={Wallet}
              tone="emerald"
            />
            <KpiCard
              title="Ödenecek (borç)"
              value={money(data.totalPayables)}
              detail={`${data.openPayableCount} açık alış faturası`}
              icon={CreditCard}
              tone="rose"
            />
          </>
        )}
      </div>

      <div className="card p-5 sm:p-6">
        <div className="mb-4 flex items-end justify-between gap-3">
          <div>
            <h2 className="text-base font-semibold text-slate-900">Son 7 gün satış çıkışları</h2>
            <p className="text-sm text-slate-500">Günlük toplam (₺)</p>
          </div>
        </div>
        <div className="h-72 sm:h-80">
          {chartLoading ? (
            <div className="flex h-full flex-col justify-end gap-2 px-2">
              <div className="flex items-end gap-3 h-full">
                {Array.from({ length: 7 }).map((_, i) => (
                  <div key={i} className="skeleton flex-1 rounded-t-md" style={{ height: `${35 + (i % 4) * 15}%` }} />
                ))}
              </div>
            </div>
          ) : chartData.length === 0 ? (
            <div className="flex h-full items-center justify-center text-sm text-slate-500">
              Henüz satış hareketi yok.
            </div>
          ) : (
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={chartData} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
                <XAxis dataKey="name" axisLine={false} tickLine={false} tick={{ fill: '#64748b', fontSize: 12 }} />
                <YAxis axisLine={false} tickLine={false} tick={{ fill: '#94a3b8', fontSize: 12 }} width={48} />
                <Tooltip
                  cursor={{ fill: '#f1f5f9' }}
                  contentStyle={{
                    borderRadius: 12,
                    border: '1px solid #e2e8f0',
                    boxShadow: '0 8px 24px rgb(15 23 42 / 0.08)',
                  }}
                  formatter={(value) => [`₺${Number(value).toLocaleString('tr-TR')}`, 'Satış']}
                />
                <Bar dataKey="satis" fill="#2563eb" radius={[6, 6, 0, 0]} maxBarSize={48} />
              </BarChart>
            </ResponsiveContainer>
          )}
        </div>
      </div>
    </div>
  );
};
