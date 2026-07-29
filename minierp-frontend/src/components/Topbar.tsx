import { useEffect, useId, useRef, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ChevronRight, LogOut, Menu, Search } from 'lucide-react';
import {
  defaultHomePath,
  getPageMeta,
  getStoredUser,
  roleLabels,
} from '../auth/roles';
import { useConfirm } from './feedback';

type TopbarProps = {
  onMenuOpen: () => void;
  onOpenCommandPalette: () => void;
};

export const Topbar = ({ onMenuOpen, onOpenCommandPalette }: TopbarProps) => {
  const { pathname } = useLocation();
  const { title, section } = getPageMeta(pathname);
  const user = getStoredUser();
  const role = user?.role || '';
  const home = defaultHomePath(role);
  const confirm = useConfirm();

  const [menuOpen, setMenuOpen] = useState(false);
  const menuId = useId();
  const menuRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    setMenuOpen(false);
  }, [pathname]);

  useEffect(() => {
    if (!menuOpen) return;

    const onPointerDown = (e: MouseEvent) => {
      if (!menuRef.current?.contains(e.target as Node)) setMenuOpen(false);
    };
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setMenuOpen(false);
    };

    document.addEventListener('mousedown', onPointerDown);
    document.addEventListener('keydown', onKeyDown);
    return () => {
      document.removeEventListener('mousedown', onPointerDown);
      document.removeEventListener('keydown', onKeyDown);
    };
  }, [menuOpen]);

  const handleLogout = async () => {
    setMenuOpen(false);
    const ok = await confirm({
      title: 'Çıkış yap',
      message: 'Sistemden çıkış yapmak istediğinize emin misiniz?',
      confirmLabel: 'Çıkış yap',
      tone: 'danger',
    });
    if (!ok) return;
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    window.location.href = '/';
  };

  const isMac =
    typeof navigator !== 'undefined' && /Mac|iPhone|iPad/.test(navigator.platform);
  const shortcutHint = isMac ? '⌘K' : 'Ctrl K';

  return (
    <header className="sticky top-0 z-20 border-b border-slate-200 bg-white/90 backdrop-blur">
      <div className="flex h-14 items-center gap-3 px-4 sm:px-6 lg:px-8">
        <button
          type="button"
          onClick={onMenuOpen}
          aria-label="Menüyü aç"
          className="shell-icon-btn lg:hidden"
        >
          <Menu size={20} />
        </button>

        <nav aria-label="Konum" className="flex min-w-0 flex-1 items-center gap-1.5 text-sm">
          <Link
            to={home}
            className="hidden shrink-0 text-slate-400 transition hover:text-slate-700 sm:inline"
          >
            Ana sayfa
          </Link>
          {section && (
            <>
              <ChevronRight size={14} className="hidden shrink-0 text-slate-300 sm:inline" aria-hidden />
              <span className="hidden text-slate-400 sm:inline">{section}</span>
            </>
          )}
          <ChevronRight size={14} className="hidden shrink-0 text-slate-300 sm:inline" aria-hidden />
          <span className="truncate font-semibold text-slate-800">{title}</span>
        </nav>

        <button
          type="button"
          onClick={onOpenCommandPalette}
          className="shell-icon-btn sm:hidden"
          aria-label="Sayfa ara"
        >
          <Search size={18} />
        </button>

        <button
          type="button"
          onClick={onOpenCommandPalette}
          className="hidden min-w-[220px] items-center gap-2 rounded-lg border border-slate-200 bg-slate-50 px-3 py-2 text-left text-sm text-slate-500 transition hover:border-slate-300 hover:bg-white hover:text-slate-700 sm:inline-flex"
        >
          <Search size={16} className="shrink-0 text-slate-400" aria-hidden />
          <span className="flex-1 truncate">Sayfa ara…</span>
          <kbd className="rounded border border-slate-200 bg-white px-1.5 py-0.5 text-[10px] font-medium text-slate-400">
            {shortcutHint}
          </kbd>
        </button>

        <div className="relative" ref={menuRef}>
          <button
            type="button"
            onClick={() => setMenuOpen(v => !v)}
            aria-expanded={menuOpen}
            aria-controls={menuId}
            aria-haspopup="menu"
            className="flex items-center gap-2 rounded-lg p-1 pr-1.5 transition hover:bg-slate-100 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/30"
          >
            <div className="flex h-9 w-9 items-center justify-center rounded-full bg-brand-600 text-sm font-bold text-white">
              {(user?.fullName || 'K').charAt(0).toUpperCase()}
            </div>
            <div className="hidden min-w-0 text-left md:block">
              <p className="max-w-[140px] truncate text-sm font-medium leading-tight text-slate-800">
                {user?.fullName || 'Kullanıcı'}
              </p>
              <p className="truncate text-xs text-slate-500">{roleLabels[role] || role || 'Yetki yok'}</p>
            </div>
          </button>

          {menuOpen && (
            <div
              id={menuId}
              role="menu"
              aria-label="Kullanıcı menüsü"
              className="absolute right-0 z-30 mt-2 w-64 animate-fade-in-up overflow-hidden rounded-xl border border-slate-200 bg-white py-1 shadow-elevated"
            >
              <div className="border-b border-slate-100 px-3.5 py-3">
                <p className="truncate text-sm font-semibold text-slate-900">
                  {user?.fullName || 'Kullanıcı'}
                </p>
                <p className="mt-0.5 text-xs text-slate-500">{roleLabels[role] || role || 'Yetki yok'}</p>
                <p className="mt-1 truncate font-mono text-[11px] text-slate-400" title={user?.tenantId}>
                  {user?.tenantId || 'Firma yok'}
                </p>
              </div>
              <button
                type="button"
                role="menuitem"
                onClick={handleLogout}
                className="flex w-full items-center gap-2 px-3.5 py-2.5 text-sm font-medium text-rose-600 transition hover:bg-rose-50"
              >
                <LogOut size={16} aria-hidden />
                Çıkış yap
              </button>
            </div>
          )}
        </div>
      </div>
    </header>
  );
};
