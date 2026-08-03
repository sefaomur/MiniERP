import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type {
  AgingReport,
  CreatePaymentDto,
  CustomerBalance,
  CustomerStatement,
  OpenInvoice,
  Payment,
  PaymentDirection,
} from '../types';

export const usePayments = () =>
  useQuery({
    queryKey: ['payments'],
    queryFn: async () => {
      const response = await api.get<Payment[]>('/payments');
      return response.data;
    },
  });

export const useCustomerBalances = () =>
  useQuery({
    queryKey: ['customerBalances'],
    queryFn: async () => {
      const response = await api.get<CustomerBalance[]>('/payments/balances');
      return response.data;
    },
  });

export const useCustomerStatement = (customerId: string | null) =>
  useQuery({
    queryKey: ['customerStatement', customerId],
    queryFn: async () => {
      const response = await api.get<CustomerStatement>(`/payments/statement/${customerId}`);
      return response.data;
    },
    enabled: !!customerId,
  });

export const useAging = (direction: PaymentDirection, asOf?: string) =>
  useQuery({
    queryKey: ['aging', direction, asOf ?? null],
    queryFn: async () => {
      const response = await api.get<AgingReport>('/payments/aging', {
        params: { direction, ...(asOf ? { asOf } : {}) },
      });
      return response.data;
    },
  });

export const useOpenInvoices = (customerId: string | null, direction: PaymentDirection) =>
  useQuery({
    queryKey: ['openInvoices', customerId, direction],
    queryFn: async () => {
      const response = await api.get<OpenInvoice[]>(`/payments/open-invoices/${customerId}`, {
        params: { direction },
      });
      return response.data;
    },
    enabled: !!customerId,
  });

const invalidateFinancials = (queryClient: ReturnType<typeof useQueryClient>) => {
  queryClient.invalidateQueries({ queryKey: ['payments'] });
  queryClient.invalidateQueries({ queryKey: ['customerBalances'] });
  queryClient.invalidateQueries({ queryKey: ['customerStatement'] });
  queryClient.invalidateQueries({ queryKey: ['openInvoices'] });
  queryClient.invalidateQueries({ queryKey: ['aging'] });
  queryClient.invalidateQueries({ queryKey: ['customerAccountDetail'] });
  queryClient.invalidateQueries({ queryKey: ['invoices'] });
  queryClient.invalidateQueries({ queryKey: ['dashboard-kpis'] });
  queryClient.invalidateQueries({ queryKey: ['dashboard', 'me'] });
};

export const useCreatePayment = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreatePaymentDto) => {
      const response = await api.post<Payment>('/payments', data);
      return response.data;
    },
    onSuccess: () => invalidateFinancials(queryClient),
  });
};

/** Mali kayıt silinmez; gerekçeyle iptal edilir ve mahsupları geri alınır. */
export const useCancelPayment = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason: string }) => {
      const response = await api.post<Payment>(`/payments/${id}/cancel`, { reason });
      return response.data;
    },
    onSuccess: () => invalidateFinancials(queryClient),
  });
};
