import { useMemo, useState, Fragment, type ReactNode } from 'react';
import { ChevronLeft, ChevronRight, Inbox, Search } from 'lucide-react';

export type DataTableColumn<T> = {
  id: string;
  header: ReactNode;
  cell: (row: T) => ReactNode;
  /** th/td hizalama ve genişlik sınıfları */
  className?: string;
  headerClassName?: string;
  /** Arama metnine dahil edilecek değer; yoksa hücre aranmaz */
  searchValue?: (row: T) => string | number | null | undefined;
};

type DataTableProps<T> = {
  columns: DataTableColumn<T>[];
  rows: T[];
  rowKey: (row: T) => string;
  isLoading?: boolean;
  isError?: boolean;
  errorText?: string;
  emptyText?: string;
  /** true ise üstte arama kutusu gösterilir (varsayılan: searchValue tanımlı sütun varsa) */
  searchable?: boolean;
  searchPlaceholder?: string;
  /** 0 = sayfalama yok; varsayılan 25 */
  pageSize?: number;
  toolbar?: ReactNode;
  skeletonRows?: number;
  /** Ana satırın altına genişleyen içerik (ör. ürün varyantları) */
  renderExpanded?: (row: T) => ReactNode;
  isRowExpanded?: (row: T) => boolean;
};

export function DataTable<T>({
  columns,
  rows,
  rowKey,
  isLoading = false,
  isError = false,
  errorText = 'Veriler yüklenirken bir hata oluştu.',
  emptyText = 'Kayıt bulunamadı.',
  searchable,
  searchPlaceholder = 'Ara…',
  pageSize = 25,
  toolbar,
  skeletonRows = 6,
  renderExpanded,
  isRowExpanded,
}: DataTableProps<T>) {
  const [query, setQuery] = useState('');
  const [page, setPage] = useState(0);

  const canSearch =
    searchable ?? columns.some(c => typeof c.searchValue === 'function');

  const filtered = useMemo(() => {
    const q = query.trim().toLocaleLowerCase('tr-TR');
    if (!q || !canSearch) return rows;
    return rows.filter(row =>
      columns.some(col => {
        if (!col.searchValue) return false;
        const raw = col.searchValue(row);
        if (raw == null) return false;
        return String(raw).toLocaleLowerCase('tr-TR').includes(q);
      })
    );
  }, [rows, query, columns, canSearch]);

  // Arama değişince ilk sayfaya dön
  const safePage = Math.min(page, Math.max(0, Math.ceil(filtered.length / Math.max(pageSize, 1)) - 1));
  const effectivePage = pageSize > 0 ? safePage : 0;

  const pageRows = useMemo(() => {
    if (pageSize <= 0) return filtered;
    const start = effectivePage * pageSize;
    return filtered.slice(start, start + pageSize);
  }, [filtered, effectivePage, pageSize]);

  const totalPages = pageSize > 0 ? Math.max(1, Math.ceil(filtered.length / pageSize)) : 1;

  if (isError) {
    return (
      <div className="card p-8 text-center text-sm text-rose-600">{errorText}</div>
    );
  }

  return (
    <div className="card overflow-hidden">
      {(canSearch || toolbar) && (
        <div className="flex flex-col gap-3 border-b border-slate-200 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
          {canSearch ? (
            <div className="relative w-full sm:max-w-xs">
              <Search size={16} className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" />
              <input
                type="search"
                value={query}
                onChange={e => {
                  setQuery(e.target.value);
                  setPage(0);
                }}
                placeholder={searchPlaceholder}
                className="field-input field-input-icon py-2"
              />
            </div>
          ) : (
            <div />
          )}
          {toolbar && <div className="flex flex-wrap items-center gap-2">{toolbar}</div>}
        </div>
      )}

      <div className="scrollbar-slim overflow-x-auto">
        <table className="w-full min-w-[640px] text-left text-sm text-slate-600">
          <thead className="sticky top-0 z-10 border-b border-slate-200 bg-slate-50/95 text-slate-800 backdrop-blur">
            <tr>
              {columns.map(col => (
                <th
                  key={col.id}
                  className={`whitespace-nowrap px-4 py-3 text-xs font-semibold uppercase tracking-wide text-slate-500 ${col.headerClassName ?? col.className ?? ''}`}
                >
                  {col.header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {isLoading ? (
              Array.from({ length: skeletonRows }).map((_, i) => (
                <tr key={`sk-${i}`}>
                  {columns.map(col => (
                    <td key={col.id} className={`px-4 py-3 ${col.className ?? ''}`}>
                      <div className="skeleton h-4 w-full max-w-[9rem]" />
                    </td>
                  ))}
                </tr>
              ))
            ) : pageRows.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="p-10">
                  <div className="flex flex-col items-center justify-center gap-2 text-slate-500">
                    <Inbox size={28} className="text-slate-300" />
                    <p className="text-sm">{emptyText}</p>
                  </div>
                </td>
              </tr>
            ) : (
              pageRows.map(row => {
                const expanded = !!renderExpanded && !!isRowExpanded?.(row);
                return (
                  <Fragment key={rowKey(row)}>
                    <tr className="transition hover:bg-slate-50/80">
                      {columns.map(col => (
                        <td key={col.id} className={`px-4 py-3 align-middle ${col.className ?? ''}`}>
                          {col.cell(row)}
                        </td>
                      ))}
                    </tr>
                    {expanded && (
                      <tr className="bg-slate-50/60">
                        <td colSpan={columns.length} className="px-4 py-3">
                          {renderExpanded(row)}
                        </td>
                      </tr>
                    )}
                  </Fragment>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      {!isLoading && pageSize > 0 && filtered.length > pageSize && (
        <div className="flex items-center justify-between gap-3 border-t border-slate-200 px-4 py-3 text-sm text-slate-500">
          <span>
            {filtered.length} kayıttan {effectivePage * pageSize + 1}–
            {Math.min((effectivePage + 1) * pageSize, filtered.length)}
          </span>
          <div className="flex items-center gap-1">
            <button
              type="button"
              className="btn-secondary px-2.5 py-1.5"
              disabled={effectivePage <= 0}
              onClick={() => setPage(effectivePage - 1)}
              aria-label="Önceki sayfa"
            >
              <ChevronLeft size={16} />
            </button>
            <span className="min-w-[4.5rem] text-center tabular-nums">
              {effectivePage + 1} / {totalPages}
            </span>
            <button
              type="button"
              className="btn-secondary px-2.5 py-1.5"
              disabled={effectivePage >= totalPages - 1}
              onClick={() => setPage(effectivePage + 1)}
              aria-label="Sonraki sayfa"
            >
              <ChevronRight size={16} />
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
