// src/hooks/useProducts.ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import { invalidateDashboard } from './useDashboard';
import type { Product, CreateProductDto, UpdateProductDto, InventoryLot } from '../types';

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

export const useProductLots = (productId: string | null) =>
  useQuery({
    queryKey: ['productLots', productId],
    queryFn: async () => {
      const response = await api.get<InventoryLot[]>(`/Products/${productId}/lots`);
      return response.data;
    },
    enabled: !!productId,
  });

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
      invalidateDashboard(queryClient);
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
      invalidateDashboard(queryClient);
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
    onSuccess: (_data, variables) => {
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['productLots', variables.id] });
      invalidateDashboard(queryClient);
    },
  });
};