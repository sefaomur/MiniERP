import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Sidebar } from './components/Sidebar';
import { Dashboard } from './pages/Dashboard';
import { ProductList } from './pages/ProductList';
import { CustomerList } from './pages/CustomerList';
import { Purchases } from './pages/Purchases';
import { Sales } from './pages/Sales';
import { Orders } from './pages/Orders';
import { ProductionOrders } from './pages/ProductionOrders';
import { Adjustments } from './pages/Adjustments';
import { ProductMovements } from './pages/ProductMovements';
import { Invoices } from './pages/Invoices';
import { Warehouse } from './pages/Warehouse';
import { CategoryList } from './pages/CategoryList';
import { ProductAttributeList } from './pages/ProductAttributeList';
import { OperationList } from './pages/OperationList';
import { TaxDefinitionList } from './pages/TaxDefinitionList';
import { Login } from './pages/Login';

const queryClient = new QueryClient();

function getUserRole(): string {
  try {
    const userStr = localStorage.getItem('user');
    if (!userStr) return '';
    const user = JSON.parse(userStr);
    return user?.role || user?.Role || '';
  } catch {
    return '';
  }
}

function App() {
  const token = localStorage.getItem('token');
  const role = getUserRole();
  const isWarehouse = role === 'Warehouse';

  const content = !token ? (
    <Login />
  ) : (
    <BrowserRouter>
      <div className="flex h-screen bg-slate-50">
        <Sidebar />
        <main className="flex-1 overflow-y-auto p-8">
          {isWarehouse ? (
            <Routes>
              <Route path="/warehouse" element={<Warehouse />} />
              <Route path="*" element={<Navigate to="/warehouse" replace />} />
            </Routes>
          ) : (
            <Routes>
              <Route path="/" element={<Dashboard />} />
              <Route path="/products" element={<ProductList />} />
              <Route path="/customers" element={<CustomerList />} />
              <Route path="/purchases" element={<Purchases />} />
              <Route path="/sales" element={<Sales />} />
              <Route path="/orders" element={<Orders />} />
              <Route path="/production-orders" element={<ProductionOrders />} />
              <Route path="/warehouse" element={<Warehouse />} />
              <Route path="/adjustments" element={<Adjustments />} />
              <Route path="/movements" element={<ProductMovements />} />
              <Route path="/invoices" element={<Invoices />} />
              <Route path="/categories" element={<CategoryList />} />
              <Route path="/attributes" element={<ProductAttributeList />} />
              <Route path="/operations" element={<OperationList />} />
              <Route path="/taxes" element={<TaxDefinitionList />} />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Routes>
          )}
        </main>
      </div>
    </BrowserRouter>
  );

  return (
    <QueryClientProvider client={queryClient}>
      {content}
    </QueryClientProvider>
  );
}

export default App;
