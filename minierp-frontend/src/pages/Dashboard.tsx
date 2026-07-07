// src/pages/Dashboard.tsx
import { useDashboardKpis } from '../hooks/useDashboard';
import { Package, Users, Truck, DollarSign } from 'lucide-react';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer } from 'recharts';

// Şimdilik grafikte göstermek için sahte (mock) veri kullanıyoruz. 
// Gerçek projede bunu da backend'den ayrı bir API ile çekebiliriz.
const chartData = [
  { name: 'Pzt', satis: 4000 },
  { name: 'Sal', satis: 3000 },
  { name: 'Çar', satis: 2000 },
  { name: 'Per', satis: 2780 },
  { name: 'Cum', satis: 1890 },
  { name: 'Cmt', satis: 2390 },
  { name: 'Paz', satis: 3490 },
];

export const Dashboard = () => {
  // Yazdığımız hook'u kullanarak verileri (data) çekiyoruz. 
  // isLoading ile yüklenme durumunu, isError ile hata durumunu yakalıyoruz.
  const { data, isLoading, isError } = useDashboardKpis();

  if (isLoading) return <div className="text-xl font-semibold">Veriler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler çekilirken bir hata oluştu! Backend çalışıyor mu?</div>;
  if (!data) return null;

  return (
    <div className="space-y-6">
      <h1 className="text-3xl font-bold text-slate-800 mb-8">Sistem Özeti</h1>

      {/* KPI Kartları (Grid yapısı ile yan yana diziyoruz) */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
        
        {/* Kart 1: Toplam Ürün */}
        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-blue-100 text-blue-600 rounded-lg"><Package size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Toplam Ürün</p>
            <p className="text-2xl font-bold text-slate-800">{data.totalProducts}</p>
          </div>
        </div>

        {/* Kart 2: Stok Değeri */}
        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-green-100 text-green-600 rounded-lg"><DollarSign size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Toplam Stok Değeri</p>
            <p className="text-2xl font-bold text-slate-800">₺{data.totalStockValue.toLocaleString('tr-TR')}</p>
          </div>
        </div>

        {/* Kart 3: Müşteriler */}
        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-orange-100 text-orange-600 rounded-lg"><Users size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Kayıtlı Müşteri</p>
            <p className="text-2xl font-bold text-slate-800">{data.totalCustomers}</p>
          </div>
        </div>

        {/* Kart 4: Tedarikçiler */}
        <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 flex items-center space-x-4">
          <div className="p-3 bg-purple-100 text-purple-600 rounded-lg"><Truck size={24} /></div>
          <div>
            <p className="text-sm text-slate-500 font-medium">Tedarikçiler</p>
            <p className="text-2xl font-bold text-slate-800">{data.totalSuppliers}</p>
          </div>
        </div>
      </div>

      {/* Grafik Bölümü */}
      <div className="bg-white p-6 rounded-xl shadow-sm border border-slate-100 mt-8 h-96">
        <h2 className="text-xl font-bold text-slate-800 mb-6">Haftalık Satış Grafiği</h2>
        <ResponsiveContainer width="100%" height="100%">
          <BarChart data={chartData}>
            <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
            <XAxis dataKey="name" axisLine={false} tickLine={false} />
            <YAxis axisLine={false} tickLine={false} />
            <Tooltip cursor={{fill: '#f1f5f9'}} />
            <Bar dataKey="satis" fill="#3b82f6" radius={[4, 4, 0, 0]} />
          </BarChart>
        </ResponsiveContainer>
      </div>
      
    </div>
  );
};