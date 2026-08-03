import { useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import type { DashboardKpi, RoleDashboard, WeeklySales } from '../types';

export const DASHBOARD_ME_KEY = ['dashboard', 'me'] as const;

export function invalidateDashboard(queryClient: ReturnType<typeof useQueryClient>) {
  queryClient.invalidateQueries({ queryKey: DASHBOARD_ME_KEY });
  queryClient.invalidateQueries({ queryKey: ['dashboard-kpis'] });
  queryClient.invalidateQueries({ queryKey: ['dashboard-weekly-sales'] });
}

export const useDashboardMe = () => {
  return useQuery({
    queryKey: DASHBOARD_ME_KEY,
    queryFn: async () => {
      const response = await api.get<RoleDashboard>('/Dashboard/me');
      return response.data;
    },
  });
};

/** Geriye dönük uyumluluk — yeni ekran `/me` kullanır. */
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
