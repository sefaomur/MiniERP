import { OperationPage } from '../components/OperationPage';
import { StockMovementCategory } from '../types';

export const Sales = () => (
  <OperationPage
    category={StockMovementCategory.Sales}
    pageTitle="Satış"
    buttonLabel="Yeni Satış"
    modalTitle="Satış İşle (Mal Çıkışı)"
    emptyText="Henüz satış kaydı yok."
  />
);
