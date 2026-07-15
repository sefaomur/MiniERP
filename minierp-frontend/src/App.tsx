import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Sidebar } from './components/Sidebar';
import { Dashboard } from './pages/Dashboard';
import { ProductList } from './pages/ProductList';
import { CustomerList } from './pages/CustomerList';
import { Purchases } from './pages/Purchases';
import { Sales } from './pages/Sales';
import { Adjustments } from './pages/Adjustments';
import { ProductMovements } from './pages/ProductMovements';
import { Invoices } from './pages/Invoices';
import { CategoryList } from './pages/CategoryList';
import { ProductAttributeList } from './pages/ProductAttributeList';
import { TaxDefinitionList } from './pages/TaxDefinitionList';
import { Login } from './pages/Login';

// 2. REACT QUERY MERKEZİNİ OLUŞTURUYORUZ
const queryClient = new QueryClient();

function App() {
  // Tarayıcı hafızasında token var mı kontrol ediyoruz
  const token = localStorage.getItem('token');

  // Token yoksa gösterilecek sayfa (Login)
  // Token varsa gösterilecek sayfalar (Sistem)
  const content = !token ? (
    <Login />
  ) : (
    <BrowserRouter>
      <div className="flex h-screen bg-slate-50">
        <Sidebar />
        <main className="flex-1 overflow-y-auto p-8">
          <Routes>
            <Route path="/" element={<Dashboard />} />
            <Route path="/products" element={<ProductList />} />
            <Route path="/customers" element={<CustomerList />} />
            <Route path="/purchases" element={<Purchases />} />
            <Route path="/sales" element={<Sales />} />
            <Route path="/adjustments" element={<Adjustments />} />
            <Route path="/movements" element={<ProductMovements />} />
            <Route path="/invoices" element={<Invoices />} />
            <Route path="/categories" element={<CategoryList />} />
            <Route path="/attributes" element={<ProductAttributeList />} />
            <Route path="/taxes" element={<TaxDefinitionList />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </main>
      </div>
    </BrowserRouter>
  );

  // 3. TÜM UYGULAMAYI "QUERY PROVIDER" İLE SARMALIYORUZ
  return (
    <QueryClientProvider client={queryClient}>
      {content}
    </QueryClientProvider>
  );
}

export default App;