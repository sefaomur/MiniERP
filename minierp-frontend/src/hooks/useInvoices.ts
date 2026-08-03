import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CreateInvoiceFromWaybillDto, Invoice, ThreeWayMatchResult } from '../types';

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

export const useApproveWarehouse = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      id,
      lineLots,
      warehouseId,
      discrepancyNote,
    }: {
      id: string;
      lineLots?: {
        invoiceLineId: string;
        lotNumber: string;
        expiryDate?: string | null;
        /** Depoda fiilen kabul edilen miktar; boşsa belge miktarı kabul edilir. */
        acceptedQuantity?: number | null;
      }[];
      warehouseId?: string | null;
      discrepancyNote?: string | null;
    }) => {
      const response = await api.post<Invoice>(`/Invoices/${id}/warehouse-approve`, {
        lineLots: lineLots ?? [],
        warehouseId: warehouseId ?? null,
        discrepancyNote: discrepancyNote ?? null,
      });
      return response.data;
    },
    onSuccess: (_data, { id }) => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['customerAccountDetail'] });
      queryClient.invalidateQueries({ queryKey: ['invoice', id] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      queryClient.invalidateQueries({ queryKey: ['salesOrders'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard', 'me'] });
    },
  });
};

/** Depo malı kabul etmezse belge stok işlemeden reddedilir; sipariş yeniden sevke açılır. */
export const useRejectWarehouse = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason: string }) => {
      const response = await api.post<Invoice>(`/Invoices/${id}/warehouse-reject`, { reason });
      return response.data;
    },
    onSuccess: (_data, { id }) => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['customerAccountDetail'] });
      queryClient.invalidateQueries({ queryKey: ['invoice', id] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      queryClient.invalidateQueries({ queryKey: ['salesOrders'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard', 'me'] });
    },
  });
};

export const usePreviewMatch = () => {
  return useMutation({
    mutationFn: async ({
      waybillId,
      dto,
    }: {
      waybillId: string;
      dto?: CreateInvoiceFromWaybillDto | null;
    }) => {
      const response = await api.post<ThreeWayMatchResult>(
        `/Invoices/${waybillId}/match-preview`,
        dto ?? {}
      );
      return response.data;
    },
  });
};

export const useCreateInvoiceFromWaybill = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      waybillId,
      ...dto
    }: {
      waybillId: string;
    } & CreateInvoiceFromWaybillDto) => {
      const response = await api.post<Invoice>(`/Invoices/${waybillId}/create-from-waybill`, {
        externalInvoiceNumber: dto.externalInvoiceNumber ?? null,
        issueDate: dto.issueDate ?? null,
        lines: dto.lines ?? null,
        matchOverrideReason: dto.matchOverrideReason ?? null,
      });
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['customerAccountDetail'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard', 'me'] });
    },
  });
};

export const useCancelInvoice = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason: string }) => {
      const response = await api.post<Invoice>(`/Invoices/${id}/cancel`, { reason });
      return response.data;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['customerAccountDetail'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['salesOrders'] });
      queryClient.invalidateQueries({ queryKey: ['purchaseOrders'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard', 'me'] });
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
      queryClient.invalidateQueries({ queryKey: ['customerAccountDetail'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard', 'me'] });
    },
  });
};
