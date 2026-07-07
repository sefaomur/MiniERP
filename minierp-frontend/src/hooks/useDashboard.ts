// src/hooks/useDashboard.ts
import { useQuery } from '@tanstack/react-query';
import { api } from '../services/api';
import type { DashboardKpi } from '../types';

// API'den veriyi çeken asıl fonksiyon
const fetchDashboardKpis = async (): Promise<DashboardKpi> => {
  const response = await api.get<DashboardKpi>('/Dashboard/kpi');
  return response.data;
};

// Bu kancayı sayfalarımızda çağıracağız
export const useDashboardKpis = () => {
  return useQuery({
    queryKey: ['dashboard-kpis'], // Veriyi önbellekte tutmak için benzersiz bir anahtar
    queryFn: fetchDashboardKpis,
  });
};