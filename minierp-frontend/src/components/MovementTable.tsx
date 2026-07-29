import { ArrowDownLeft, ArrowUpRight, Calendar } from 'lucide-react';
import { DataTable } from './DataTable';
import { StatusBadge } from './StatusBadge';
import { StockMovementCategory, StockMovementType } from '../types';
import type { StockMovement } from '../types';

interface MovementTableProps {
  movements: StockMovement[];
  showCategory?: boolean;
  emptyText?: string;
  isLoading?: boolean;
  isError?: boolean;
}

const categoryLabels: Record<StockMovementCategory, { text: string; tone: 'emerald' | 'blue' | 'amber' | 'violet' }> = {
  [StockMovementCategory.Purchase]: { text: 'Satın Alma', tone: 'emerald' },
  [StockMovementCategory.Sales]: { text: 'Satış', tone: 'blue' },
  [StockMovementCategory.Adjustment]: { text: 'Sayım/Düzeltme', tone: 'amber' },
  [StockMovementCategory.Production]: { text: 'Üretim', tone: 'violet' },
};

export const MovementTable = ({
  movements,
  showCategory = false,
  emptyText = 'Kayıt bulunamadı.',
  isLoading = false,
  isError = false,
}: MovementTableProps) => {
  return (
    <DataTable
      isLoading={isLoading}
      isError={isError}
      errorText="Hareketler yüklenirken hata oluştu."
      emptyText={emptyText}
      searchPlaceholder="Ürün veya cari ara…"
      pageSize={25}
      rows={movements}
      rowKey={m => m.id}
      columns={[
        {
          id: 'date',
          header: 'Tarih',
          cell: m => (
            <span className="flex items-center gap-1 text-slate-500">
              <Calendar size={14} /> {new Date(m.createdAt).toLocaleDateString('tr-TR')}
            </span>
          ),
        },
        ...(showCategory
          ? [
              {
                id: 'category',
                header: 'Kategori',
                cell: (m: StockMovement) => {
                  const cat = categoryLabels[m.category];
                  return <StatusBadge tone={cat?.tone ?? 'slate'}>{cat?.text ?? '-'}</StatusBadge>;
                },
              },
            ]
          : []),
        {
          id: 'direction',
          header: 'Yön',
          cell: m =>
            m.type === StockMovementType.Entry ? (
              <span className="bg-emerald-50 text-emerald-700 border border-emerald-100 px-2 py-1 rounded-md text-xs font-semibold flex items-center gap-1 w-max">
                <ArrowDownLeft size={14} /> Giriş
              </span>
            ) : (
              <span className="bg-rose-50 text-rose-700 border border-rose-100 px-2 py-1 rounded-md text-xs font-semibold flex items-center gap-1 w-max">
                <ArrowUpRight size={14} /> Çıkış
              </span>
            ),
        },
        {
          id: 'product',
          header: 'Ürün / Varyant',
          searchValue: m => m.productName,
          cell: m => <span className="font-medium text-slate-900">{m.productName}</span>,
        },
        {
          id: 'customer',
          header: 'Cari',
          searchValue: m => m.customerName,
          cell: m => m.customerName || <span className="text-slate-400 italic">—</span>,
        },
        {
          id: 'quantity',
          header: 'Miktar',
          cell: m => <span className="font-bold text-slate-700">{m.quantity} Adet</span>,
        },
        {
          id: 'unitPrice',
          header: 'Birim Fiyat',
          cell: m => `₺${m.unitPrice.toLocaleString('tr-TR')}`,
        },
        {
          id: 'total',
          header: 'Toplam (Vergiler dahil)',
          cell: m => (
            <span className="font-bold text-slate-900">
              ₺{m.lineTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
              {m.taxes.length > 0 && (
                <span className="block text-[10px] font-normal text-slate-500 mt-1">
                  {m.taxes.map(t => `${t.taxCode}: ₺${t.taxAmount.toLocaleString('tr-TR')}`).join(' · ')}
                </span>
              )}
            </span>
          ),
        },
      ]}
    />
  );
};
