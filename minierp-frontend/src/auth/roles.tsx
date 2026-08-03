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
  MonitorSmartphone,
  Gauge,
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

/** Menü bölümleri; sol menüdeki görünüm sırasını belirler. */
export const menuSections = [
  'Genel',
  'Satış',
  'Satın Alma',
  'Üretim',
  'Stok & Depo',
  'Finans',
  'Tanımlar',
] as const;

export type MenuSection = (typeof menuSections)[number];

export type MenuItem = {
  path: string;
  icon: ReactNode;
  label: string;
  roles: string[];
  section: MenuSection;
};

export const allMenuItems: MenuItem[] = [
  { path: '/', section: 'Genel', icon: <LayoutDashboard size={18} />, label: 'Dashboard', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Warehouse, Roles.Production, Roles.Accounting] },
  { path: '/planning', section: 'Genel', icon: <GitBranch size={18} />, label: 'Planlama (MRP)', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Production] },

  { path: '/orders', section: 'Satış', icon: <ClipboardList size={18} />, label: 'Satış Siparişleri', roles: [Roles.Admin, Roles.Sales] },
  { path: '/sales', section: 'Satış', icon: <Receipt size={18} />, label: 'Satış Belgeleri', roles: [Roles.Admin, Roles.Sales] },

  { path: '/purchase-orders', section: 'Satın Alma', icon: <ClipboardList size={18} />, label: 'Satın Alma Siparişleri', roles: [Roles.Admin, Roles.Purchasing] },
  { path: '/purchases', section: 'Satın Alma', icon: <ShoppingCart size={18} />, label: 'Satın Alma Belgeleri', roles: [Roles.Admin, Roles.Purchasing] },

  { path: '/production-orders', section: 'Üretim', icon: <Factory size={18} />, label: 'Üretim Emirleri', roles: [Roles.Admin, Roles.Production] },
  { path: '/shop-floor', section: 'Üretim', icon: <MonitorSmartphone size={18} />, label: 'Atölye Terminali', roles: [Roles.Admin, Roles.Production] },

  { path: '/products', section: 'Stok & Depo', icon: <Package size={18} />, label: 'Stok Yönetimi', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Warehouse, Roles.Production, Roles.Accounting] },
  { path: '/movements', section: 'Stok & Depo', icon: <ArrowRightLeft size={18} />, label: 'Ürün Hareketleri', roles: [Roles.Admin, Roles.Warehouse, Roles.Sales, Roles.Purchasing, Roles.Production, Roles.Accounting] },
  { path: '/warehouse', section: 'Stok & Depo', icon: <Warehouse size={18} />, label: 'Depo Onayı', roles: [Roles.Admin, Roles.Warehouse] },
  { path: '/warehouses', section: 'Stok & Depo', icon: <Building size={18} />, label: 'Depolar', roles: [Roles.Admin, Roles.Warehouse] },
  { path: '/stock-transfers', section: 'Stok & Depo', icon: <ArrowLeftRight size={18} />, label: 'Depo Transferleri', roles: [Roles.Admin, Roles.Warehouse] },
  { path: '/adjustments', section: 'Stok & Depo', icon: <ClipboardCheck size={18} />, label: 'Depo Sayım', roles: [Roles.Admin, Roles.Warehouse] },

  { path: '/invoices', section: 'Finans', icon: <FileText size={18} />, label: 'Faturalandırma', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Accounting] },
  { path: '/payments', section: 'Finans', icon: <Wallet size={18} />, label: 'Tahsilat / Ödeme', roles: [Roles.Admin, Roles.Accounting, Roles.Sales, Roles.Purchasing] },
  { path: '/reports', section: 'Finans', icon: <BarChart3 size={18} />, label: 'Maliyet / Kâr', roles: [Roles.Admin, Roles.Accounting] },
  { path: '/customers', section: 'Finans', icon: <Users size={18} />, label: 'Cari Yönetimi', roles: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Accounting] },

  { path: '/categories', section: 'Tanımlar', icon: <FolderTree size={18} />, label: 'Kategoriler', roles: [Roles.Admin] },
  { path: '/attributes', section: 'Tanımlar', icon: <Tags size={18} />, label: 'Ürün Özellikleri', roles: [Roles.Admin] },
  { path: '/operations', section: 'Tanımlar', icon: <Wrench size={18} />, label: 'Operasyonlar', roles: [Roles.Admin] },
  { path: '/work-centers', section: 'Tanımlar', icon: <Gauge size={18} />, label: 'İş Merkezleri', roles: [Roles.Admin] },
  { path: '/taxes', section: 'Tanımlar', icon: <BadgePercent size={18} />, label: 'Vergi Tanımları', roles: [Roles.Admin] },
  { path: '/users', section: 'Tanımlar', icon: <UserCog size={18} />, label: 'Kullanıcılar', roles: [Roles.Admin] },
];

export function getMenuForRole(role: string): MenuItem[] {
  return allMenuItems.filter(m => m.roles.includes(role));
}

/** Sol menü için bölümlere ayrılmış liste; boş bölümler atlanır. */
export function getGroupedMenuForRole(role: string): { section: MenuSection; items: MenuItem[] }[] {
  const items = getMenuForRole(role);
  return menuSections
    .map(section => ({ section, items: items.filter(i => i.section === section) }))
    .filter(group => group.items.length > 0);
}

/** Üst başlık çubuğunda gösterilecek sayfa adı. */
export function getPageMeta(pathname: string): { title: string; section?: MenuSection } {
  const item = allMenuItems.find(m => m.path === pathname);
  if (item) return { title: item.label, section: item.section };

  // Dinamik detay rotaları menüde yok; üst bardaki başlığı eşleştir.
  if (/^\/customers\/[^/]+$/.test(pathname)) {
    return { title: 'Cari Detayı', section: 'Finans' };
  }

  return { title: 'MiniERP' };
}

export function canAccessPath(role: string, path: string): boolean {
  const item = allMenuItems.find(m => m.path === path);
  if (!item) return role === Roles.Admin;
  return item.roles.includes(role);
}

export function defaultHomePath(_role: string): string {
  return '/';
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
