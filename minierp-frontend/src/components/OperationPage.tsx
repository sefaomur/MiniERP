import { useMemo, useState } from 'react';
import { Plus } from 'lucide-react';
import { useStockMovements } from '../hooks/useStockMovements';
import { MovementFormModal } from './MovementFormModal';
import { MovementTable } from './MovementTable';
import type { StockMovementCategory } from '../types';

interface OperationPageProps {
  category: StockMovementCategory;
  pageTitle: string;
  buttonLabel: string;
  modalTitle: string;
  emptyText: string;
}

export const OperationPage = ({ category, pageTitle, buttonLabel, modalTitle, emptyText }: OperationPageProps) => {
  const { data: movements, isLoading, isError } = useStockMovements();
  const [isModalOpen, setIsModalOpen] = useState(false);

  const filtered = useMemo(
    () => (movements ?? []).filter(m => m.category === category),
    [movements, category]
  );

  if (isLoading) return <div className="text-xl text-slate-600">Yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Veriler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">{pageTitle}</h1>
        <button
          onClick={() => setIsModalOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
        >
          <Plus size={20} /> {buttonLabel}
        </button>
      </div>

      <MovementTable movements={filtered} emptyText={emptyText} />

      <MovementFormModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        category={category}
        title={modalTitle}
      />
    </div>
  );
};
