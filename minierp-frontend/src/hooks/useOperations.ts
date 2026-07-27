import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { Operation, CreateOperationDto, UpdateOperationDto } from '../types';

export const useOperations = () => {
  return useQuery({
    queryKey: ['operations'],
    queryFn: async () => {
      const response = await api.get<Operation[]>('/Operations');
      return response.data;
    },
  });
};

export const useCreateOperation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateOperationDto) => {
      const response = await api.post<Operation>('/Operations', data);
      return response.data;
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['operations'] }),
  });
};

export const useUpdateOperation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data: UpdateOperationDto }) => {
      await api.put(`/Operations/${id}`, data);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['operations'] }),
  });
};

export const useDeleteOperation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/Operations/${id}`);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['operations'] }),
  });
};
