import { Modal } from './Modal';
import { useProductLots } from '../hooks/useProducts';
import type { Product } from '../types';

interface ProductLotsModalProps {
  product: Product | null;
  onClose: () => void;
}

export const ProductLotsModal = ({ product, onClose }: ProductLotsModalProps) => {
  const { data: lots, isLoading, isError } = useProductLots(product?.id ?? null);

  return (
    <Modal isOpen={!!product} onClose={onClose} title={product ? `Partiler — ${product.name}` : 'Partiler'}>
      {isLoading && <p className="text-slate-500 text-sm">Yükleniyor...</p>}
      {isError && <p className="text-red-500 text-sm">Parti listesi alınamadı.</p>}
      {!isLoading && !isError && (lots?.length ?? 0) === 0 && (
        <p className="text-slate-500 text-sm">Bu ürün için kayıtlı parti yok.</p>
      )}
      {(lots?.length ?? 0) > 0 && (
        <div className="overflow-hidden rounded-lg border border-slate-200">
          <table className="w-full text-left text-sm text-slate-600">
            <thead className="bg-slate-50 text-slate-700 border-b border-slate-200">
              <tr>
                <th className="p-3 font-semibold">Depo</th>
                <th className="p-3 font-semibold">Parti No</th>
                <th className="p-3 font-semibold">Miktar</th>
                <th className="p-3 font-semibold">SKT</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {lots!.map(lot => (
                <tr key={lot.id}>
                  <td className="p-3">{lot.warehouseName || '—'}</td>
                  <td className="p-3 font-mono text-slate-800">{lot.lotNumber}</td>
                  <td className="p-3 font-medium">{lot.quantity}</td>
                  <td className="p-3">
                    {lot.expiryDate
                      ? new Date(lot.expiryDate).toLocaleDateString('tr-TR')
                      : '—'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <div className="pt-4 flex justify-end border-t border-slate-100 mt-4">
        <button
          type="button"
          onClick={onClose}
          className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition"
        >
          Kapat
        </button>
      </div>
    </Modal>
  );
};
