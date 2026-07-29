import { useState, type ReactNode } from 'react';
import { useLocation } from 'react-router-dom';
import { HelpCircle } from 'lucide-react';
import { PageInfoCard } from './PageInfoCard';
import { pageHelp, type PageHelp } from '../help/pageHelp';

type PageHeaderProps = {
  title: string;
  description?: ReactNode;
  /** Başlığın sağında yer alan aksiyonlar (buton, filtre vb.). */
  actions?: ReactNode;
  /** Rota kaydını geçersiz kılmak için sayfaya özel yardım içeriği. */
  help?: PageHelp;
};

export const PageHeader = ({ title, description, actions, help }: PageHeaderProps) => {
  const { pathname } = useLocation();
  const [isHelpOpen, setIsHelpOpen] = useState(false);
  const content = help ?? pageHelp[pathname];
  const panelId = 'page-help-panel';

  return (
    <div className="space-y-2.5">
      <div className="flex flex-col gap-2.5 sm:flex-row sm:items-center sm:justify-between">
        <div className="min-w-0">
          <div className="flex items-center gap-1.5">
            <h1 className="text-xl font-bold tracking-tight text-slate-900 sm:text-2xl">{title}</h1>
            {content && (
              <button
                type="button"
                onClick={() => setIsHelpOpen(v => !v)}
                aria-expanded={isHelpOpen}
                aria-controls={panelId}
                title="Bu sayfa nasıl kullanılır?"
                className={`rounded-full p-1.5 transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/30 ${
                  isHelpOpen
                    ? 'bg-brand-50 text-brand-600'
                    : 'text-slate-400 hover:bg-slate-100 hover:text-brand-600'
                }`}
              >
                <HelpCircle size={18} />
                <span className="sr-only">Sayfa kullanım bilgisi</span>
              </button>
            )}
          </div>
          {description && (
            <div className="mt-0.5 max-w-3xl text-sm leading-relaxed text-slate-500">{description}</div>
          )}
        </div>
        {actions && (
          <div className="flex shrink-0 flex-wrap items-center gap-2">{actions}</div>
        )}
      </div>

      {content && isHelpOpen && (
        <PageInfoCard id={panelId} help={content} onClose={() => setIsHelpOpen(false)} />
      )}
    </div>
  );
};
