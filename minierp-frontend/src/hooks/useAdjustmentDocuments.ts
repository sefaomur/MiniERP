import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { AdjustmentDocument, CreateAdjustmentDocumentDto } from '../types';

export const useCreateAdjustmentDocument = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (dto: CreateAdjustmentDocumentDto) => {
      const response = await api.post<AdjustmentDocument>('/adjustment-documents', dto);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard', 'me'] });
      queryClient.invalidateQueries({ queryKey: ['balances'] });
    },
  });
};
