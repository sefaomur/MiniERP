import { useState } from 'react';
import { useInvoices } from '../hooks/useInvoices';
import { useCreateSalesDocument } from '../hooks/useSalesDocuments';
import { getErrorMessage } from '../services/api';
import { InvoiceType, type CreateSalesDocumentDto } from '../types';
import { DocumentHistory } from '../components/DocumentHistory';
import { TradeDocumentForm } from '../components/TradeDocumentForm';

export const Sales = () => {
  const { data: invoices = [], isLoading } = useInvoices();
  const createMutation = useCreateSalesDocument();
  const [resetToken, setResetToken] = useState(0);

  const handleSubmit = (data: CreateSalesDocumentDto) => {
    createMutation.mutate(data, {
      onSuccess: () => {
        alert('Satış belgesi başarıyla kaydedildi!');
        setResetToken(t => t + 1);
      },
      onError: err => alert(getErrorMessage(err, 'Belge kaydedilirken hata oluştu! Stok yetersiz olabilir.')),
    });
  };

  if (isLoading) return <div className="text-xl text-slate-600">Yükleniyor...</div>;

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-3xl font-bold text-slate-800 mb-2">Satış</h1>
        <p className="text-slate-500">Müşteriye birden fazla ürün satıp tek fatura ile kaydedin.</p>
      </div>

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
      />
    </div>
  );
};
