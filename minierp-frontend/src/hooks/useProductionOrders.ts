import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../services/api';
import { invalidateDashboard } from './useDashboard';
import type {
  CompleteProductionOperationDto,
  CreateProductionOrderDto,
  ProductionOrder,
  ShopFloorQueueItem,
  ShortCloseDto,
  SplitProductionOrderDto,
  WorkCenterLoad,
} from '../types';

const invalidateProduction = (queryClient: ReturnType<typeof useQueryClient>, orderId?: string) => {
  queryClient.invalidateQueries({ queryKey: ['productionOrders'] });
  if (orderId) {
    queryClient.invalidateQueries({ queryKey: ['productionOrder', orderId] });
  }
  queryClient.invalidateQueries({ queryKey: ['shopFloorQueue'] });
  queryClient.invalidateQueries({ queryKey: ['workCenterLoad'] });
  invalidateDashboard(queryClient);
};

export const useProductionOrders = () =>
  useQuery({
    queryKey: ['productionOrders'],
    queryFn: async () => {
      const response = await api.get<ProductionOrder[]>('/production-orders');
      return response.data;
    },
  });

export const useProductionOrder = (id: string | null) =>
  useQuery({
    queryKey: ['productionOrder', id],
    queryFn: async () => {
      const response = await api.get<ProductionOrder>(`/production-orders/${id}`);
      return response.data;
    },
    enabled: !!id,
  });

export const useShopFloorQueue = (workCenterId?: string | null) =>
  useQuery({
    queryKey: ['shopFloorQueue', workCenterId ?? null],
    queryFn: async () => {
      const response = await api.get<ShopFloorQueueItem[]>('/production-orders/shop-floor', {
        params: workCenterId ? { workCenterId } : undefined,
      });
      return response.data;
    },
  });

export const useWorkCenterLoad = () =>
  useQuery({
    queryKey: ['workCenterLoad'],
    queryFn: async () => {
      const response = await api.get<WorkCenterLoad[]>('/production-orders/work-center-load');
      return response.data;
    },
  });

export const useCreateProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (data: CreateProductionOrderDto) => {
      const response = await api.post<ProductionOrder>('/production-orders', data);
      return response.data;
    },
    onSuccess: () => {
      invalidateProduction(queryClient);
    },
  });
};

export const useReleaseProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<ProductionOrder>(`/production-orders/${id}/release`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      invalidateProduction(queryClient, id);
    },
  });
};

export const useCompleteProductionOperation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      orderId,
      operationId,
      quantity,
      scrapQuantity = 0,
      scrapReason,
      reworkQuantity = 0,
      reworkReason,
      finishedLotExpiryDate,
      finishedLotNumber,
    }: {
      orderId: string;
      operationId: string;
    } & CompleteProductionOperationDto) => {
      const body: CompleteProductionOperationDto = {
        quantity,
        scrapQuantity,
        scrapReason: scrapReason || null,
        reworkQuantity,
        reworkReason: reworkReason || null,
        finishedLotExpiryDate: finishedLotExpiryDate || null,
        finishedLotNumber: finishedLotNumber || null,
      };
      const response = await api.post<ProductionOrder>(
        `/production-orders/${orderId}/operations/${operationId}/complete`,
        body
      );
      return response.data;
    },
    onSuccess: (_data, { orderId }) => {
      invalidateProduction(queryClient, orderId);
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
    },
  });
};

export const useScrapProductionOperation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      orderId,
      operationId,
      scrapQuantity,
      scrapReason,
    }: {
      orderId: string;
      operationId: string;
      scrapQuantity: number;
      scrapReason: string;
    }) => {
      const response = await api.post<ProductionOrder>(
        `/production-orders/${orderId}/operations/${operationId}/scrap`,
        { scrapQuantity, scrapReason }
      );
      return response.data;
    },
    onSuccess: (_data, { orderId }) => {
      invalidateProduction(queryClient, orderId);
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
    },
  });
};

export const useReworkProductionOperation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      orderId,
      operationId,
      reworkQuantity,
      reworkReason,
    }: {
      orderId: string;
      operationId: string;
      reworkQuantity: number;
      reworkReason: string;
    }) => {
      const response = await api.post<ProductionOrder>(
        `/production-orders/${orderId}/operations/${operationId}/rework`,
        { reworkQuantity, reworkReason }
      );
      return response.data;
    },
    onSuccess: (_data, { orderId }) => {
      invalidateProduction(queryClient, orderId);
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
    },
  });
};

export const useReverseConfirmation = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      orderId,
      confirmationId,
    }: {
      orderId: string;
      confirmationId: string;
    }) => {
      const response = await api.post<ProductionOrder>(
        `/production-orders/${orderId}/confirmations/${confirmationId}/reverse`
      );
      return response.data;
    },
    onSuccess: (_data, { orderId }) => {
      invalidateProduction(queryClient, orderId);
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
    },
  });
};

export const useShortCloseProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, scrapReason }: { id: string } & ShortCloseDto) => {
      const response = await api.post<ProductionOrder>(`/production-orders/${id}/short-close`, {
        scrapReason: scrapReason || null,
      });
      return response.data;
    },
    onSuccess: (_data, { id }) => {
      invalidateProduction(queryClient, id);
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['stockMovements'] });
    },
  });
};

export const useSplitProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, quantity }: { id: string } & SplitProductionOrderDto) => {
      const response = await api.post<ProductionOrder>(`/production-orders/${id}/split`, {
        quantity,
      });
      return response.data;
    },
    onSuccess: (_data, { id }) => {
      invalidateProduction(queryClient, id);
    },
  });
};

export const useCancelProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      const response = await api.post<ProductionOrder>(`/production-orders/${id}/cancel`);
      return response.data;
    },
    onSuccess: (_data, id) => {
      invalidateProduction(queryClient, id);
    },
  });
};

export const useDeleteProductionOrder = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/production-orders/${id}`);
    },
    onSuccess: () => {
      invalidateProduction(queryClient);
    },
  });
};
