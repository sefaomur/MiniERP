// src/hooks/useCategories.ts
import { useQuery } from '@tanstack/react-query';
import { api } from '../services/api';
import type { Category } from '../types';

export const useCategories = () => {
  return useQuery({
    queryKey: ['categories'],
    queryFn: async () => {
      const response = await api.get<Category[]>('/Categories');
      return response.data;
    },
  });
};