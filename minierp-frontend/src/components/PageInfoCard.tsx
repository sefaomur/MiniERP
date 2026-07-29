import { Lightbulb, X } from 'lucide-react';
import type { PageHelp } from '../help/pageHelp';

type PageInfoCardProps = {
  help: PageHelp;
  onClose: () => void;
  id?: string;
};

export const PageInfoCard = ({ help, onClose, id }: PageInfoCardProps) => (
  <div
    id={id}
    className="animate-fade-in-up rounded-2xl border border-brand-100 bg-brand-50/60 p-4 sm:p-5"
  >
    <div className="flex items-start justify-between gap-3">
      <div className="flex items-center gap-2">
        <Lightbulb size={16} className="text-brand-600" />
        <h2 className="text-sm font-semibold text-slate-900">Bu sayfa nasıl kullanılır?</h2>
      </div>
      <button
        type="button"
        onClick={onClose}
        aria-label="Bilgi kartını kapat"
        className="shrink-0 rounded-lg p-1 text-slate-400 transition hover:bg-white hover:text-slate-700"
      >
        <X size={16} />
      </button>
    </div>

    <p className="mt-2 text-sm text-slate-700">{help.summary}</p>

    <ol className="mt-3 space-y-2">
      {help.steps.map((step, i) => (
        <li key={i} className="flex gap-2.5 text-sm text-slate-700">
          <span className="mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-brand-600 text-[11px] font-bold text-white">
            {i + 1}
          </span>
          <span className="min-w-0">{step}</span>
        </li>
      ))}
    </ol>

    {help.notes && help.notes.length > 0 && (
      <ul className="mt-3 space-y-1.5 border-t border-brand-100 pt-3">
        {help.notes.map((note, i) => (
          <li key={i} className="flex gap-2 text-xs text-slate-600">
            <span aria-hidden="true" className="mt-1.5 h-1 w-1 shrink-0 rounded-full bg-slate-400" />
            <span className="min-w-0">{note}</span>
          </li>
        ))}
      </ul>
    )}
  </div>
);
