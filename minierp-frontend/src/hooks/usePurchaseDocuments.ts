import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CreatePurchaseDocumentDto, TradeDocument } from '../types';

export const useCreatePurchaseDocument = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (data: CreatePurchaseDocumentDto) => {
      const response = await api.post<TradeDocument>('/purchase-documents', data);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
    },
  });
};
