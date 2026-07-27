import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CreateProductionOrderDto, ProductionOrder } from '../types';

export const useProductionOrders = () =>
  useQuery({
    queryKey: ['productionOrders'],
    queryFn: async () => {
      const response = await api.get<ProductionOrder[]>('/production-orders');
      return response.data;
    },
  });

export const useProductionOrder = (id: string | null) =>
  useQuery({
    queryKey: ['productionOrder', id],
    queryFn: async () => {
      const response = await api.get<ProductionOrder>(`/production-orders/${id}`);
      return response.data;
    },
    enabled: !!id,
  });

export const useCreateProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateProductionOrderDto) => {
      const response = await api.post<ProductionOrder>('/production-orders', data);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['productionOrders'] });
    },
  });
};

export const useReleaseProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<ProductionOrder>(`/production-orders/${id}/release`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      queryClient.invalidateQueries({ queryKey: ['productionOrders'] });
      queryClient.invalidateQueries({ queryKey: ['productionOrder', id] });
    },
  });
};

export const useCompleteProductionOperation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      orderId,
      operationId,
      quantity,
    }: {
      orderId: string;
      operationId: string;
      quantity: number;
    }) => {
      const response = await api.post<ProductionOrder>(
        `/production-orders/${orderId}/operations/${operationId}/complete`,
        { quantity }
      );
      return response.data;
    },
    onSuccess: (_data, { orderId }) => {
      queryClient.invalidateQueries({ queryKey: ['productionOrders'] });
      queryClient.invalidateQueries({ queryKey: ['productionOrder', orderId] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
    },
  });
};

export const useCancelProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<ProductionOrder>(`/production-orders/${id}/cancel`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      queryClient.invalidateQueries({ queryKey: ['productionOrders'] });
      queryClient.invalidateQueries({ queryKey: ['productionOrder', id] });
    },
  });
};

export const useDeleteProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/production-orders/${id}`);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['productionOrders'] });
    },
  });
};
