// src/types/index.ts

export interface Category {
  id: string;
  name: string;
  description: string;
  isActive: boolean;
}

export interface Product {
    id: string;
    name: string;
    sku: string;
    categoryId: string;
    categoryName: string;
    price: number;
    currentStock: number;
    criticalStockLevel: number;
    additionalProperties?: string;
    attributes: ProductAttributeValueDto[];
  }

  export interface UpdateProductDto {
    name: string;
    sku: string;
    categoryId: string;
    price: number;
    criticalStockLevel: number;
    additionalProperties?: string;
    attributes: ProductAttributeValueDto[];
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
    categoryId: string;
    price: number;
    criticalStockLevel: number;
    additionalProperties?: string;
    attributes: ProductAttributeValueDto[];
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

  export interface UpdateCustomerDto {
    name: string;
    taxNumber?: string;
    phone?: string;
    email?: string;
    type: number; // 1: Müşteri, 2: Tedarikçi
  }

  export interface ProductAttribute {
    id: string;
    name: string;
    version: string;
    isActive: boolean;
  }

  export interface ProductAttributeValueDto {
    attributeId: string;
    attributeName?: string;
    value: string;
  }

  // src/types/index.ts dosyasının en altına ekle:

export interface CustomerProductPrice {
  id: string;
  customerId: string;
  customerName: string;
  productId: string;
  productName: string;
  specialPrice: number;
}

export interface CreateCustomerProductPriceDto {
  customerId: string;
  productId: string;
  specialPrice: number;
}