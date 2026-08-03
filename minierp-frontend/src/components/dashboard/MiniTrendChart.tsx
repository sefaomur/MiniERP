import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import type { WeeklySales } from '../../types';

const money = (n: number) =>
  n.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 0 });

export function MiniTrendChart({
  title = 'Satış hareketi',
  description = 'Son 7 gün',
  data,
  loading,
  error,
}: {
  title?: string;
  description?: string;
  data: WeeklySales[];
  loading?: boolean;
  error?: boolean;
}) {
  const chartData = data.map(d => ({ name: d.day, satis: d.total }));
  const empty = chartData.length === 0 || chartData.every(d => d.satis === 0);

  return (
    <section className="card flex h-full flex-col p-4 sm:p-5">
      <div className="mb-3 flex items-end justify-between gap-2">
        <div>
          <h2 className="text-sm font-semibold text-slate-900">{title}</h2>
          <p className="text-xs text-slate-500">{description}</p>
        </div>
        <span className="text-[11px] font-medium text-slate-400">TRY</span>
      </div>
      <div className="min-h-48 flex-1">
        {loading ? (
          <div className="flex h-48 items-end gap-2 px-1">
            {Array.from({ length: 7 }).map((_, i) => (
              <div key={i} className="skeleton flex-1 rounded-t-md" style={{ height: `${30 + (i % 4) * 15}%` }} />
            ))}
          </div>
        ) : error ? (
          <div className="flex h-48 items-center justify-center text-sm text-rose-600">Grafik yüklenemedi.</div>
        ) : empty ? (
          <div className="flex h-48 flex-col items-center justify-center text-center">
            <p className="text-sm font-medium text-slate-600">Henüz satış hareketi yok</p>
            <p className="mt-1 text-xs text-slate-400">Satışlar kaydedildikçe grafik burada oluşur.</p>
          </div>
        ) : (
          <ResponsiveContainer width="100%" height={192}>
            <BarChart data={chartData} margin={{ top: 4, right: 4, left: 0, bottom: 0 }}>
              <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
              <XAxis dataKey="name" axisLine={false} tickLine={false} tick={{ fill: '#64748b', fontSize: 11 }} />
              <YAxis axisLine={false} tickLine={false} tick={{ fill: '#94a3b8', fontSize: 11 }} width={40} />
              <Tooltip
                cursor={{ fill: '#f1f5f9' }}
                contentStyle={{
                  borderRadius: 12,
                  border: '1px solid #e2e8f0',
                  boxShadow: '0 8px 24px rgb(15 23 42 / 0.08)',
                }}
                formatter={value => [money(Number(value)), 'Satış']}
              />
              <Bar dataKey="satis" fill="#2563eb" radius={[4, 4, 0, 0]} maxBarSize={36} />
            </BarChart>
          </ResponsiveContainer>
        )}
      </div>
    </section>
  );
}
