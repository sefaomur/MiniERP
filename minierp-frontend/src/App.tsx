// src/App.tsx
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Routes, Route, Link } from 'react-router-dom';
import { Dashboard } from './pages/Dashboard';
import { ProductList } from './pages/ProductList';
import { StockMovements } from './pages/StockMovements';
import { CustomerList } from './pages/CustomerList';

// QueryClient: API'den gelen verileri önbellekte (cache) tutarak uygulamayı inanılmaz hızlandırır.
const queryClient = new QueryClient();

function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        {/* Tüm ekranı kaplayan ana kapsayıcı */}
        <div className="flex h-screen bg-gray-50 text-slate-800">
          
          {/* Sol Menü (Sidebar) İskeleti */}
          <div className="w-64 bg-slate-900 text-white flex flex-col">
            <div className="p-4 text-2xl font-bold border-b border-slate-700">
              MiniERP
            </div>
            <nav className="flex-1 p-4 space-y-2">
              <Link to="/" className="block p-2 rounded hover:bg-slate-800 transition">📊 Dashboard</Link>
              <Link to="/products" className="block p-2 rounded hover:bg-slate-800 transition">📦 Stok Yönetimi</Link>
              <Link to="/customers" className="block p-2 rounded hover:bg-slate-800 transition">👥 Cari Yönetimi</Link>
              <Link to="/movements" className="block p-2 rounded hover:bg-slate-800 transition">🔄 Stok Hareketleri</Link>
            </nav>
          </div>

          {/* Sağ Taraf - Değişen Sayfa İçeriği (Ana İçerik) */}
          <div className="flex-1 overflow-y-auto p-8">
            <Routes>
              <Route path="/" element={<Dashboard />} />
              <Route path="/products" element={<ProductList />} />
              <Route path="/customers" element={<CustomerList />} />
              <Route path="/movements" element={<StockMovements />} />
            </Routes>
          </div>

        </div>
      </BrowserRouter>
    </QueryClientProvider>
  );
}

export default App;