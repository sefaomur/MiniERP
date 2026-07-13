import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { ProductAttribute, CreateProductAttributeDto, UpdateProductAttributeDto } from '../types';

export const useProductAttributes = () => {
  return useQuery({
    queryKey: ['productAttributes'],
    queryFn: async () => {
      const response = await api.get<ProductAttribute[]>('/ProductAttributes');
      return response.data;
    },
  });
};

export const useCreateProductAttribute = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateProductAttributeDto) => {
      const response = await api.post<ProductAttribute>('/ProductAttributes', data);
      return response.data;
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['productAttributes'] }),
  });
};

export const useUpdateProductAttribute = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data: UpdateProductAttributeDto }) => {
      await api.put(`/ProductAttributes/${id}`, data);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['productAttributes'] }),
  });
};

export const useDeleteProductAttribute = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/ProductAttributes/${id}`);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['productAttributes'] }),
  });
};
