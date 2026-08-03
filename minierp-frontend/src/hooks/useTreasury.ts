import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type {
  AccountReconciliation,
  CreateReconciliationDto,
  CreateTreasuryAccountDto,
  ReconciliationPreview,
  TreasuryAccount,
} from '../types';

export type { TreasuryAccount };

export const useTreasuryAccounts = (activeOnly = false) =>
  useQuery({
    queryKey: ['treasuryAccounts', activeOnly],
    queryFn: async () => {
      const response = await api.get<TreasuryAccount[]>('/treasury-accounts', {
        params: { activeOnly },
      });
      return response.data;
    },
  });

export const useCreateTreasuryAccount = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (dto: CreateTreasuryAccountDto) => {
      const response = await api.post<TreasuryAccount>('/treasury-accounts', dto);
      return response.data;
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['treasuryAccounts'] }),
  });
};

export const useReconciliationPreview = (
  accountId: string | null,
  periodStart: string,
  periodEnd: string,
  enabled: boolean
) =>
  useQuery({
    queryKey: ['reconciliationPreview', accountId, periodStart, periodEnd],
    queryFn: async () => {
      const response = await api.get<ReconciliationPreview>('/account-reconciliations/preview', {
        params: { accountId, periodStart, periodEnd },
      });
      return response.data;
    },
    enabled: enabled && !!accountId && !!periodStart && !!periodEnd,
  });

export const useAccountReconciliations = (accountId: string | null) =>
  useQuery({
    queryKey: ['accountReconciliations', accountId],
    queryFn: async () => {
      const response = await api.get<AccountReconciliation[]>('/account-reconciliations', {
        params: { accountId },
      });
      return response.data;
    },
    enabled: !!accountId,
  });

export const useCreateReconciliation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (dto: CreateReconciliationDto) => {
      const response = await api.post<AccountReconciliation>('/account-reconciliations', dto);
      return response.data;
    },
    onSuccess: (_data, vars) => {
      queryClient.invalidateQueries({ queryKey: ['accountReconciliations', vars.accountId] });
      queryClient.invalidateQueries({ queryKey: ['treasuryAccounts'] });
    },
  });
};
