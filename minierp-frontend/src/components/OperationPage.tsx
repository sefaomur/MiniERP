import { useMemo, useState } from 'react';
import { Plus } from 'lucide-react';
import { useStockMovements } from '../hooks/useStockMovements';
import { MovementFormModal } from './MovementFormModal';
import { MovementTable } from './MovementTable';
import { PageHeader } from './PageHeader';
import type { StockMovementCategory } from '../types';

interface OperationPageProps {
  category: StockMovementCategory;
  pageTitle: string;
  description?: string;
  buttonLabel: string;
  modalTitle: string;
  emptyText: string;
}

export const OperationPage = ({
  category,
  pageTitle,
  description,
  buttonLabel,
  modalTitle,
  emptyText,
}: OperationPageProps) => {
  const { data: movements, isLoading, isError } = useStockMovements();
  const [isModalOpen, setIsModalOpen] = useState(false);

  const filtered = useMemo(
    () => (movements ?? []).filter(m => m.category === category),
    [movements, category]
  );

  return (
    <div className="space-y-6">
      <PageHeader
        title={pageTitle}
        description={description}
        actions={
          <button type="button" onClick={() => setIsModalOpen(true)} className="btn-primary">
            <Plus size={18} /> {buttonLabel}
          </button>
        }
      />

      <MovementTable movements={filtered} emptyText={emptyText} isLoading={isLoading} isError={isError} />

      <MovementFormModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        title={modalTitle}
      />
    </div>
  );
};
