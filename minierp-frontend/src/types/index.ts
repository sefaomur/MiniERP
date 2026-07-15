// src/types/index.ts

export interface Category {
  id: string;
  name: string;
  description: string;
  isActive: boolean;
}

export interface CreateCategoryDto {
  name: string;
  description: string;
  isActive: boolean;
}

export interface UpdateCategoryDto {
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
  attributes: ProductAttributeValueDto[];
  parentProductId?: string | null;
  variants: Product[];
}

export interface UpdateProductDto {
  name: string;
  sku: string;
  categoryId: string;
  price: number;
  criticalStockLevel: number;
  attributes: ProductAttributeValueDto[];
  parentProductId?: string | null;
}

export interface Customer {
  id: string;
  name: string;
  taxNumber?: string;
  phone?: string;
  email?: string;
  type: number;
}

export interface DashboardKpi {
  totalProducts: number;
  totalStockValue: number;
  totalCustomers: number;
  totalSuppliers: number;
}

export interface WeeklySales {
  day: string;
  total: number;
}

export interface CreateProductDto {
  name: string;
  sku: string;
  categoryId: string;
  price: number;
  criticalStockLevel: number;
  attributes: ProductAttributeValueDto[];
  parentProductId?: string | null;
}

export interface CreateCustomerDto {
  name: string;
  taxNumber?: string;
  phone?: string;
  email?: string;
  type: number;
}

export interface UpdateCustomerDto {
  name: string;
  taxNumber?: string;
  phone?: string;
  email?: string;
  type: number;
}

export interface ProductAttribute {
  id: string;
  name: string;
  isActive: boolean;
}

export interface CreateProductAttributeDto {
  name: string;
  isActive: boolean;
}

export interface UpdateProductAttributeDto {
  name: string;
  isActive: boolean;
}

export interface ProductAttributeValueDto {
  attributeId: string;
  attributeName?: string;
  value: string;
}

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

export enum StockMovementType {
  Entry = 1,
  Issue = 2
}

export enum StockMovementCategory {
  Purchase = 1,   // Satın Alma
  Sales = 2,      // Satış
  Adjustment = 3  // Depo Sayım / Manuel Düzeltme
}

export interface StockMovement {
  id: string;
  productId: string;
  productName: string;
  customerId?: string | null;
  customerName?: string | null;
  type: StockMovementType;
  category: StockMovementCategory;
  quantity: number;
  unitPrice: number;
  taxRate: number;
  taxAmount: number;
  lineTotal: number;
  description?: string | null;
  createdAt: string;
}

export interface CreateStockMovementDto {
  productId: string;
  customerId?: string | null;
  category: StockMovementCategory;
  type: StockMovementType;
  quantity: number;
  unitPrice: number;
  taxRate: number;
  description?: string | null;
}

export enum InvoiceType {
  Sales = 1,
  Purchase = 2
}

export enum InvoiceStatus {
  Draft = 1,
  Issued = 2,
  Paid = 3
}

export interface InvoiceLine {
  id: string;
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
  taxAmount: number;
  lineTotal: number;
}

export interface Invoice {
  id: string;
  invoiceNumber: string;
  customerId: string;
  customerName: string;
  type: InvoiceType;
  status: InvoiceStatus;
  issueDate: string;
  subTotal: number;
  taxTotal: number;
  grandTotal: number;
  description?: string | null;
  createdAt: string;
  lines: InvoiceLine[];
}

export interface CreateInvoiceLineDto {
  productId: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
}

export interface CreateInvoiceDto {
  customerId: string;
  type: InvoiceType;
  description?: string | null;
  lines: CreateInvoiceLineDto[];
}
