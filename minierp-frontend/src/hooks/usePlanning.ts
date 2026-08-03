import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import { invalidateDashboard } from './useDashboard';
import type { CreateProductionOrderDto, CreatePurchaseOrderDto, PlanningResult } from '../types';

export const usePlanningSuggestions = () =>
  useQuery({
    queryKey: ['planningSuggestions'],
    queryFn: async () => {
      const response = await api.get<PlanningResult>('/planning/suggestions');
      return response.data;
    },
  });

export const useCreateProductionFromPlan = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateProductionOrderDto) => {
      const response = await api.post('/production-orders', data);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['planningSuggestions'] });
      queryClient.invalidateQueries({ queryKey: ['productionOrders'] });
      invalidateDashboard(queryClient);
    },
  });
};

export const useCreatePurchaseFromPlan = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreatePurchaseOrderDto) => {
      const response = await api.post('/purchase-orders', data);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['planningSuggestions'] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      invalidateDashboard(queryClient);
    },
  });
};
