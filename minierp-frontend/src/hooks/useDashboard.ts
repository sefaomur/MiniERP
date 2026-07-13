import { useQuery } from '@tanstack/react-query';
import { api } from '../services/api';
import type { DashboardKpi, WeeklySales } from '../types';

export const useDashboardKpis = () => {
  return useQuery({
    queryKey: ['dashboard-kpis'],
    queryFn: async () => {
      const response = await api.get<DashboardKpi>('/Dashboard/kpi');
      return response.data;
    },
  });
};

export const useWeeklySales = () => {
  return useQuery({
    queryKey: ['dashboard-weekly-sales'],
    queryFn: async () => {
      const response = await api.get<WeeklySales[]>('/Dashboard/weekly-sales');
      return response.data;
    },
  });
};
