// src/hooks/useCustomerPrices.ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CustomerProductPrice, CreateCustomerProductPriceDto } from '../types';

export const useCustomerPrices = () => {
  return useQuery({
    queryKey: ['customerPrices'],
    queryFn: async () => {
      const response = await api.get<CustomerProductPrice[]>('/CustomerProductPrices');
      return response.data;
    },
  });
};

export const useCreateCustomerPrice = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateCustomerProductPriceDto) => {
      await api.post('/CustomerProductPrices', data);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customerPrices'] });
    },
  });
};

export const useDeleteCustomerPrice = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/CustomerProductPrices/${id}`);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customerPrices'] });
    },
  });
};