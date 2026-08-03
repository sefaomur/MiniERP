import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CreateWorkCenterDto, UpdateWorkCenterDto, WorkCenter } from '../types';

export const useWorkCenters = () =>
  useQuery({
    queryKey: ['workCenters'],
    queryFn: async () => {
      const response = await api.get<WorkCenter[]>('/work-centers');
      return response.data;
    },
  });

export const useCreateWorkCenter = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateWorkCenterDto) => {
      const response = await api.post<WorkCenter>('/work-centers', data);
      return response.data;
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['workCenters'] }),
  });
};

export const useUpdateWorkCenter = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data: UpdateWorkCenterDto }) => {
      await api.put(`/work-centers/${id}`, data);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['workCenters'] }),
  });
};

export const useDeleteWorkCenter = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/work-centers/${id}`);
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['workCenters'] }),
  });
};
