import { NavLink } from 'react-router-dom';
import type { ReactNode } from 'react';
import {
  LayoutDashboard,
  Package,
  Users,
  ArrowRightLeft,
  LogOut,
  Building2,
  FolderTree,
  Tags,
  ShoppingCart,
  Receipt,
  ClipboardCheck,
  FileText,
  BadgePercent,
  Warehouse,
  Wrench,
  ClipboardList,
  Factory,
} from 'lucide-react';

type MenuItem = { path: string; icon: ReactNode; label: string };

const adminMenu: MenuItem[] = [
  { path: '/', icon: <LayoutDashboard size={20} />, label: 'Dashboard' },
  { path: '/products', icon: <Package size={20} />, label: 'Stok Yönetimi' },
  { path: '/customers', icon: <Users size={20} />, label: 'Cari Yönetimi' },
  { path: '/orders', icon: <ClipboardList size={20} />, label: 'Satış Siparişleri' },
  { path: '/production-orders', icon: <Factory size={20} />, label: 'Üretim Emirleri' },
  { path: '/purchases', icon: <ShoppingCart size={20} />, label: 'Satın Alma' },
  { path: '/sales', icon: <Receipt size={20} />, label: 'Satış' },
  { path: '/warehouse', icon: <Warehouse size={20} />, label: 'Depo Onayı' },
  { path: '/adjustments', icon: <ClipboardCheck size={20} />, label: 'Depo Sayım' },
  { path: '/movements', icon: <ArrowRightLeft size={20} />, label: 'Ürün Hareketleri' },
  { path: '/invoices', icon: <FileText size={20} />, label: 'Faturalandırma' },
  { path: '/categories', icon: <FolderTree size={20} />, label: 'Kategoriler' },
  { path: '/attributes', icon: <Tags size={20} />, label: 'Ürün Özellikleri' },
  { path: '/operations', icon: <Wrench size={20} />, label: 'Operasyonlar' },
  { path: '/taxes', icon: <BadgePercent size={20} />, label: 'Vergi Tanımları' },
];

const warehouseMenu: MenuItem[] = [
  { path: '/warehouse', icon: <Warehouse size={20} />, label: 'Depo Onayı' },
];

export const Sidebar = () => {
  const userStr = localStorage.getItem('user');
  const user = userStr ? JSON.parse(userStr) : null;
  const role = user?.role || user?.Role || '';
  const isWarehouse = role === 'Warehouse';
  const menuItems = isWarehouse ? warehouseMenu : adminMenu;

  const handleLogout = () => {
    if (window.confirm('Sistemden çıkış yapmak istediğinize emin misiniz?')) {
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      window.location.href = '/';
    }
  };

  return (
    <div className="w-64 bg-slate-900 text-slate-300 flex flex-col h-full shadow-2xl">
      <div className="p-6 flex items-center gap-3 border-b border-slate-800">
        <div className="bg-blue-600 p-2 rounded-lg">
          <Building2 size={24} className="text-white" />
        </div>
        <div>
          <h2 className="text-white font-bold text-lg leading-tight">MiniERP</h2>
          <p className="text-xs text-slate-500">Yönetim Sistemi</p>
        </div>
      </div>

      <div className="flex-1 py-6 flex flex-col gap-2 px-4">
        {menuItems.map(item => (
          <NavLink
            key={item.path}
            to={item.path}
            className={({ isActive }) =>
              `flex items-center gap-3 px-4 py-3 rounded-lg transition-all duration-200 ${
                isActive
                  ? 'bg-blue-600 text-white shadow-md'
                  : 'hover:bg-slate-800 hover:text-white'
              }`
            }
          >
            {item.icon}
            <span className="font-medium">{item.label}</span>
          </NavLink>
        ))}
      </div>

      <div className="p-4 border-t border-slate-800">
        <div className="bg-slate-800 rounded-xl p-4 mb-3 shadow-inner">
          <p className="text-sm text-white font-medium truncate" title={user?.fullName || user?.FullName}>
            {user?.fullName || user?.FullName || 'Kullanıcı'}
          </p>
          <p className="text-xs text-slate-400 truncate mt-0.5" title={user?.tenantId || user?.TenantId}>
            {user?.tenantId || user?.TenantId || 'Firma Yok'}
          </p>
          <span className="inline-block mt-2 px-2 py-1 bg-blue-500/20 text-blue-400 text-[10px] uppercase font-bold rounded tracking-wider">
            {role || 'Yetki Yok'}
          </span>
        </div>

        <button
          onClick={handleLogout}
          className="w-full flex items-center justify-center gap-2 px-4 py-2.5 bg-red-500/10 text-red-400 hover:bg-red-500 hover:text-white rounded-lg transition-colors"
        >
          <LogOut size={18} />
          <span className="font-medium">Çıkış Yap</span>
        </button>
      </div>
    </div>
  );
};
