import { OperationPage } from '../components/OperationPage';
import { StockMovementCategory } from '../types';

export const Adjustments = () => (
  <OperationPage
    category={StockMovementCategory.Adjustment}
    pageTitle="Depo Sayım / Düzeltme"
    buttonLabel="Yeni Düzeltme"
    modalTitle="Stok Sayım / Düzeltme"
    emptyText="Henüz sayım/düzeltme kaydı yok."
  />
);
