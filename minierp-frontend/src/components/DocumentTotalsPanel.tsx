import type { TaxBreakdownItem } from '../utils/taxCalculation';

interface DocumentTotalsPanelProps {
  subTotal: number;
  taxBreakdown: TaxBreakdownItem[];
  taxTotal: number;
  grandTotal: number;
  lineCount?: number;
}

export const DocumentTotalsPanel = ({
  subTotal,
  taxBreakdown,
  taxTotal,
  grandTotal,
  lineCount,
}: DocumentTotalsPanelProps) => (
  <div className="bg-slate-50 border border-slate-200 rounded-lg p-4 text-sm space-y-2">
    {lineCount !== undefined && (
      <div className="flex justify-between text-slate-500 text-xs uppercase font-semibold">
        <span>Satır Sayısı</span>
        <span>{lineCount}</span>
      </div>
    )}
    <div className="flex justify-between text-slate-600">
      <span>Ara Toplam (KDV hariç)</span>
      <span>₺{subTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span>
    </div>
    {taxBreakdown.map(item => (
      <div key={item.taxDefinitionId} className="flex justify-between text-slate-500 pl-2">
        <span>{item.name} ({item.code})</span>
        <span>₺{item.amount.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span>
      </div>
    ))}
    <div className="flex justify-between text-slate-600">
      <span>Toplam Vergi</span>
      <span>₺{taxTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span>
    </div>
    <div className="flex justify-between font-bold text-slate-900 border-t border-slate-200 pt-2 text-base">
      <span>Genel Toplam</span>
      <span>₺{grandTotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</span>
    </div>
  </div>
);
