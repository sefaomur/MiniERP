import { Link } from 'react-router-dom';
import { ArrowUpRight } from 'lucide-react';
import type { ReactNode } from 'react';

export type WorkQueueColumn<T> = {
  key: string;
  header: string;
  className?: string;
  render: (row: T) => ReactNode;
};

type WorkQueueProps<T> = {
  title: string;
  description?: string;
  rows: T[];
  columns: WorkQueueColumn<T>[];
  getKey: (row: T) => string;
  hrefForRow?: (row: T) => string | undefined;
  emptyMessage?: string;
  viewAllHref?: string;
  viewAllLabel?: string;
};

export function WorkQueue<T>({
  title,
  description,
  rows,
  columns,
  getKey,
  hrefForRow,
  emptyMessage = 'Takip edilecek kayıt yok.',
  viewAllHref,
  viewAllLabel = 'Tümünü gör',
}: WorkQueueProps<T>) {
  return (
    <section className="card overflow-hidden">
      <div className="flex items-start justify-between gap-3 border-b border-slate-100 px-4 py-3 sm:px-5">
        <div className="min-w-0">
          <h2 className="text-sm font-semibold text-slate-900">{title}</h2>
          {description && <p className="mt-0.5 text-xs text-slate-500">{description}</p>}
        </div>
        {viewAllHref && (
          <Link
            to={viewAllHref}
            className="inline-flex shrink-0 items-center gap-1 text-xs font-semibold text-brand-600 hover:text-brand-700"
          >
            {viewAllLabel} <ArrowUpRight size={12} aria-hidden />
          </Link>
        )}
      </div>

      {rows.length === 0 ? (
        <div className="px-4 py-8 text-center text-sm text-slate-500 sm:px-5">{emptyMessage}</div>
      ) : (
        <div className="overflow-x-auto">
          <table className="min-w-full text-left text-sm">
            <thead>
              <tr className="border-b border-slate-100 bg-slate-50/80">
                {columns.map(col => (
                  <th
                    key={col.key}
                    className={`px-4 py-2 text-[11px] font-semibold uppercase tracking-wide text-slate-500 sm:px-5 ${col.className ?? ''}`}
                  >
                    {col.header}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {rows.map(row => {
                const href = hrefForRow?.(row);
                return (
                  <tr
                    key={getKey(row)}
                    className="border-b border-slate-50 last:border-0 hover:bg-slate-50/70"
                  >
                    {columns.map((col, idx) => {
                      const content = col.render(row);
                      return (
                        <td
                          key={col.key}
                          className={`px-4 py-2.5 align-middle text-slate-700 sm:px-5 ${col.className ?? ''}`}
                        >
                          {idx === 0 && href ? (
                            <Link to={href} className="font-medium text-brand-700 hover:text-brand-800">
                              {content}
                            </Link>
                          ) : (
                            content
                          )}
                        </td>
                      );
                    })}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
