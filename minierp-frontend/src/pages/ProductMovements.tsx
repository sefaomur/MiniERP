import { useStockMovements } from '../hooks/useStockMovements';
import { MovementTable } from '../components/MovementTable';

export const ProductMovements = () => {
  const { data: movements, isLoading, isError } = useStockMovements();

  if (isLoading) return <div className="text-xl text-slate-600">Ürün hareketleri yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-3xl font-bold text-slate-800">Ürün Hareketleri</h1>
        <p className="text-slate-500 mt-1">Tüm stok hareketlerinin (satın alma, satış, sayım) birleşik geçmişi.</p>
      </div>

      <MovementTable movements={movements ?? []} showCategory emptyText="Henüz bir stok hareketi kaydedilmemiş." />
    </div>
  );
};
