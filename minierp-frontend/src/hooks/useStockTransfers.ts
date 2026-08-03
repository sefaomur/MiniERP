import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import { invalidateDashboard } from './useDashboard';
import type { CreateStockTransferDto, StockTransfer } from '../types';

export const useStockTransfers = () =>
  useQuery({
    queryKey: ['stockTransfers'],
    queryFn: async () => {
      const response = await api.get<StockTransfer[]>('/stock-transfers');
      return response.data;
    },
  });

export const useCreateStockTransfer = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateStockTransferDto) => {
      const response = await api.post<StockTransfer>('/stock-transfers', data);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['stockTransfers'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      invalidateDashboard(queryClient);
    },
  });
};
