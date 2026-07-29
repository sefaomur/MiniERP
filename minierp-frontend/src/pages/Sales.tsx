import { useState } from 'react';
import { useInvoices } from '../hooks/useInvoices';
import { useCreateSalesDocument } from '../hooks/useSalesDocuments';
import { useToast } from '../components/feedback';
import { InvoiceType, type CreateSalesDocumentDto } from '../types';
import { DocumentHistory } from '../components/DocumentHistory';
import { TradeDocumentForm } from '../components/TradeDocumentForm';
import { PageHeader } from '../components/PageHeader';

export const Sales = () => {
  const toast = useToast();
  const { data: invoices = [], isLoading, isError } = useInvoices();
  const createMutation = useCreateSalesDocument();
  const [resetToken, setResetToken] = useState(0);

  const handleSubmit = (data: CreateSalesDocumentDto) => {
    createMutation.mutate(data, {
      onSuccess: () => {
        toast.success('Satış belgesi başarıyla kaydedildi!');
        setResetToken(t => t + 1);
      },
      onError: err => toast.apiError(err, 'Belge kaydedilirken hata oluştu! Stok yetersiz olabilir.'),
    });
  };

  return (
    <div className="space-y-8">
      <PageHeader
        title="Satış Belgeleri"
        description="Müşteriye birden fazla ürün satıp tek fatura ile kaydedin."
      />

      <TradeDocumentForm
        mode="sales"
        onSubmit={data => handleSubmit(data as CreateSalesDocumentDto)}
        isSubmitting={createMutation.isPending}
        resetToken={resetToken}
      />

      <DocumentHistory
        invoices={invoices}
        type={InvoiceType.Sales}
        title="Tüm Satış Faturaları ve İrsaliyeler"
        isLoading={isLoading}
        isError={isError}
      />
    </div>
  );
};
