// src/hooks/useCustomers.ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { Customer, CreateCustomerDto, UpdateCustomerDto } from '../types';

export const useCustomers = () => {
  return useQuery({
    queryKey: ['customers'],
    queryFn: async () => {
      const response = await api.get<Customer[]>('/Customers');
      return response.data;
    },
  });
};

export const useCreateCustomer = () => {
  const queryClient = useQueryClient();
  
  return useMutation({
    mutationFn: async (newCustomer: CreateCustomerDto) => {
      const response = await api.post<Customer>('/Customers', newCustomer);
      return response.data;
    },
    onSuccess: () => {
      // Hem tabloyu hem de Dashboard'daki "Toplam Müşteri" sayısını anında güncelle
      queryClient.invalidateQueries({ queryKey: ['customers'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-kpis'] });
    },
  });
};

export const useDeleteCustomer = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/Customers/${id}`);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customers'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-kpis'] });
    },
  });
};

export const useUpdateCustomer = () => {
  const queryClient = useQueryClient();

  return useMutation({
    // id ve güncellenecek datayı obje olarak alıyoruz
    mutationFn: async ({ id, data }: { id: string; data: UpdateCustomerDto }) => {
      const response = await api.put<Customer>(`/Customers/${id}`, data);
      return response.data;
    },
    onSuccess: () => {
      // Başarılı olursa tabloyu yenile
      queryClient.invalidateQueries({ queryKey: ['customers'] });
    },
  });
};