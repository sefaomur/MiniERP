import { useState } from 'react';
import { useInvoices } from '../hooks/useInvoices';
import { useCreatePurchaseDocument } from '../hooks/usePurchaseDocuments';
import { useToast } from '../components/feedback';
import { InvoiceType, type CreatePurchaseDocumentDto } from '../types';
import { DocumentHistory } from '../components/DocumentHistory';
import { TradeDocumentForm } from '../components/TradeDocumentForm';
import { PageHeader } from '../components/PageHeader';

export const Purchases = () => {
  const toast = useToast();
  const { data: invoices = [], isLoading, isError } = useInvoices();
  const createMutation = useCreatePurchaseDocument();
  const [resetToken, setResetToken] = useState(0);

  const handleSubmit = (data: CreatePurchaseDocumentDto) => {
    createMutation.mutate(data, {
      onSuccess: () => {
        toast.success('Satın alma belgesi başarıyla kaydedildi!');
        setResetToken(t => t + 1);
      },
      onError: err => toast.apiError(err, 'Belge kaydedilirken hata oluştu!'),
    });
  };

  return (
    <div className="space-y-8">
      <PageHeader
        title="Satın Alma Belgeleri"
        description="Tedarikçi faturasına birden fazla ürün ekleyip tek seferde kaydedin."
      />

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
        isLoading={isLoading}
        isError={isError}
      />
    </div>
  );
};
