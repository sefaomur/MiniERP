import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import { invalidateDashboard } from './useDashboard';
import type {
  CreateSalesOrderDto,
  FulfillSalesOrderDto,
  SalesOrder,
  SalesOrderAvailability,
  UpdateSalesOrderDto,
} from '../types';

export const useSalesOrders = () =>
  useQuery({
    queryKey: ['salesOrders'],
    queryFn: async () => {
      const response = await api.get<SalesOrder[]>('/sales-orders');
      return response.data;
    },
  });

export const useSalesOrder = (id: string | null) =>
  useQuery({
    queryKey: ['salesOrder', id],
    queryFn: async () => {
      const response = await api.get<SalesOrder>(`/sales-orders/${id}`);
      return response.data;
    },
    enabled: !!id,
  });

export const useSalesOrderAvailability = (id: string | null) =>
  useQuery({
    queryKey: ['salesOrderAvailability', id],
    queryFn: async () => {
      const response = await api.get<SalesOrderAvailability>(`/sales-orders/${id}/availability`);
      return response.data;
    },
    enabled: !!id,
  });

export const useCreateSalesOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateSalesOrderDto) => {
      const response = await api.post<SalesOrder>('/sales-orders', data);
      return response.data;
    },
    onSuccess: () => { queryClient.invalidateQueries({ queryKey: ['salesOrders'] }); invalidateDashboard(queryClient); },
  });
};

export const useUpdateSalesOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data: UpdateSalesOrderDto }) => {
      const response = await api.put<SalesOrder>(`/sales-orders/${id}`, data);
      return response.data;
    },
    onSuccess: (_data, vars) => {
      queryClient.invalidateQueries({ queryKey: ['salesOrders'] });
      queryClient.invalidateQueries({ queryKey: ['salesOrder', vars.id] });
      queryClient.invalidateQueries({ queryKey: ['salesOrderAvailability', vars.id] });
      invalidateDashboard(queryClient);
    },
  });
};

export const useDeleteSalesOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/sales-orders/${id}`);
    },
    onSuccess: () => { queryClient.invalidateQueries({ queryKey: ['salesOrders'] }); invalidateDashboard(queryClient); },
  });
};

export const useConfirmSalesOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<SalesOrder>(`/sales-orders/${id}/confirm`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      queryClient.invalidateQueries({ queryKey: ['salesOrders'] });
      queryClient.invalidateQueries({ queryKey: ['salesOrder', id] });
      queryClient.invalidateQueries({ queryKey: ['salesOrderAvailability', id] });
      invalidateDashboard(queryClient);
    },
  });
};

export const useCancelSalesOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<SalesOrder>(`/sales-orders/${id}/cancel`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      queryClient.invalidateQueries({ queryKey: ['salesOrders'] });
      queryClient.invalidateQueries({ queryKey: ['salesOrder', id] });
      invalidateDashboard(queryClient);
    },
  });
};

export const useFulfillSalesOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      id,
      dto,
    }: {
      id: string;
      dto?: FulfillSalesOrderDto;
    }) => {
      const response = await api.post<SalesOrder>(`/sales-orders/${id}/fulfill`, dto ?? {});
      return response.data;
    },
    onSuccess: (_data, { id }) => {
      queryClient.invalidateQueries({ queryKey: ['salesOrders'] });
      queryClient.invalidateQueries({ queryKey: ['salesOrder', id] });
      queryClient.invalidateQueries({ queryKey: ['salesOrderAvailability', id] });
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      invalidateDashboard(queryClient);
    },
  });
};
