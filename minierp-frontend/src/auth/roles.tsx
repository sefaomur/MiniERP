import type { ReactNode } from 'react';
import {
  LayoutDashboard,
  Package,
  Users,
  ArrowRightLeft,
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
  UserCog,
  Building,
  ArrowLeftRight,
  GitBranch,
  Wallet,
  BarChart3,
} from 'lucide-react';

export const Roles = {
  Admin: 'Admin',
  Sales: 'Sales',
  Purchasing: 'Purchasing',
  Warehouse: 'Warehouse',
  Production: 'Production',
  Accounting: 'Accounting',
} as const;

export type AppRole = (typeof Roles)[keyof typeof Roles];

export const roleLabels: Record<string, string> = {
  Admin: 'Yönetici',
  Sales: 'Satış',
  Purchasing: 'Satın Alma',
  Warehouse: 'Depo',
  Production: 'Üretim',
  Accounting: 'Muhasebe',
};

export type MenuItem = { path: string; icon: ReactNode; label: string; roles: string[] };

export const allMenuItems: MenuItem[] = [
  { path: '/', icon: <LayoutDashboard size={20} />, label: 'Dashboard', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Production, Roles.Accounting] },
  { path: '/planning', icon: <GitBranch size={20} />, label: 'Planlama (MRP)', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Production] },
  { path: '/products', icon: <Package size={20} />, label: 'Stok Yönetimi', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Warehouse, Roles.Production, Roles.Accounting] },
  { path: '/customers', icon: <Users size={20} />, label: 'Cari Yönetimi', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Accounting] },
  { path: '/orders', icon: <ClipboardList size={20} />, label: 'Satış Siparişleri', roles: [Roles.Admin, Roles.Sales] },
  { path: '/purchase-orders', icon: <ClipboardList size={20} />, label: 'Satın Alma Siparişleri', roles: [Roles.Admin, Roles.Purchasing] },
  { path: '/production-orders', icon: <Factory size={20} />, label: 'Üretim Emirleri', roles: [Roles.Admin, Roles.Production] },
  { path: '/purchases', icon: <ShoppingCart size={20} />, label: 'Satın Alma Belgeleri', roles: [Roles.Admin, Roles.Purchasing] },
  { path: '/sales', icon: <Receipt size={20} />, label: 'Satış', roles: [Roles.Admin, Roles.Sales] },
  { path: '/warehouse', icon: <Warehouse size={20} />, label: 'Depo Onayı', roles: [Roles.Admin, Roles.Warehouse] },
  { path: '/warehouses', icon: <Building size={20} />, label: 'Depolar', roles: [Roles.Admin, Roles.Warehouse] },
  { path: '/stock-transfers', icon: <ArrowLeftRight size={20} />, label: 'Depo Transferleri', roles: [Roles.Admin, Roles.Warehouse] },
  { path: '/adjustments', icon: <ClipboardCheck size={20} />, label: 'Depo Sayım', roles: [Roles.Admin, Roles.Warehouse] },
  { path: '/movements', icon: <ArrowRightLeft size={20} />, label: 'Ürün Hareketleri', roles: [Roles.Admin, Roles.Warehouse, Roles.Sales, Roles.Purchasing, Roles.Production, Roles.Accounting] },
  { path: '/invoices', icon: <FileText size={20} />, label: 'Faturalandırma', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Accounting] },
  { path: '/payments', icon: <Wallet size={20} />, label: 'Tahsilat / Ödeme', roles: [Roles.Admin, Roles.Accounting, Roles.Sales, Roles.Purchasing] },
  { path: '/reports', icon: <BarChart3 size={20} />, label: 'Maliyet / Kâr', roles: [Roles.Admin, Roles.Accounting] },
  { path: '/categories', icon: <FolderTree size={20} />, label: 'Kategoriler', roles: [Roles.Admin] },
  { path: '/attributes', icon: <Tags size={20} />, label: 'Ürün Özellikleri', roles: [Roles.Admin] },
  { path: '/operations', icon: <Wrench size={20} />, label: 'Operasyonlar', roles: [Roles.Admin] },
  { path: '/taxes', icon: <BadgePercent size={20} />, label: 'Vergi Tanımları', roles: [Roles.Admin] },
  { path: '/users', icon: <UserCog size={20} />, label: 'Kullanıcılar', roles: [Roles.Admin] },
];

export function getMenuForRole(role: string): MenuItem[] {
  return allMenuItems.filter(m => m.roles.includes(role));
}

export function canAccessPath(role: string, path: string): boolean {
  const item = allMenuItems.find(m => m.path === path);
  if (!item) return role === Roles.Admin;
  return item.roles.includes(role);
}

export function defaultHomePath(role: string): string {
  switch (role) {
    case Roles.Warehouse:
      return '/warehouse';
    case Roles.Production:
      return '/production-orders';
    case Roles.Sales:
      return '/orders';
    case Roles.Purchasing:
      return '/purchase-orders';
    case Roles.Accounting:
      return '/payments';
    default:
      return '/';
  }
}

export function getStoredUser(): { fullName: string; role: string; tenantId: string } | null {
  try {
    const raw = localStorage.getItem('user');
    if (!raw) return null;
    const u = JSON.parse(raw);
    return {
      fullName: u.fullName || u.FullName || '',
      role: u.role || u.Role || '',
      tenantId: u.tenantId || u.TenantId || '',
    };
  } catch {
    return null;
  }
}
