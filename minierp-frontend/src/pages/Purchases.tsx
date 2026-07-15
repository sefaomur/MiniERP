import { OperationPage } from '../components/OperationPage';
import { StockMovementCategory } from '../types';

export const Purchases = () => (
  <OperationPage
    category={StockMovementCategory.Purchase}
    pageTitle="Satın Alma"
    buttonLabel="Yeni Satın Alma"
    modalTitle="Satın Alma İşle (Mal Girişi)"
    emptyText="Henüz satın alma kaydı yok."
  />
);
