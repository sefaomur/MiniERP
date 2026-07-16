// src/hooks/useProducts.ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { Product, CreateProductDto, UpdateProductDto } from '../types';

// 1. Ürünleri Listeleme (GET)
export const useProducts = () => {
  return useQuery({
    queryKey: ['products'],
    queryFn: async () => {
      const response = await api.get<Product[]>('/Products');
      return response.data;
    },
  });
};

// 2. Yeni Ürün Ekleme (POST)
export const useCreateProduct = () => {
  const queryClient = useQueryClient();
  
  return useMutation({
    mutationFn: async (newProduct: CreateProductDto) => {
      const response = await api.post<Product>('/Products', newProduct);
      return response.data;
    },
    // İşlem başarılı olursa, önbellekteki 'products' listesini çöpe at ve arka planda tabloyu otomatik yenile!
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['products'] });
    },
  });
};

// 3. Ürün Silme (DELETE)
export const useDeleteProduct = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/Products/${id}`);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['products'] });
    },
  });
};

export const useUpdateProduct = () => {
  const queryClient = useQueryClient();

  return useMutation({
    // mutationFn sadece 1 parametre alabildiği için id ve data'yı obje olarak alıyoruz
    mutationFn: async ({ id, data }: { id: string; data: UpdateProductDto }) => {
      const response = await api.put<Product>(`/Products/${id}`, data);
      return response.data;
    },
    onSuccess: () => {
      // Başarılı olursa tabloyu yenile
      queryClient.invalidateQueries({ queryKey: ['products'] });
    },
  });
};