import { NavLink } from 'react-router-dom';
import { LogOut, Building2 } from 'lucide-react';
import { getMenuForRole, getStoredUser, roleLabels } from '../auth/roles';

export const Sidebar = () => {
  const user = getStoredUser();
  const role = user?.role || '';
  const menuItems = getMenuForRole(role);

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

      <div className="flex-1 py-6 flex flex-col gap-2 px-4 overflow-y-auto">
        {menuItems.map(item => (
          <NavLink
            key={item.path}
            to={item.path}
            end={item.path === '/'}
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
          <p className="text-sm text-white font-medium truncate" title={user?.fullName}>
            {user?.fullName || 'Kullanıcı'}
          </p>
          <p className="text-xs text-slate-400 truncate mt-0.5" title={user?.tenantId}>
            {user?.tenantId || 'Firma Yok'}
          </p>
          <span className="inline-block mt-2 px-2 py-1 bg-blue-500/20 text-blue-400 text-[10px] uppercase font-bold rounded tracking-wider">
            {roleLabels[role] || role || 'Yetki Yok'}
          </span>
        </div>

        <button
          type="button"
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
