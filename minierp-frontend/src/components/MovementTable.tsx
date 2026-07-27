import { ArrowDownLeft, ArrowUpRight, Calendar } from 'lucide-react';
import { StockMovementCategory, StockMovementType } from '../types';
import type { StockMovement } from '../types';

interface MovementTableProps {
  movements: StockMovement[];
  showCategory?: boolean;
  emptyText?: string;
}

const categoryLabels: Record<StockMovementCategory, { text: string; className: string }> = {
  [StockMovementCategory.Purchase]: { text: 'Satın Alma', className: 'bg-emerald-50 text-emerald-700 border-emerald-100' },
  [StockMovementCategory.Sales]: { text: 'Satış', className: 'bg-blue-50 text-blue-700 border-blue-100' },
  [StockMovementCategory.Adjustment]: { text: 'Sayım/Düzeltme', className: 'bg-amber-50 text-amber-700 border-amber-100' },
  [StockMovementCategory.Production]: { text: 'Üretim', className: 'bg-violet-50 text-violet-700 border-violet-100' },
};

export const MovementTable = ({ movements, showCategory = false, emptyText = 'Kayıt bulunamadı.' }: MovementTableProps) => {
  const colSpan = showCategory ? 8 : 7;

  return (
    <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
      <table className="w-full text-left text-sm text-slate-600">
        <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
          <tr>
            <th className="p-4 font-semibold">Tarih</th>
            {showCategory && <th className="p-4 font-semibold">Kategori</th>}
            <th className="p-4 font-semibold">Yön</th>
            <th className="p-4 font-semibold">Ürün / Varyant</th>
            <th className="p-4 font-semibold">Cari</th>
            <th className="p-4 font-semibold">Miktar</th>
            <th className="p-4 font-semibold">Birim Fiyat</th>
            <th className="p-4 font-semibold">Toplam (Vergiler dahil)</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-100">
          {movements.length === 0 ? (
            <tr><td colSpan={colSpan} className="p-8 text-center text-slate-500">{emptyText}</td></tr>
          ) : (
            movements.map(m => {
              const cat = categoryLabels[m.category];
              return (
                <tr key={m.id} className="hover:bg-slate-50 transition">
                  <td className="p-4 text-slate-500">
                    <span className="flex items-center gap-1"><Calendar size={14} /> {new Date(m.createdAt).toLocaleDateString('tr-TR')}</span>
                  </td>
                  {showCategory && (
                    <td className="p-4">
                      <span className={`px-2 py-1 rounded-md text-xs font-semibold border ${cat?.className ?? ''}`}>{cat?.text ?? '-'}</span>
                    </td>
                  )}
                  <td className="p-4">
                    {m.type === StockMovementType.Entry ? (
                      <span className="bg-green-50 text-green-700 border border-green-100 px-2 py-1 rounded-md text-xs font-semibold flex items-center gap-1 w-max">
                        <ArrowDownLeft size={14} /> Giriş
                      </span>
                    ) : (
                      <span className="bg-red-50 text-red-700 border border-red-100 px-2 py-1 rounded-md text-xs font-semibold flex items-center gap-1 w-max">
                        <ArrowUpRight size={14} /> Çıkış
                      </span>
                    )}
                  </td>
                  <td className="p-4 font-medium text-slate-900">{m.productName}</td>
                  <td className="p-4">{m.customerName || <span className="text-slate-400 italic">—</span>}</td>
                  <td className="p-4 font-bold text-slate-700">{m.quantity} Adet</td>
                  <td className="p-4">₺{m.unitPrice.toLocaleString('tr-TR')}</td>
                  <td className="p-4 font-bold text-slate-900">
                    ₺{m.lineTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}
                    {m.taxes.length > 0 && (
                      <span className="block text-[10px] font-normal text-slate-500 mt-1">
                        {m.taxes.map(t => `${t.taxCode}: ₺${t.taxAmount.toLocaleString('tr-TR')}`).join(' · ')}
                      </span>
                    )}
                  </td>
                </tr>
              );
            })
          )}
        </tbody>
      </table>
    </div>
  );
};
