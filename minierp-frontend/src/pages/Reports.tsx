import { useState } from 'react';
import { AlertTriangle, Boxes, TrendingUp } from 'lucide-react';
import { useProfitability, useStockValuation } from '../hooks/useReports';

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
      <div>
        <h1 className="text-3xl font-bold text-slate-800">Maliyet ve Kârlılık</h1>
        <p className="text-sm text-slate-500 mt-1">
          Stok, hareketli ortalama maliyetle değerlenir. Her girişte ortalama yeniden hesaplanır;
          çıkışta hareket o anki maliyetle damgalanır ve satılan malın maliyeti (COGS) buradan gelir.
        </p>
      </div>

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
        valuation.isLoading ? (
          <div className="text-slate-600">Yükleniyor...</div>
        ) : !valuation.data ? (
          <div className="text-red-500">Rapor alınamadı.</div>
        ) : (
          <div className="space-y-4">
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

            <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
              <table className="w-full text-left text-sm text-slate-600">
                <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
                  <tr>
                    <th className="p-4 font-semibold">Ürün</th>
                    <th className="p-4 font-semibold">Depo</th>
                    <th className="p-4 font-semibold text-right">Miktar</th>
                    <th className="p-4 font-semibold text-right">Ort. maliyet</th>
                    <th className="p-4 font-semibold text-right">Stok değeri</th>
                    <th className="p-4 font-semibold text-right">Satış fiyatı</th>
                    <th className="p-4 font-semibold text-right">Potansiyel kâr</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {valuation.data.lines.length === 0 ? (
                    <tr>
                      <td colSpan={7} className="p-8 text-center text-slate-500">Stok bakiyesi yok.</td>
                    </tr>
                  ) : (
                    valuation.data.lines.map(line => (
                      <tr key={`${line.productId}-${line.warehouseId}`} className="hover:bg-slate-50">
                        <td className="p-4">
                          <div className="font-medium text-slate-900">{line.productName}</div>
                          <div className="text-xs text-slate-400">{line.sku}</div>
                        </td>
                        <td className="p-4">{line.warehouseName}</td>
                        <td className="p-4 text-right">{line.quantity}</td>
                        <td className="p-4 text-right">
                          {line.averageCost === 0 ? (
                            <span className="text-amber-700">maliyet yok</span>
                          ) : (
                            money(line.averageCost)
                          )}
                        </td>
                        <td className="p-4 text-right font-semibold text-slate-900">
                          {money(line.stockValue)}
                        </td>
                        <td className="p-4 text-right">{money(line.salesPrice)}</td>
                        <td
                          className={`p-4 text-right ${
                            line.potentialMargin < 0 ? 'text-rose-700' : 'text-emerald-700'
                          }`}
                        >
                          {money(line.potentialMargin)}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        )
      ) : (
        <div className="space-y-4">
          <div className="flex flex-wrap items-end gap-3">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Başlangıç</label>
              <input
                type="date"
                className="border border-slate-300 rounded-lg px-3 py-2"
                value={from}
                onChange={e => setFrom(e.target.value)}
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Bitiş</label>
              <input
                type="date"
                className="border border-slate-300 rounded-lg px-3 py-2"
                value={to}
                onChange={e => setTo(e.target.value)}
              />
            </div>
          </div>

          {profitability.isLoading ? (
            <div className="text-slate-600">Yükleniyor...</div>
          ) : !profitability.data ? (
            <div className="text-red-500">Rapor alınamadı.</div>
          ) : (
            <>
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <Kpi title="Hasılat (KDV hariç)" value={money(profitability.data.totalRevenue)} detail="satış çıkışları" />
                <Kpi title="Satılan malın maliyeti" value={money(profitability.data.totalCost)} detail="COGS" />
                <Kpi
                  title="Brüt kâr"
                  value={money(profitability.data.totalMargin)}
                  detail={`marj %${profitability.data.marginPercent}`}
                />
              </div>

              <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
                <table className="w-full text-left text-sm text-slate-600">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
                    <tr>
                      <th className="p-4 font-semibold">Ürün</th>
                      <th className="p-4 font-semibold text-right">Satılan</th>
                      <th className="p-4 font-semibold text-right">Hasılat</th>
                      <th className="p-4 font-semibold text-right">Maliyet</th>
                      <th className="p-4 font-semibold text-right">Brüt kâr</th>
                      <th className="p-4 font-semibold text-right">Marj</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {profitability.data.lines.length === 0 ? (
                      <tr>
                        <td colSpan={6} className="p-8 text-center text-slate-500">
                          Seçilen dönemde satış çıkışı yok.
                        </td>
                      </tr>
                    ) : (
                      profitability.data.lines.map(line => (
                        <tr key={line.productId} className="hover:bg-slate-50">
                          <td className="p-4">
                            <div className="font-medium text-slate-900">{line.productName}</div>
                            <div className="text-xs text-slate-400">{line.sku}</div>
                          </td>
                          <td className="p-4 text-right">{line.soldQuantity}</td>
                          <td className="p-4 text-right">{money(line.revenue)}</td>
                          <td className="p-4 text-right">{money(line.cost)}</td>
                          <td
                            className={`p-4 text-right font-semibold ${
                              line.grossMargin < 0 ? 'text-rose-700' : 'text-emerald-700'
                            }`}
                          >
                            {money(line.grossMargin)}
                          </td>
                          <td className="p-4 text-right">%{line.marginPercent}</td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </>
          )}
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
    <div className="bg-white shadow-sm rounded-xl border border-slate-200 p-5">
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
