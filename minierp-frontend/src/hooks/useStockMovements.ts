// src/hooks/useStockMovements.ts
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CreateStockMovementDto } from '../types';

export const useCreateStockMovement = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (newMovement: CreateStockMovementDto) => {
      // Backend'deki StockMovementsController'a POST isteği atıyoruz
      const response = await api.post('/StockMovements', newMovement);
      return response.data;
    },
    onSuccess: () => {
      // İşlem başarılı olursa, önbellekteki ürünleri ve dashboard verilerini çöpe at 
      // ve güncel hallerini arka planda tekrar çek!
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-kpis'] });
    },
  });
};