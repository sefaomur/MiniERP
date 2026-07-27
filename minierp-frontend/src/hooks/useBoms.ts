import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { Bom, UpsertBomDto } from '../types';

export const useBom = (productId: string | null) => {  return useQuery({
    queryKey: ['bom', productId],
    queryFn: async () => {
      try {
        const response = await api.get<Bom>(`/boms/by-product/${productId}`);
        return response.data;
      } catch (err: unknown) {
        if (typeof err === 'object' && err !== null && 'response' in err) {
          const status = (err as { response?: { status?: number } }).response?.status;
          if (status === 404) return null;
        }
        throw err;
      }
    },
    enabled: !!productId,
  });
};

export const useUpsertBom = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ productId, data }: { productId: string; data: UpsertBomDto }) => {
      const response = await api.put<Bom>(`/boms/by-product/${productId}`, data);
      return response.data;
    },    onSuccess: (_data, vars) => {
      queryClient.invalidateQueries({ queryKey: ['bom', vars.productId] });
    },
  });
};

export const useDeleteBom = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (productId: string) => {
      await api.delete(`/boms/by-product/${productId}`);
    },
    onSuccess: (_data, productId) => {
      queryClient.invalidateQueries({ queryKey: ['bom', productId] });
    },
  });
};
