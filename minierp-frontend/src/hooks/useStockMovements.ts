// src/hooks/useStockMovements.ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import { invalidateDashboard } from './useDashboard';
import type { StockMovement, CreateStockMovementDto } from '../types';

export const useStockMovements = () => {
  return useQuery({
    queryKey: ['stockMovements'],
    queryFn: async () => {
      const response = await api.get<StockMovement[]>('/StockMovements');
      return response.data;
    },
  });
};

export const useCreateStockMovement = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (data: CreateStockMovementDto) => {
      const response = await api.post('/StockMovements', data);
      return response.data;
    },
    onSuccess: () => {
      // 🌟 KRİTİK: Hem hareket geçmişini hem de ürün stok miktarlarını güncelle!
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      invalidateDashboard(queryClient);
    },
  });
};