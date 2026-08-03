import { Link } from 'react-router-dom';
import type { LucideIcon } from 'lucide-react';
import { ArrowUpRight } from 'lucide-react';

export type MetricTone = 'brand' | 'emerald' | 'amber' | 'rose' | 'violet' | 'sky' | 'slate';

const toneStyles: Record<MetricTone, { wrap: string; icon: string }> = {
  brand: { wrap: 'bg-brand-50', icon: 'text-brand-600' },
  emerald: { wrap: 'bg-emerald-50', icon: 'text-emerald-600' },
  amber: { wrap: 'bg-amber-50', icon: 'text-amber-600' },
  rose: { wrap: 'bg-rose-50', icon: 'text-rose-600' },
  violet: { wrap: 'bg-violet-50', icon: 'text-violet-600' },
  sky: { wrap: 'bg-sky-50', icon: 'text-sky-600' },
  slate: { wrap: 'bg-slate-100', icon: 'text-slate-600' },
};

export type MetricItem = {
  label: string;
  value: string | number;
  detail?: string;
  icon: LucideIcon;
  tone?: MetricTone;
  href?: string;
};

export function MetricStrip({ items }: { items: MetricItem[] }) {
  return (
    <div className="grid grid-cols-2 gap-3 xl:grid-cols-6 lg:grid-cols-3">
      {items.map(item => {
        const tone = toneStyles[item.tone ?? 'brand'];
        const Icon = item.icon;
        const body = (
          <div className="card group flex h-full items-start gap-3 p-4 transition hover:shadow-card-hover">
            <div className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-lg ${tone.wrap} ${tone.icon}`}>
              <Icon size={18} aria-hidden />
            </div>
            <div className="min-w-0 flex-1">
              <p className="truncate text-xs font-medium text-slate-500">{item.label}</p>
              <p className="mt-0.5 truncate text-lg font-bold tracking-tight text-slate-900">{item.value}</p>
              {item.detail && <p className="mt-0.5 truncate text-[11px] text-slate-400">{item.detail}</p>}
            </div>
            {item.href && (
              <ArrowUpRight
                size={14}
                className="mt-0.5 shrink-0 text-slate-300 transition group-hover:text-brand-600"
                aria-hidden
              />
            )}
          </div>
        );

        return item.href ? (
          <Link
            key={item.label}
            to={item.href}
            className="block h-full rounded-2xl focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-brand-500/20"
          >
            {body}
          </Link>
        ) : (
          <div key={item.label}>{body}</div>
        );
      })}
    </div>
  );
}

export function MetricStripSkeleton({ count = 6 }: { count?: number }) {
  return (
    <div className="grid grid-cols-2 gap-3 xl:grid-cols-6 lg:grid-cols-3">
      {Array.from({ length: count }).map((_, i) => (
        <div key={i} className="card flex items-start gap-3 p-4">
          <div className="skeleton h-9 w-9 shrink-0 rounded-lg" />
          <div className="min-w-0 flex-1 space-y-2">
            <div className="skeleton h-3 w-16" />
            <div className="skeleton h-5 w-20" />
          </div>
        </div>
      ))}
    </div>
  );
}
