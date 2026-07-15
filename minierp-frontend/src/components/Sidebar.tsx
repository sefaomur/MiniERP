import { NavLink } from 'react-router-dom';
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
  BadgePercent
} from 'lucide-react';

export const Sidebar = () => {
  // Giriş yaparken tarayıcıya kaydettiğimiz kullanıcı bilgilerini (isim, rol, firma) çekiyoruz
  const userStr = localStorage.getItem('user');
  const user = userStr ? JSON.parse(userStr) : null;

  // Çıkış Yapma Fonksiyonu
  const handleLogout = () => {
    if (window.confirm('Sistemden çıkış yapmak istediğinize emin misiniz?')) {
      // Kasadaki token'ı ve kullanıcı bilgilerini çöpe atıyoruz
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      
      // Sayfayı yenileyerek App.tsx'in bizi kapı dışarı edip Login'e atmasını sağlıyoruz
      window.location.href = '/'; 
    }
  };

  // Menü elemanları
  const menuItems = [
    { path: '/', icon: <LayoutDashboard size={20} />, label: 'Dashboard' },
    { path: '/products', icon: <Package size={20} />, label: 'Stok Yönetimi' },
    { path: '/customers', icon: <Users size={20} />, label: 'Cari Yönetimi' },
    { path: '/purchases', icon: <ShoppingCart size={20} />, label: 'Satın Alma' },
    { path: '/sales', icon: <Receipt size={20} />, label: 'Satış' },
    { path: '/adjustments', icon: <ClipboardCheck size={20} />, label: 'Depo Sayım' },
    { path: '/movements', icon: <ArrowRightLeft size={20} />, label: 'Ürün Hareketleri' },
    { path: '/invoices', icon: <FileText size={20} />, label: 'Faturalandırma' },
    { path: '/categories', icon: <FolderTree size={20} />, label: 'Kategoriler' },
    { path: '/attributes', icon: <Tags size={20} />, label: 'Ürün Özellikleri' },
    { path: '/taxes', icon: <BadgePercent size={20} />, label: 'Vergi Tanımları' },
  ];

  return (
    <div className="w-64 bg-slate-900 text-slate-300 flex flex-col h-full shadow-2xl">
      
      {/* Üst Kısım: Logo */}
      <div className="p-6 flex items-center gap-3 border-b border-slate-800">
        <div className="bg-blue-600 p-2 rounded-lg">
          <Building2 size={24} className="text-white" />
        </div>
        <div>
          <h2 className="text-white font-bold text-lg leading-tight">MiniERP</h2>
          <p className="text-xs text-slate-500">Yönetim Sistemi</p>
        </div>
      </div>

      {/* Orta Kısım: Menü Linkleri */}
      <div className="flex-1 py-6 flex flex-col gap-2 px-4">
        {menuItems.map((item) => (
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

      {/* Alt Kısım: Kullanıcı Profili ve Çıkış Butonu */}
      <div className="p-4 border-t border-slate-800">
        
        {/* Kullanıcı Kartı */}
        <div className="bg-slate-800 rounded-xl p-4 mb-3 shadow-inner">
          <p className="text-sm text-white font-medium truncate" title={user?.fullName || user?.FullName}>
            {user?.fullName || user?.FullName || 'Kullanıcı'}
          </p>
          <p className="text-xs text-slate-400 truncate mt-0.5" title={user?.tenantId || user?.TenantId}>
            {user?.tenantId || user?.TenantId || 'Firma Yok'}
          </p>
          <span className="inline-block mt-2 px-2 py-1 bg-blue-500/20 text-blue-400 text-[10px] uppercase font-bold rounded tracking-wider">
            {user?.role || user?.Role || 'Yetki Yok'}
          </span>
        </div>

        {/* Çıkış Butonu */}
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