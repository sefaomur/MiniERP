import { useDashboardKpis, useWeeklySales } from '../hooks/useDashboard';
import { Package, Users, Truck, DollarSign, Wallet, CreditCard } from 'lucide-react';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer } from 'recharts';

export const Dashboard = () => {
  const { data, isLoading, isError } = useDashboardKpis();
  const { data: weeklySales, isLoading: chartLoading } = useWeeklySales();

  if (isLoading) return <div className="text-xl font-semibold">Veriler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler çekilirken bir hata oluştu! Backend çalışıyor mu?</div>;
  if (!data) return null;

  const chartData = weeklySales?.map((d) => ({ name: d.day, satis: d.total })) ?? [];

  return (
    <div className="space-y-6">
      <h1 className="text-3xl font-bold text-slate-800 mb-8">Sistem Özeti</h1>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-blue-100 text-blue-600 rounded-lg"><Package size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Ana Ürün Sayısı</p>
            <p className="text-2xl font-bold text-slate-800">{data.totalProducts}</p>
          </div>
        </div>

        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-green-100 text-green-600 rounded-lg"><DollarSign size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Stok Maliyet Değeri</p>
            <p className="text-2xl font-bold text-slate-800">₺{data.totalStockValue.toLocaleString('tr-TR')}</p>
            <p className="text-xs text-slate-400">
              liste fiyatıyla ₺{data.totalStockSalesValue.toLocaleString('tr-TR')}
            </p>
          </div>
        </div>

        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-orange-100 text-orange-600 rounded-lg"><Users size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Kayıtlı Müşteri</p>
            <p className="text-2xl font-bold text-slate-800">{data.totalCustomers}</p>
          </div>
        </div>

        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-purple-100 text-purple-600 rounded-lg"><Truck size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Tedarikçiler</p>
            <p className="text-2xl font-bold text-slate-800">{data.totalSuppliers}</p>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-emerald-100 text-emerald-600 rounded-lg"><Wallet size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Tahsil Edilecek (Alacak)</p>
            <p className="text-2xl font-bold text-slate-800">
              ₺{data.totalReceivables.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
            </p>
            <p className="text-xs text-slate-400">{data.openReceivableCount} açık satış faturası</p>
          </div>
        </div>

        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-rose-100 text-rose-600 rounded-lg"><CreditCard size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Ödenecek (Borç)</p>
            <p className="text-2xl font-bold text-slate-800">
              ₺{data.totalPayables.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
            </p>
            <p className="text-xs text-slate-400">{data.openPayableCount} açık alış faturası</p>
          </div>
        </div>
      </div>

      <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 mt-8 h-96">
        <h2 className="text-xl font-bold text-slate-800 mb-6">Son 7 Gün Satış Çıkışları (₺)</h2>
        {chartLoading ? (
          <div className="flex items-center justify-center h-full text-slate-500">Grafik yükleniyor...</div>
        ) : chartData.length === 0 ? (
          <div className="flex items-center justify-center h-full text-slate-500">Henüz satış hareketi yok.</div>
        ) : (
          <ResponsiveContainer width="100%" height="100%">
            <BarChart data={chartData}>
              <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
              <XAxis dataKey="name" axisLine={false} tickLine={false} />
              <YAxis axisLine={false} tickLine={false} />
              <Tooltip cursor={{ fill: '#f1f5f9' }} formatter={(value) => [`₺${Number(value).toLocaleString('tr-TR')}`, 'Satış']} />
              <Bar dataKey="satis" fill="#3b82f6" radius={[4, 4, 0, 0]} />
            </BarChart>
          </ResponsiveContainer>
        )}
      </div>
    </div>
  );
};
