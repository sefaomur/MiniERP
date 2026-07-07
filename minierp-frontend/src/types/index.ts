// src/types/index.ts

export interface Product {
    id: string;
    name: string;
    sku: string;
    category: string;
    price: number;
    currentStock: number;
    criticalStockLevel: number;
    additionalProperties?: string;
  }
  
  export interface Customer {
    id: string;
    name: string;
    taxNumber?: string;
    phone?: string;
    email?: string;
    type: number; // 1: Customer, 2: Supplier
  }
  
  export interface DashboardKpi {
    totalProducts: number;
    totalStockValue: number;
    totalCustomers: number;
    totalSuppliers: number;
  }

  export interface CreateProductDto {
    name: string;
    sku: string;
    category: string;
    price: number;
    criticalStockLevel: number;
    additionalProperties?: string;
  }

  export enum MovementType {
    In = 1,
    Out = 2
  }
  
  export interface CreateStockMovementDto {
    productId: string;
    type: MovementType;
    quantity: number;
    description?: string;
  }

  export interface CreateCustomerDto {
    name: string;
    taxNumber?: string;
    phone?: string;
    email?: string;
    type: number; // 1: Müşteri, 2: Tedarikçi
  }