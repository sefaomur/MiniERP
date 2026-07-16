import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CreateSalesDocumentDto, TradeDocument } from '../types';

export const useCreateSalesDocument = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (data: CreateSalesDocumentDto) => {
      const response = await api.post<TradeDocument>('/sales-documents', data);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
    },
  });
};
