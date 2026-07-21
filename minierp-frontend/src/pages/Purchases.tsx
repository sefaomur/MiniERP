import { useState } from 'react';
import { useInvoices } from '../hooks/useInvoices';
import { useCreatePurchaseDocument } from '../hooks/usePurchaseDocuments';
import { getErrorMessage } from '../services/api';
import { InvoiceType, type CreatePurchaseDocumentDto } from '../types';
import { DocumentHistory } from '../components/DocumentHistory';
import { TradeDocumentForm } from '../components/TradeDocumentForm';

export const Purchases = () => {
  const { data: invoices = [], isLoading } = useInvoices();
  const createMutation = useCreatePurchaseDocument();
  const [resetToken, setResetToken] = useState(0);

  const handleSubmit = (data: CreatePurchaseDocumentDto) => {
    createMutation.mutate(data, {
      onSuccess: () => {
        alert('Satın alma belgesi başarıyla kaydedildi!');
        setResetToken(t => t + 1);
      },
      onError: err => alert(getErrorMessage(err, 'Belge kaydedilirken hata oluştu!')),
    });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Yükleniyor...</div>;

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-3xl font-bold text-slate-800 mb-2">Satın Alma</h1>
        <p className="text-slate-500">Tedarikçi faturasına birden fazla ürün ekleyip tek seferde kaydedin.</p>
      </div>

      <TradeDocumentForm
        mode="purchase"
        onSubmit={data => handleSubmit(data as CreatePurchaseDocumentDto)}
        isSubmitting={createMutation.isPending}
        resetToken={resetToken}
      />

      <DocumentHistory
        invoices={invoices}
        type={InvoiceType.Purchase}
        title="Tüm Satın Alma Faturaları ve İrsaliyeler"
      />
    </div>
  );
};
