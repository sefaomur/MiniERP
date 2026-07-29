import type { ReactNode } from 'react';

type StatusBadgeProps = {
  children: ReactNode;
  tone?: 'slate' | 'blue' | 'emerald' | 'amber' | 'rose' | 'violet';
};

const toneClass: Record<NonNullable<StatusBadgeProps['tone']>, string> = {
  slate: 'bg-slate-100 text-slate-600 border-slate-200',
  blue: 'bg-blue-50 text-blue-700 border-blue-100',
  emerald: 'bg-emerald-50 text-emerald-700 border-emerald-100',
  amber: 'bg-amber-50 text-amber-700 border-amber-100',
  rose: 'bg-rose-50 text-rose-700 border-rose-100',
  violet: 'bg-violet-50 text-violet-700 border-violet-100',
};

export const StatusBadge = ({ children, tone = 'slate' }: StatusBadgeProps) => (
  <span className={`inline-flex items-center gap-0.5 rounded-md border px-2 py-0.5 text-xs font-semibold ${toneClass[tone]}`}>
    {children}
  </span>
);
