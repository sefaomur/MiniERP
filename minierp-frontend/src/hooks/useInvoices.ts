import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { Invoice, InvoiceStatus } from '../types';

export const useInvoices = () => {
  return useQuery({
    queryKey: ['invoices'],
    queryFn: async () => {
      const response = await api.get<Invoice[]>('/Invoices');
      return response.data;
    },
  });
};

export const useInvoice = (id: string | null) => {
  return useQuery({
    queryKey: ['invoice', id],
    queryFn: async () => {
      const response = await api.get<Invoice>(`/Invoices/${id}`);
      return response.data;
    },
    enabled: !!id,
  });
};

export const useUpdateInvoiceStatus = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, status }: { id: string; status: InvoiceStatus }) => {
      await api.put(`/Invoices/${id}/status`, { status });
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
    },
  });
};

export const useApproveWarehouse = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      id,
      lineLots,
      warehouseId,
    }: {
      id: string;
      lineLots?: { invoiceLineId: string; lotNumber: string; expiryDate?: string | null }[];
      warehouseId?: string | null;
    }) => {
      const response = await api.post<Invoice>(`/Invoices/${id}/warehouse-approve`, {
        lineLots: lineLots ?? [],
        warehouseId: warehouseId ?? null,
      });
      return response.data;
    },
    onSuccess: (_data, { id }) => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['invoice', id] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
    },
  });
};

export const useCreateInvoiceFromWaybill = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (waybillId: string) => {
      const response = await api.post<Invoice>(`/Invoices/${waybillId}/create-from-waybill`);
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
    },
  });
};

export const useDeleteInvoice = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/Invoices/${id}`);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
    },
  });
};
