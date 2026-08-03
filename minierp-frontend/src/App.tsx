import { useCallback, useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Sidebar } from './components/Sidebar';
import { Topbar } from './components/Topbar';
import { CommandPalette } from './components/CommandPalette';
import { Dashboard } from './pages/Dashboard';
import { ProductList } from './pages/ProductList';
import { CustomerList } from './pages/CustomerList';
import { CustomerDetail } from './pages/CustomerDetail';
import { Purchases } from './pages/Purchases';
import { PurchaseOrders } from './pages/PurchaseOrders';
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
import { WorkCenterList } from './pages/WorkCenterList';
import { ShopFloor } from './pages/ShopFloor';
import { TaxDefinitionList } from './pages/TaxDefinitionList';
import { UserList } from './pages/UserList';
import { WarehouseList } from './pages/WarehouseList';
import { StockTransfers } from './pages/StockTransfers';
import { Planning } from './pages/Planning';
import { Payments } from './pages/Payments';
import { Reports } from './pages/Reports';
import { Login } from './pages/Login';
import { ConfirmProvider, ToastProvider } from './components/feedback';
import { canAccessPath, defaultHomePath, getStoredUser } from './auth/roles';

const queryClient = new QueryClient();
const SIDEBAR_COLLAPSED_KEY = 'minierp.sidebar.collapsed';

function RoleRoute({ path, element }: { path: string; element: React.ReactNode }) {
  const role = getStoredUser()?.role || '';
  if (!canAccessPath(role, path)) {
    return <Navigate to={defaultHomePath(role)} replace />;
  }
  return <>{element}</>;
}

function readSidebarCollapsed(): boolean {
  try {
    return localStorage.getItem(SIDEBAR_COLLAPSED_KEY) === '1';
  } catch {
    return false;
  }
}

function Shell({ children }: { children: ReactNode }) {
  const [isMenuOpen, setIsMenuOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(readSidebarCollapsed);
  const [commandOpen, setCommandOpen] = useState(false);
  const closeMenu = useCallback(() => setIsMenuOpen(false), []);
  const openCommandPalette = useCallback(() => setCommandOpen(true), []);
  const closeCommandPalette = useCallback(() => setCommandOpen(false), []);

  const handleCollapsedChange = useCallback((collapsed: boolean) => {
    setSidebarCollapsed(collapsed);
    try {
      localStorage.setItem(SIDEBAR_COLLAPSED_KEY, collapsed ? '1' : '0');
    } catch {
      /* private mode */
    }
  }, []);

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        setCommandOpen(true);
      }
    };
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, []);

  return (
    <div className="flex h-screen overflow-hidden bg-slate-50">
      <Sidebar
        isOpen={isMenuOpen}
        onClose={closeMenu}
        collapsed={sidebarCollapsed}
        onCollapsedChange={handleCollapsedChange}
      />
      <div className="flex min-w-0 flex-1 flex-col">
        <Topbar onMenuOpen={() => setIsMenuOpen(true)} onOpenCommandPalette={openCommandPalette} />
        <main className="scrollbar-slim flex-1 overflow-y-auto">
          <div className="mx-auto max-w-[1600px] p-4 sm:p-5 lg:p-6">{children}</div>
        </main>
      </div>
      <CommandPalette isOpen={commandOpen} onClose={closeCommandPalette} />
    </div>
  );
}

function App() {
  const token = localStorage.getItem('token');
  const role = getStoredUser()?.role || '';
  const home = defaultHomePath(role);

  const content = !token ? (
    <Login />
  ) : (
    <BrowserRouter>
      <Shell>
        <Routes>
          <Route path="/" element={<RoleRoute path="/" element={<Dashboard />} />} />
          <Route path="/products" element={<RoleRoute path="/products" element={<ProductList />} />} />
          <Route path="/customers" element={<RoleRoute path="/customers" element={<CustomerList />} />} />
          <Route path="/customers/:id" element={<RoleRoute path="/customers" element={<CustomerDetail />} />} />
          <Route path="/purchases" element={<RoleRoute path="/purchases" element={<Purchases />} />} />
          <Route path="/purchase-orders" element={<RoleRoute path="/purchase-orders" element={<PurchaseOrders />} />} />
          <Route path="/sales" element={<RoleRoute path="/sales" element={<Sales />} />} />
          <Route path="/orders" element={<RoleRoute path="/orders" element={<Orders />} />} />
          <Route path="/planning" element={<RoleRoute path="/planning" element={<Planning />} />} />
          <Route path="/payments" element={<RoleRoute path="/payments" element={<Payments />} />} />
          <Route path="/reports" element={<RoleRoute path="/reports" element={<Reports />} />} />
          <Route path="/production-orders" element={<RoleRoute path="/production-orders" element={<ProductionOrders />} />} />
          <Route path="/shop-floor" element={<RoleRoute path="/shop-floor" element={<ShopFloor />} />} />
          <Route path="/warehouse" element={<RoleRoute path="/warehouse" element={<Warehouse />} />} />
          <Route path="/warehouses" element={<RoleRoute path="/warehouses" element={<WarehouseList />} />} />
          <Route path="/stock-transfers" element={<RoleRoute path="/stock-transfers" element={<StockTransfers />} />} />
          <Route path="/adjustments" element={<RoleRoute path="/adjustments" element={<Adjustments />} />} />
          <Route path="/movements" element={<RoleRoute path="/movements" element={<ProductMovements />} />} />
          <Route path="/invoices" element={<RoleRoute path="/invoices" element={<Invoices />} />} />
          <Route path="/categories" element={<RoleRoute path="/categories" element={<CategoryList />} />} />
          <Route path="/attributes" element={<RoleRoute path="/attributes" element={<ProductAttributeList />} />} />
          <Route path="/operations" element={<RoleRoute path="/operations" element={<OperationList />} />} />
          <Route path="/work-centers" element={<RoleRoute path="/work-centers" element={<WorkCenterList />} />} />
          <Route path="/taxes" element={<RoleRoute path="/taxes" element={<TaxDefinitionList />} />} />
          <Route path="/users" element={<RoleRoute path="/users" element={<UserList />} />} />
          <Route path="*" element={<Navigate to={home} replace />} />
        </Routes>
      </Shell>
    </BrowserRouter>
  );

  return (
    <QueryClientProvider client={queryClient}>
      <ToastProvider>
        <ConfirmProvider>{content}</ConfirmProvider>
      </ToastProvider>
    </QueryClientProvider>
  );
}

export default App;
