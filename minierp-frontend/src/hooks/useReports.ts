import { useQuery } from '@tanstack/react-query';
import { api } from '../services/api';
import type { Profitability, StockValuation } from '../types';

export const useStockValuation = () =>
  useQuery({
    queryKey: ['stockValuation'],
    queryFn: async () => {
      const response = await api.get<StockValuation>('/reports/stock-valuation');
      return response.data;
    },
  });

export const useProfitability = (from: string, to: string) =>
  useQuery({
    queryKey: ['profitability', from, to],
    queryFn: async () => {
      const response = await api.get<Profitability>('/reports/profitability', {
        params: { from, to },
      });
      return response.data;
    },
  });
