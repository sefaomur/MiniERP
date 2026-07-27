import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { CreateTenantUserDto, TenantUser, UpdateTenantUserDto } from '../types';

export const useUsers = () =>
  useQuery({
    queryKey: ['users'],
    queryFn: async () => {
      const response = await api.get<TenantUser[]>('/Users');
      return response.data;
    },
  });

export const useUserRoles = () =>
  useQuery({
    queryKey: ['userRoles'],
    queryFn: async () => {
      const response = await api.get<string[]>('/Users/roles');
      return response.data;
    },
  });

export const useCreateUser = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateTenantUserDto) => {
      const response = await api.post<TenantUser>('/Users', data);
      return response.data;
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['users'] }),
  });
};

export const useUpdateUser = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, data }: { id: string; data: UpdateTenantUserDto }) => {
      const response = await api.put<TenantUser>(`/Users/${id}`, data);
      return response.data;
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['users'] }),
  });
};
