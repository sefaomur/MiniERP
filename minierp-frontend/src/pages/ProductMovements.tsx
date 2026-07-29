import { useStockMovements } from '../hooks/useStockMovements';
import { MovementTable } from '../components/MovementTable';
import { PageHeader } from '../components/PageHeader';

export const ProductMovements = () => {
  const { data: movements, isLoading, isError } = useStockMovements();

  return (
    <div className="space-y-6">
      <PageHeader
        title="Ürün Hareketleri"
        description="Tüm stok hareketlerinin (satın alma, satış, sayım) birleşik geçmişi."
      />

      <MovementTable
        movements={movements ?? []}
        showCategory
        emptyText="Henüz bir stok hareketi kaydedilmemiş."
        isLoading={isLoading}
        isError={isError}
      />
    </div>
  );
};
