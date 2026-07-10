// src/hooks/useProductAttributes.ts
import { useQuery } from '@tanstack/react-query';
import { api } from '../services/api';
import type { ProductAttribute } from '../types';

export const useProductAttributes = () => {
  return useQuery({
    queryKey: ['productAttributes'],
    queryFn: async () => {
      const response = await api.get<ProductAttribute[]>('/ProductAttributes');
      return response.data;
    },
  });
};