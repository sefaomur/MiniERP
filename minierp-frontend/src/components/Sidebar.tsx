import { useEffect } from 'react';
import { NavLink, useLocation } from 'react-router-dom';
import { Building2, PanelLeftClose, PanelLeftOpen, X } from 'lucide-react';
import { getGroupedMenuForRole, getStoredUser } from '../auth/roles';

type SidebarProps = {
  /** Mobil çekmece durumu; masaüstünde menü her zaman görünür. */
  isOpen: boolean;
  onClose: () => void;
  /** Masaüstü daraltılmış (ikon rail) görünümü. */
  collapsed: boolean;
  onCollapsedChange: (collapsed: boolean) => void;
};

export const Sidebar = ({ isOpen, onClose, collapsed, onCollapsedChange }: SidebarProps) => {
  const user = getStoredUser();
  const role = user?.role || '';
  const groups = getGroupedMenuForRole(role);
  const location = useLocation();

  // Mobilde sayfa değişince çekmece kapanır.
  useEffect(() => {
    onClose();
  }, [location.pathname, onClose]);

  return (
    <>
      {isOpen && (
        <div
          className="fixed inset-0 z-30 bg-slate-900/50 animate-fade-in lg:hidden"
          onClick={onClose}
          aria-hidden="true"
        />
      )}

      <aside
        className={`fixed inset-y-0 left-0 z-40 flex flex-col bg-slate-900 text-slate-300 shadow-2xl
                    transition-[width,transform] duration-300 ease-out
                    lg:static lg:z-auto lg:translate-x-0 lg:shadow-none
                    ${isOpen ? 'translate-x-0' : '-translate-x-full'}
                    ${collapsed ? 'w-72 lg:w-20' : 'w-72'}`}
      >
        <div
          className={`flex items-center border-b border-slate-800 ${
            collapsed ? 'gap-2 px-3 py-4 lg:flex-col lg:gap-3 lg:px-2 lg:py-4' : 'gap-3 px-5 py-4'
          }`}
        >
          <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-brand-600 shadow-sm">
            <Building2 size={20} className="text-white" aria-hidden />
          </div>

          <div className={`min-w-0 flex-1 ${collapsed ? 'lg:hidden' : ''}`}>
            <p className="truncate font-bold leading-tight text-white">MiniERP</p>
            <p className="truncate text-xs text-slate-500" title={user?.tenantId}>
              {user?.tenantId || 'Firma yok'}
            </p>
          </div>

          <button
            type="button"
            onClick={onClose}
            aria-label="Menüyü kapat"
            className="rounded-lg p-1.5 text-slate-400 transition hover:bg-slate-800 hover:text-white lg:hidden"
          >
            <X size={18} />
          </button>

          <button
            type="button"
            onClick={() => onCollapsedChange(!collapsed)}
            aria-label={collapsed ? 'Menüyü genişlet' : 'Menüyü daralt'}
            aria-pressed={collapsed}
            title={collapsed ? 'Menüyü genişlet' : 'Menüyü daralt'}
            className="hidden rounded-lg p-1.5 text-slate-400 transition hover:bg-slate-800 hover:text-white lg:inline-flex"
          >
            {collapsed ? <PanelLeftOpen size={18} /> : <PanelLeftClose size={18} />}
          </button>
        </div>

        <nav className={`scrollbar-slim flex-1 overflow-y-auto py-4 ${collapsed ? 'px-2 lg:px-2' : 'px-3'}`}>
          {groups.map(group => (
            <div key={group.section} className={`mb-5 last:mb-0 ${collapsed ? 'lg:mb-3' : ''}`}>
              <p
                className={`px-3 pb-2 text-[11px] font-semibold uppercase tracking-wider text-slate-500 ${
                  collapsed ? 'lg:sr-only' : ''
                }`}
              >
                {group.section}
              </p>
              {collapsed && (
                <div className="mb-2 hidden px-1 lg:block" aria-hidden>
                  <div className="mx-auto h-px w-6 bg-slate-700/80" />
                </div>
              )}
              <div className="space-y-0.5">
                {group.items.map(item => (
                  <NavLink
                    key={item.path}
                    to={item.path}
                    end={item.path === '/'}
                    title={item.label}
                    aria-label={item.label}
                    className={({ isActive }) =>
                      `group relative flex items-center rounded-lg text-sm transition
                       ${collapsed ? 'gap-3 px-3 py-2.5 lg:justify-center lg:px-0 lg:py-2.5' : 'gap-3 px-3 py-2.5'}
                       ${
                         isActive
                           ? 'bg-brand-600/15 font-semibold text-white'
                           : 'text-slate-400 hover:bg-slate-800/70 hover:text-white'
                       }`
                    }
                  >
                    {({ isActive }) => (
                      <>
                        {isActive && (
                          <span
                            className={`absolute inset-y-1.5 left-0 w-0.5 rounded-full bg-brand-500 ${
                              collapsed ? 'lg:inset-y-2' : ''
                            }`}
                          />
                        )}
                        <span
                          className={
                            isActive ? 'text-brand-400' : 'text-slate-500 group-hover:text-slate-300'
                          }
                        >
                          {item.icon}
                        </span>
                        <span className={`truncate ${collapsed ? 'lg:hidden' : ''}`}>{item.label}</span>
                      </>
                    )}
                  </NavLink>
                ))}
              </div>
            </div>
          ))}
        </nav>
      </aside>
    </>
  );
};
