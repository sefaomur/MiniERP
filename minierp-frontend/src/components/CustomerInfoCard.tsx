import type { Customer } from '../types';

const typeLabels: Record<number, string> = {
  1: 'Müşteri',
  2: 'Tedarikçi',
};

interface CustomerInfoCardProps {
  customer: Customer;
}

export const CustomerInfoCard = ({ customer }: CustomerInfoCardProps) => (
  <div className="bg-emerald-50 border border-emerald-100 rounded-lg p-3 text-sm grid grid-cols-2 gap-2">
    <div>
      <span className="text-emerald-600 text-xs font-semibold uppercase">Cari Adı</span>
      <p className="font-medium text-slate-800">{customer.name}</p>
    </div>
    <div>
      <span className="text-emerald-600 text-xs font-semibold uppercase">Tip</span>
      <p className="text-slate-700">{typeLabels[customer.type] ?? '—'}</p>
    </div>
    <div>
      <span className="text-emerald-600 text-xs font-semibold uppercase">Telefon</span>
      <p className="text-slate-700">{customer.phone || '—'}</p>
    </div>
    <div>
      <span className="text-emerald-600 text-xs font-semibold uppercase">Vergi No</span>
      <p className="text-slate-700">{customer.taxNumber || '—'}</p>
    </div>
  </div>
);
