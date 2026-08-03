import type { ReactNode } from 'react';
import { CircleAlert, RefreshCw } from 'lucide-react';

export function formatMoney(n: number) {
  return n.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 0 });
}

export function formatDate(value: string) {
  return new Intl.DateTimeFormat('tr-TR', { day: '2-digit', month: 'short' }).format(new Date(value));
}

export function DashboardShell({
  title,
  description,
  refreshing,
  onRefresh,
  children,
}: {
  title: string;
  description: string;
  refreshing?: boolean;
  onRefresh: () => void;
  children: ReactNode;
}) {
  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-slate-900 sm:text-2xl">{title}</h1>
          <p className="mt-1 text-sm text-slate-500">{description}</p>
        </div>
        <button type="button" onClick={onRefresh} disabled={refreshing} className="btn-secondary">
          <RefreshCw size={16} className={refreshing ? 'animate-spin' : ''} aria-hidden />
          Yenile
        </button>
      </div>
      {children}
    </div>
  );
}

export function DashboardErrorState({ onRetry, fetching }: { onRetry: () => void; fetching?: boolean }) {
  return (
    <div className="card flex flex-col items-center gap-3 p-10 text-center">
      <CircleAlert size={28} className="text-rose-500" aria-hidden />
      <div>
        <p className="text-sm font-semibold text-slate-800">Dashboard yüklenemedi</p>
        <p className="mt-1 text-xs text-slate-500">Sunucuya ulaşılamadı. Bağlantınızı kontrol edip tekrar deneyin.</p>
      </div>
      <button type="button" onClick={onRetry} disabled={fetching} className="btn-secondary">
        <RefreshCw size={16} className={fetching ? 'animate-spin' : ''} aria-hidden />
        Tekrar dene
      </button>
    </div>
  );
}

export function documentKindLabel(kind: number) {
  return kind === 2 ? 'İrsaliye' : 'Fatura';
}

export function invoiceTypeLabel(type: number) {
  return type === 1 ? 'Satış' : 'Alış';
}
