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
  trackLots: boolean;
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
  trackLots: boolean;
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
  totalStockSalesValue: number;
  totalCustomers: number;
  totalSuppliers: number;
  totalReceivables: number;
  totalPayables: number;
  openReceivableCount: number;
  openPayableCount: number;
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
  trackLots: boolean;
  attributes: ProductAttributeValueDto[];
  parentProductId?: string | null;
}

export interface InventoryLot {
  id: string;
  productId: string;
  warehouseId: string;
  warehouseName: string;
  lotNumber: string;
  quantity: number;
  expiryDate?: string | null;
  createdAt: string;
}

export interface Warehouse {
  id: string;
  code: string;
  name: string;
  isDefault: boolean;
  isActive: boolean;
}

export interface CreateWarehouseDto {
  code: string;
  name: string;
  isDefault: boolean;
}

export interface UpdateWarehouseDto {
  code: string;
  name: string;
  isDefault: boolean;
  isActive: boolean;
}

export enum StockTransferStatus {
  Draft = 1,
  Completed = 2,
  Cancelled = 3
}

export interface StockTransferLine {
  id: string;
  productId: string;
  productName: string;
  productSku: string;
  quantity: number;
  lotNumber?: string | null;
}

export interface StockTransfer {
  id: string;
  transferNumber: string;
  fromWarehouseId: string;
  fromWarehouseName: string;
  toWarehouseId: string;
  toWarehouseName: string;
  status: StockTransferStatus;
  description?: string | null;
  createdAt: string;
  completedAt?: string | null;
  lines: StockTransferLine[];
}

export interface CreateStockTransferDto {
  fromWarehouseId: string;
  toWarehouseId: string;
  description?: string | null;
  completeImmediately?: boolean;
  lines: { productId: string; quantity: number; lotNumber?: string | null }[];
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
  Adjustment = 3, // Depo Sayım / Manuel Düzeltme
  Production = 4  // Üretim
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
  lotNumber?: string | null;
  expiryDate?: string | null;
  warehouseId?: string | null;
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
  paidAmount: number;
  remainingAmount: number;
  description?: string | null;
  sourceWaybillId?: string | null;
  sourceWaybillNumber?: string | null;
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

export enum SalesOrderStatus {
  Draft = 1,
  Confirmed = 2,
  Cancelled = 3,
  Fulfilled = 4
}

export enum SuggestedStockAction {
  None = 0,
  Purchase = 1,
  Produce = 2,
  PurchaseOrProduce = 3
}

export interface SalesOrderLine {
  id: string;
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  reservedQuantity?: number;
  unitPrice: number;
  lineTotal: number;
}

export interface SalesOrder {
  id: string;
  orderNumber: string;
  customerId: string;
  customerName: string;
  orderDate: string;
  status: SalesOrderStatus;
  description?: string | null;
  warehouseId?: string | null;
  warehouseName?: string | null;
  fulfilledInvoiceId?: string | null;
  fulfilledInvoiceNumber?: string | null;
  lines: SalesOrderLine[];
}

export interface UpsertSalesOrderLineDto {
  productId: string;
  quantity: number;
  unitPrice: number;
}

export interface CreateSalesOrderDto {
  customerId: string;
  orderDate?: string | null;
  description?: string | null;
  warehouseId?: string | null;
  lines: UpsertSalesOrderLineDto[];
}

export interface UpdateSalesOrderDto {
  customerId: string;
  orderDate: string;
  description?: string | null;
  warehouseId?: string | null;
  lines: UpsertSalesOrderLineDto[];
}

export interface SalesOrderAvailabilityLine {
  productId: string;
  productName: string;
  sku: string;
  orderedQty: number;
  currentStock: number;
  availableQty: number;
  reservedQty: number;
  shortageQty: number;
  canProduce: boolean;
  suggestedAction: SuggestedStockAction;
}

export interface SalesOrderAvailability {
  salesOrderId: string;
  warehouseId?: string | null;
  warehouseName?: string | null;
  lines: SalesOrderAvailabilityLine[];
}

export enum PurchaseOrderStatus {
  Draft = 1,
  Confirmed = 2,
  Cancelled = 3,
  PartiallyReceived = 4,
  Received = 5
}

export interface PurchaseOrderLine {
  id: string;
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  receivedQuantity: number;
  remainingQuantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface PurchaseOrder {
  id: string;
  orderNumber: string;
  supplierId: string;
  supplierName: string;
  orderDate: string;
  status: PurchaseOrderStatus;
  description?: string | null;
  warehouseId?: string | null;
  warehouseName?: string | null;
  lastReceivedInvoiceId?: string | null;
  lastReceivedInvoiceNumber?: string | null;
  lines: PurchaseOrderLine[];
}

export interface UpsertPurchaseOrderLineDto {
  productId: string;
  quantity: number;
  unitPrice: number;
}

export interface CreatePurchaseOrderDto {
  supplierId: string;
  orderDate?: string | null;
  description?: string | null;
  warehouseId?: string | null;
  lines: UpsertPurchaseOrderLineDto[];
}

export interface UpdatePurchaseOrderDto {
  supplierId: string;
  orderDate: string;
  description?: string | null;
  warehouseId?: string | null;
  lines: UpsertPurchaseOrderLineDto[];
}

export interface ReceivePurchaseOrderLineDto {
  productId: string;
  quantity: number;
}

export interface ReceivePurchaseOrderDto {
  lines?: ReceivePurchaseOrderLineDto[] | null;
  externalDocumentNumber?: string | null;
  description?: string | null;
}

export enum PlanningAction {
  Purchase = 1,
  Produce = 2
}

export interface PlanningSuggestion {
  action: PlanningAction;
  productId: string;
  productName: string;
  sku: string;
  productType: ProductType;
  quantity: number;
  availableQty: number;
  requiredQty: number;
  warehouseId?: string | null;
  warehouseName?: string | null;
  salesOrderId?: string | null;
  salesOrderNumber?: string | null;
  parentProductId?: string | null;
  parentProductName?: string | null;
  depth: number;
}

export interface PlanningResult {
  generatedAt: string;
  salesOrderCount: number;
  suggestions: PlanningSuggestion[];
}

export interface StockValuationLine {
  productId: string;
  productName: string;
  sku: string;
  warehouseId: string;
  warehouseName: string;
  quantity: number;
  averageCost: number;
  stockValue: number;
  salesPrice: number;
  potentialRevenue: number;
  potentialMargin: number;
}

export interface StockValuation {
  totalQuantity: number;
  totalStockValue: number;
  totalPotentialRevenue: number;
  totalPotentialMargin: number;
  missingCostLineCount: number;
  lines: StockValuationLine[];
}

export interface ProfitabilityLine {
  productId: string;
  productName: string;
  sku: string;
  soldQuantity: number;
  revenue: number;
  cost: number;
  grossMargin: number;
  marginPercent: number;
}

export interface Profitability {
  from: string;
  to: string;
  totalRevenue: number;
  totalCost: number;
  totalMargin: number;
  marginPercent: number;
  lines: ProfitabilityLine[];
}

export enum PaymentDirection {
  Incoming = 1, // Müşteriden tahsilat
  Outgoing = 2  // Tedarikçiye ödeme
}

export enum PaymentMethod {
  Cash = 1,
  BankTransfer = 2,
  CreditCard = 3,
  Check = 4,
  PromissoryNote = 5
}

export interface PaymentAllocation {
  id: string;
  invoiceId: string;
  invoiceNumber: string;
  invoiceGrandTotal: number;
  amount: number;
}

export interface Payment {
  id: string;
  paymentNumber: string;
  customerId: string;
  customerName: string;
  direction: PaymentDirection;
  method: PaymentMethod;
  amount: number;
  allocatedAmount: number;
  unallocatedAmount: number;
  paymentDate: string;
  referenceNumber?: string | null;
  description?: string | null;
  createdAt: string;
  allocations: PaymentAllocation[];
}

export interface CreatePaymentAllocationDto {
  invoiceId: string;
  amount: number;
}

export interface CreatePaymentDto {
  customerId: string;
  direction: PaymentDirection;
  method: PaymentMethod;
  amount: number;
  paymentDate?: string | null;
  referenceNumber?: string | null;
  description?: string | null;
  allocations?: CreatePaymentAllocationDto[] | null;
}

export interface OpenInvoice {
  id: string;
  invoiceNumber: string;
  externalInvoiceNumber?: string | null;
  type: InvoiceType;
  issueDate: string;
  grandTotal: number;
  paidAmount: number;
  remainingAmount: number;
}

export interface CustomerBalance {
  customerId: string;
  customerName: string;
  customerType: number;
  totalInvoiced: number;
  totalPaid: number;
  balance: number;
  openInvoiceCount: number;
}

export interface CustomerStatementLine {
  date: string;
  documentType: string;
  documentNumber: string;
  description?: string | null;
  debit: number;
  credit: number;
  runningBalance: number;
  invoiceId?: string | null;
  paymentId?: string | null;
}

export interface CustomerStatement {
  customerId: string;
  customerName: string;
  customerType: number;
  totalDebit: number;
  totalCredit: number;
  balance: number;
  lines: CustomerStatementLine[];
}

export enum ProductionOrderStatus {
  Draft = 1,
  Released = 2,
  Completed = 3,
  Cancelled = 4,
  InProgress = 5
}

export enum ProductionOrderOperationStatus {
  Pending = 1,
  Completed = 2,
  InProgress = 3
}

export interface ProductionOrderLine {
  id: string;
  componentProductId: string;
  componentProductName: string;
  quantityPerUnit: number;
  requiredQuantity: number;
  currentStock?: number | null;
}

export interface ProductionOrderOperation {
  id: string;
  operationId: string;
  operationName: string;
  sequence: number;
  durationMinutes: number;
  completedQuantity: number;
  maxCompletableQuantity: number;
  status: ProductionOrderOperationStatus;
  completedAt?: string | null;
}

export interface ProductionOrder {
  id: string;
  orderNumber: string;
  productId: string;
  productName: string;
  productSku: string;
  quantity: number;
  status: ProductionOrderStatus;
  salesOrderId?: string | null;
  salesOrderNumber?: string | null;
  description?: string | null;
  estimatedDurationMinutes: number;
  createdAt: string;
  completedAt?: string | null;
  nextOperationId?: string | null;
  completedOperationCount: number;
  lines: ProductionOrderLine[];
  operations: ProductionOrderOperation[];
}

export interface CreateProductionOrderDto {
  productId: string;
  quantity: number;
  salesOrderId?: string | null;
  description?: string | null;
}

export interface TenantUser {
  id: string;
  fullName: string;
  email: string;
  role: string;
  isActive: boolean;
  createdAt: string;
}

export interface CreateTenantUserDto {
  fullName: string;
  email: string;
  password: string;
  role: string;
}

export interface UpdateTenantUserDto {
  fullName: string;
  role: string;
  isActive: boolean;
}

