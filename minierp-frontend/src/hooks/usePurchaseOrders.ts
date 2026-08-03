import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import { invalidateDashboard } from './useDashboard';
import type {
  CreatePurchaseOrderDto,
  PurchaseOrder,
  ReceivePurchaseOrderDto,
  UpdatePurchaseOrderDto,
} from '../types';

export const usePurchaseOrders = () =>
  useQuery({
    queryKey: ['purchaseOrders'],
    queryFn: async () => {
      const response = await api.get<PurchaseOrder[]>('/purchase-orders');
      return response.data;
    },
  });

export const usePurchaseOrder = (id: string | null) =>
  useQuery({
    queryKey: ['purchaseOrder', id],
    queryFn: async () => {
      const response = await api.get<PurchaseOrder>(`/purchase-orders/${id}`);
      return response.data;
    },
    enabled: !!id,
  });

export const useCreatePurchaseOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreatePurchaseOrderDto) => {
      const response = await api.post<PurchaseOrder>('/purchase-orders', data);
      return response.data;
    },
    onSuccess: () => { queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] }); invalidateDashboard(queryClient); },
  });
};

export const useUpdatePurchaseOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data: UpdatePurchaseOrderDto }) => {
      const response = await api.put<PurchaseOrder>(`/purchase-orders/${id}`, data);
      return response.data;
    },
    onSuccess: (_data, vars) => {
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrder', vars.id] });
      invalidateDashboard(queryClient);
    },
  });
};

export const useDeletePurchaseOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/purchase-orders/${id}`);
    },
    onSuccess: () => { queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] }); invalidateDashboard(queryClient); },
  });
};

export const useConfirmPurchaseOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<PurchaseOrder>(`/purchase-orders/${id}/confirm`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrder', id] });
      invalidateDashboard(queryClient);
    },
  });
};

export const useCancelPurchaseOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<PurchaseOrder>(`/purchase-orders/${id}/cancel`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrder', id] });
      invalidateDashboard(queryClient);
    },
  });
};

export const useReceivePurchaseOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data?: ReceivePurchaseOrderDto }) => {
      const response = await api.post<PurchaseOrder>(`/purchase-orders/${id}/receive`, data ?? {});
      return response.data;
    },
    onSuccess: (_data, vars) => {
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrder', vars.id] });
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      invalidateDashboard(queryClient);
    },
  });
};
