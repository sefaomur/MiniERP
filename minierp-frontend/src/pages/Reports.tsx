import { useState } from 'react';
import { AlertTriangle, Boxes, TrendingUp } from 'lucide-react';
import { useProfitability, useStockValuation } from '../hooks/useReports';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';

const money = (v: number) =>
  v.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 2 });

const isoDaysAgo = (days: number) =>
  new Date(Date.now() - days * 86400000).toISOString().slice(0, 10);

export const Reports = () => {
  const [tab, setTab] = useState<'valuation' | 'profitability'>('valuation');
  const [from, setFrom] = useState(() => isoDaysAgo(30));
  const [to, setTo] = useState(() => isoDaysAgo(0));

  const valuation = useStockValuation();
  const profitability = useProfitability(from, to);

  return (
    <div className="space-y-6">
      <PageHeader
        title="Maliyet ve Kârlılık"
        description="Stok, hareketli ortalama maliyetle değerlenir. Her girişte ortalama yeniden hesaplanır; çıkışta hareket o anki maliyetle damgalanır ve satılan malın maliyeti (COGS) buradan gelir."
      />

      <div className="flex gap-2 border-b border-slate-200">
        {(
          [
            ['valuation', 'Stok değerleme'],
            ['profitability', 'Ürün kârlılığı'],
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

      {tab === 'valuation' ? (
        <div className="space-y-4">
          {valuation.data && (
            <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
              <Kpi
                icon={<Boxes size={16} />}
                title="Stok maliyet değeri"
                value={money(valuation.data.totalStockValue)}
                detail={`${valuation.data.totalQuantity} adet`}
              />
              <Kpi
                icon={<TrendingUp size={16} />}
                title="Liste fiyatıyla potansiyel hasılat"
                value={money(valuation.data.totalPotentialRevenue)}
                detail={`potansiyel kâr ${money(valuation.data.totalPotentialMargin)}`}
              />
              {valuation.data.missingCostLineCount > 0 && (
                <Kpi
                  icon={<AlertTriangle size={16} />}
                  title="Maliyeti oluşmamış satır"
                  value={String(valuation.data.missingCostLineCount)}
                  detail="ilk alış girişinde maliyet oluşur"
                  warn
                />
              )}
            </div>
          )}

          <DataTable
            isLoading={valuation.isLoading}
            isError={!valuation.isLoading && !valuation.data}
            errorText="Rapor alınamadı."
            emptyText="Stok bakiyesi yok."
            searchPlaceholder="Ürün ara…"
            rows={valuation.data?.lines ?? []}
            rowKey={line => `${line.productId}-${line.warehouseId}`}
            columns={[
              {
                id: 'product',
                header: 'Ürün',
                searchValue: line => line.productName,
                cell: line => (
                  <>
                    <div className="font-medium text-slate-900">{line.productName}</div>
                    <div className="text-xs text-slate-400">{line.sku}</div>
                  </>
                ),
              },
              {
                id: 'warehouse',
                header: 'Depo',
                cell: line => line.warehouseName,
              },
              {
                id: 'quantity',
                header: 'Miktar',
                className: 'text-right',
                cell: line => line.quantity,
              },
              {
                id: 'averageCost',
                header: 'Ort. maliyet',
                className: 'text-right',
                cell: line =>
                  line.averageCost === 0 ? (
                    <span className="text-amber-700">maliyet yok</span>
                  ) : (
                    money(line.averageCost)
                  ),
              },
              {
                id: 'stockValue',
                header: 'Stok değeri',
                className: 'text-right',
                cell: line => <span className="font-semibold text-slate-900">{money(line.stockValue)}</span>,
              },
              {
                id: 'salesPrice',
                header: 'Satış fiyatı',
                className: 'text-right',
                cell: line => money(line.salesPrice),
              },
              {
                id: 'potentialMargin',
                header: 'Potansiyel kâr',
                className: 'text-right',
                cell: line => (
                  <span className={line.potentialMargin < 0 ? 'text-rose-700' : 'text-emerald-700'}>
                    {money(line.potentialMargin)}
                  </span>
                ),
              },
            ]}
          />
        </div>
      ) : (
        <div className="space-y-4">
          <div className="flex flex-wrap items-end gap-3">
            <div>
              <label className="field-label">Başlangıç</label>
              <input
                type="date"
                className="field-input"
                value={from}
                onChange={e => setFrom(e.target.value)}
              />
            </div>
            <div>
              <label className="field-label">Bitiş</label>
              <input
                type="date"
                className="field-input"
                value={to}
                onChange={e => setTo(e.target.value)}
              />
            </div>
          </div>

          {profitability.data && (
            <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
              <Kpi title="Hasılat (KDV hariç)" value={money(profitability.data.totalRevenue)} detail="satış çıkışları" />
              <Kpi title="Satılan malın maliyeti" value={money(profitability.data.totalCost)} detail="COGS" />
              <Kpi
                title="Brüt kâr"
                value={money(profitability.data.totalMargin)}
                detail={`marj %${profitability.data.marginPercent}`}
              />
            </div>
          )}

          <DataTable
            isLoading={profitability.isLoading}
            isError={!profitability.isLoading && !profitability.data}
            errorText="Rapor alınamadı."
            emptyText="Seçilen dönemde satış çıkışı yok."
            searchPlaceholder="Ürün ara…"
            rows={profitability.data?.lines ?? []}
            rowKey={line => line.productId}
            columns={[
              {
                id: 'product',
                header: 'Ürün',
                searchValue: line => line.productName,
                cell: line => (
                  <>
                    <div className="font-medium text-slate-900">{line.productName}</div>
                    <div className="text-xs text-slate-400">{line.sku}</div>
                  </>
                ),
              },
              {
                id: 'sold',
                header: 'Satılan',
                className: 'text-right',
                cell: line => line.soldQuantity,
              },
              {
                id: 'revenue',
                header: 'Hasılat',
                className: 'text-right',
                cell: line => money(line.revenue),
              },
              {
                id: 'cost',
                header: 'Maliyet',
                className: 'text-right',
                cell: line => money(line.cost),
              },
              {
                id: 'grossMargin',
                header: 'Brüt kâr',
                className: 'text-right',
                cell: line => (
                  <span className={`font-semibold ${line.grossMargin < 0 ? 'text-rose-700' : 'text-emerald-700'}`}>
                    {money(line.grossMargin)}
                  </span>
                ),
              },
              {
                id: 'marginPercent',
                header: 'Marj',
                className: 'text-right',
                cell: line => `%${line.marginPercent}`,
              },
            ]}
          />
        </div>
      )}
    </div>
  );
};

function Kpi({
  icon,
  title,
  value,
  detail,
  warn,
}: {
  icon?: React.ReactNode;
  title: string;
  value: string;
  detail: string;
  warn?: boolean;
}) {
  return (
    <div className="card p-5">
      <div className="flex items-center gap-2 text-sm text-slate-500">
        {icon} {title}
      </div>
      <div className={`text-2xl font-bold mt-2 ${warn ? 'text-amber-700' : 'text-slate-900'}`}>
        {value}
      </div>
      <div className="text-xs text-slate-400 mt-1">{detail}</div>
    </div>
  );
}
