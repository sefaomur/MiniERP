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
  productType: ProductType;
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
  productType: ProductType;
  price: number;
  criticalStockLevel: number;
  attributes: ProductAttributeValueDto[];
  parentProductId?: string | null;
}

export enum ProductType {
  RawMaterial = 1,
  SemiFinished = 2,
  Finished = 3,
  Consumable = 4
}

export interface BomLine {
  id: string;
  componentProductId: string;
  componentProductName: string;
  componentSku: string;
  componentProductType: ProductType;
  quantity: number;
}

export interface BomOperation {
  id: string;
  operationId: string;
  operationName: string;
  sequence: number;
  durationMinutes: number;
}

export interface Bom {
  id: string;
  productId: string;
  productName: string;
  productType: ProductType;
  lines: BomLine[];
  operations: BomOperation[];
  totalDurationMinutes: number;
}

export interface UpsertBomLineDto {
  componentProductId: string;
  quantity: number;
}

export interface UpsertBomOperationDto {
  operationId: string;
  sequence: number;
  durationMinutes: number;
}

export interface UpsertBomDto {
  lines: UpsertBomLineDto[];
  operations: UpsertBomOperationDto[];
}

export interface Operation {
  id: string;
  name: string;
  isActive: boolean;
}

export interface CreateOperationDto {
  name: string;
  isActive: boolean;
}

export interface UpdateOperationDto {
  name: string;
  isActive: boolean;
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
  productType: ProductType;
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

export enum TaxCalculationType {
  Percentage = 1,
  FixedAmount = 2
}

export enum TaxApplicability {
  Purchase = 1,
  Sales = 2,
  Both = 3
}

export interface TaxDefinition {
  id: string;
  name: string;
  code: string;
  calculationType: TaxCalculationType;
  defaultValue: number;
  applicability: TaxApplicability;
  isDefault: boolean;
  isActive: boolean;
}

export interface TaxDefinitionInput {
  name: string;
  code: string;
  calculationType: TaxCalculationType;
  defaultValue: number;
  applicability: TaxApplicability;
  isDefault: boolean;
  isActive: boolean;
}

export interface AppliedTax {
  taxDefinitionId: string;
  taxName: string;
  taxCode: string;
  calculationType: TaxCalculationType;
  appliedValue: number;
  taxAmount: number;
}

export interface SelectedTax {
  taxDefinitionId: string;
  value: number;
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
  taxes: AppliedTax[];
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
  taxes: SelectedTax[];
  supplierInvoiceNumber?: string | null;
  description?: string | null;
}

export enum InvoiceType {
  Sales = 1,
  Purchase = 2
}

export enum DocumentKind {
  Invoice = 1,  // Fatura
  Waybill = 2   // İrsaliye
}

export enum InvoiceStatus {
  Draft = 1,
  Issued = 2,
  Paid = 3,
  PendingWarehouse = 4
}

export interface InvoiceLine {
  id: string;
  stockMovementId?: string | null;
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  taxes: AppliedTax[];
  taxAmount: number;
  lineTotal: number;
}

export interface Invoice {
  id: string;
  invoiceNumber: string;
  externalInvoiceNumber?: string | null;
  customerId: string;
  customerName: string;
  type: InvoiceType;
  documentKind: DocumentKind;
  status: InvoiceStatus;
  issueDate: string;
  subTotal: number;
  taxTotal: number;
  grandTotal: number;
  description?: string | null;
  createdAt: string;
  lines: InvoiceLine[];
}

export interface CreateTradeDocumentLineDto {
  productId: string;
  quantity: number;
  unitPrice: number;
  taxes: SelectedTax[];
}

export interface CreatePurchaseDocumentDto {
  supplierId: string;
  documentKind: DocumentKind;
  externalDocumentNumber: string;
  issueDate?: string | null;
  description?: string | null;
  lines: CreateTradeDocumentLineDto[];
}

export interface CreateSalesDocumentDto {
  customerId: string;
  documentKind: DocumentKind;
  issueDate?: string | null;
  description?: string | null;
  lines: CreateTradeDocumentLineDto[];
}

export interface TradeDocument {
  invoiceId: string;
  invoiceNumber: string;
  externalInvoiceNumber?: string | null;
  documentKind: DocumentKind;
  customerId: string;
  customerName: string;
  issueDate: string;
  subTotal: number;
  taxTotal: number;
  grandTotal: number;
  description?: string | null;
  lines: TradeDocumentLine[];
  stockMovementIds: string[];
}

export interface TradeDocumentLine {
  stockMovementId?: string | null;
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  taxes: AppliedTax[];
  taxAmount: number;
  lineTotal: number;
}

export interface BasketLine {
  id: string;
  mainProductId: string;
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  taxes: SelectedTax[];
}
