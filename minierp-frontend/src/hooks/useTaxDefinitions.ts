import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { TaxDefinition, TaxDefinitionInput } from '../types';

export const useTaxDefinitions = () =>
  useQuery({
    queryKey: ['taxDefinitions'],
    queryFn: async () => (await api.get<TaxDefinition[]>('/TaxDefinitions')).data,
  });

export const useCreateTaxDefinition = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (data: TaxDefinitionInput) =>
      (await api.post<TaxDefinition>('/TaxDefinitions', data)).data,
    onSuccess: () => client.invalidateQueries({ queryKey: ['taxDefinitions'] }),
  });
};

export const useUpdateTaxDefinition = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data: TaxDefinitionInput }) =>
      api.put(`/TaxDefinitions/${id}`, data),
    onSuccess: () => client.invalidateQueries({ queryKey: ['taxDefinitions'] }),
  });
};

export const useDeleteTaxDefinition = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => api.delete(`/TaxDefinitions/${id}`),
    onSuccess: () => client.invalidateQueries({ queryKey: ['taxDefinitions'] }),
  });
};
