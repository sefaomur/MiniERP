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
  backflushOperationId?: string | null;
  backflushOperationName?: string | null;
}

export interface BomOperation {
  id: string;
  operationId: string;
  operationName: string;
  workCenterId?: string | null;
  workCenterCode?: string | null;
  workCenterName?: string | null;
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
  backflushOperationId?: string | null;
}

export interface UpsertBomOperationDto {
  operationId: string;
  sequence: number;
  durationMinutes: number;
  workCenterId?: string | null;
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

export enum CustomerType {
  Customer = 1,
  Supplier = 2,
  Both = 3,
}

export interface Customer {
  id: string;
  name: string;
  taxNumber?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  city?: string | null;
  defaultPaymentTermDays?: number | null;
  creditLimit?: number | null;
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

export interface DashboardOrderQueueItem {
  id: string;
  orderNumber: string;
  customerName: string;
  orderDate: string;
  lineCount: number;
  status: SalesOrderStatus;
}

export interface DashboardPurchaseOrderQueueItem {
  id: string;
  orderNumber: string;
  supplierName: string;
  orderDate: string;
  status: PurchaseOrderStatus;
  remainingQtySum: number;
  lastReceivedInvoiceNumber?: string;
}

export interface DashboardProductionOrderQueueItem {
  id: string;
  orderNumber: string;
  productName: string;
  quantity: number;
  status: ProductionOrderStatus;
  nextOperationName?: string;
  completedOperationCount: number;
  totalOperationCount: number;
  createdAt: string;
}

export interface DashboardInvoiceQueueItem {
  id: string;
  invoiceNumber: string;
  type: InvoiceType;
  documentKind: DocumentKind;
  status: InvoiceStatus;
  customerName: string;
  grandTotal: number;
  remainingAmount: number;
  issueDate: string;
  lineCount: number;
  ageDays: number;
}

export interface DashboardCriticalStockItem {
  productId: string;
  name: string;
  sku: string;
  currentStock: number;
  criticalStockLevel: number;
  shortage: number;
}

export interface DashboardShortageItem {
  salesOrderId?: string;
  salesOrderNumber?: string;
  productId: string;
  productName: string;
  sku: string;
  shortageQty: number;
  suggestedAction: string;
}

export interface DashboardSuggestionItem {
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  availableQty: number;
  salesOrderNumber?: string;
  action: string;
}

export interface DashboardProductionShortageItem {
  orderId: string;
  orderNumber: string;
  componentName: string;
  requiredQty: number;
  currentStock: number;
}

export interface DashboardPaymentQueueItem {
  id: string;
  paymentNumber: string;
  customerName: string;
  direction: PaymentDirection;
  unallocatedAmount: number;
  paymentDate: string;
}

export interface DashboardBalanceItem {
  customerId: string;
  customerName: string;
  customerType: number;
  balance: number;
  openInvoiceCount: number;
}

export interface DashboardTransferQueueItem {
  id: string;
  transferNumber: string;
  fromWarehouseName: string;
  toWarehouseName: string;
  createdAt: string;
}

export interface DashboardMovementItem {
  id: string;
  productName: string;
  type: StockMovementType;
  category: StockMovementCategory;
  quantity: number;
  warehouseName: string;
  createdAt: string;
}

export interface DashboardAuditItem {
  id: string;
  action: string;
  entityType: string;
  entityNumber?: string;
  summary: string;
  userEmail?: string;
  createdAt: string;
}

export interface AdminDashboard {
  pendingWarehouseCount: number;
  openSalesOrderCount: number;
  openPurchaseOrderCount: number;
  activeProductionOrderCount: number;
  openReceivableCount: number;
  openPayableCount: number;
  totalReceivables: number;
  totalPayables: number;
  totalStockValue: number;
  weeklySalesTotal: number;
  pendingWarehouse: DashboardInvoiceQueueItem[];
  criticalStock: DashboardCriticalStockItem[];
  recentAudit: DashboardAuditItem[];
}

export interface SalesDashboard {
  confirmedOrderCount: number;
  draftOrderCount: number;
  shortageAlertCount: number;
  openReceivableCount: number;
  totalReceivables: number;
  weeklySalesTotal: number;
  confirmedOrders: DashboardOrderQueueItem[];
  draftOrders: DashboardOrderQueueItem[];
  shortages: DashboardShortageItem[];
  openReceivables: DashboardInvoiceQueueItem[];
  weeklySales: WeeklySales[];
}

export interface PurchasingDashboard {
  openPurchaseOrderCount: number;
  partialReceiptCount: number;
  purchaseSuggestionCount: number;
  pendingInboundCount: number;
  openPayableCount: number;
  totalPayables: number;
  openPurchaseOrders: DashboardPurchaseOrderQueueItem[];
  partialReceipts: DashboardPurchaseOrderQueueItem[];
  purchaseSuggestions: DashboardSuggestionItem[];
  pendingInbound: DashboardInvoiceQueueItem[];
  openPayables: DashboardInvoiceQueueItem[];
}

export interface ProductionDashboard {
  activeOrderCount: number;
  draftOrderCount: number;
  blockedOrderCount: number;
  produceSuggestionCount: number;
  completedThisWeekCount: number;
  completedThisWeekQty: number;
  shopFloor: DashboardProductionOrderQueueItem[];
  draftOrders: DashboardProductionOrderQueueItem[];
  componentShortages: DashboardProductionShortageItem[];
  produceSuggestions: DashboardSuggestionItem[];
}

export interface AccountingDashboard {
  totalReceivables: number;
  openReceivableCount: number;
  totalPayables: number;
  openPayableCount: number;
  unallocatedPaymentCount: number;
  monthRevenue: number;
  monthCost: number;
  monthMargin: number;
  monthMarginPercent: number;
  oldestOpenInvoices: DashboardInvoiceQueueItem[];
  unallocatedPayments: DashboardPaymentQueueItem[];
  topBalances: DashboardBalanceItem[];
}

export interface WarehouseDashboard {
  pendingApprovalCount: number;
  purchasePendingCount: number;
  salesPendingCount: number;
  draftTransferCount: number;
  criticalStockCount: number;
  pendingApprovals: DashboardInvoiceQueueItem[];
  draftTransfers: DashboardTransferQueueItem[];
  criticalStock: DashboardCriticalStockItem[];
  recentMovements: DashboardMovementItem[];
}

export interface RoleDashboard {
  role: string;
  admin?: AdminDashboard;
  sales?: SalesDashboard;
  purchasing?: PurchasingDashboard;
  production?: ProductionDashboard;
  accounting?: AccountingDashboard;
  warehouse?: WarehouseDashboard;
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

export enum WarehouseKind {
  Storage = 1,
  Wip = 2,
  Quarantine = 3
}

export interface Warehouse {
  id: string;
  code: string;
  name: string;
  kind: WarehouseKind;
  isDefault: boolean;
  isActive: boolean;
}

export interface CreateWarehouseDto {
  code: string;
  name: string;
  kind?: WarehouseKind;
  isDefault: boolean;
}

export interface UpdateWarehouseDto {
  code: string;
  name: string;
  kind: WarehouseKind;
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
  taxNumber?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  city?: string | null;
  defaultPaymentTermDays?: number | null;
  creditLimit?: number | null;
  type: number;
}

export interface UpdateCustomerDto {
  name: string;
  taxNumber?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  city?: string | null;
  defaultPaymentTermDays?: number | null;
  creditLimit?: number | null;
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
  Waybill = 2,  // İrsaliye
  CreditNote = 3, // Alacak dekontu
  DebitNote = 4   // Borç dekontu
}

export enum InvoiceStatus {
  Draft = 1,
  Issued = 2,
  Paid = 3,
  PendingWarehouse = 4,
  /** Kesinleşmiş belge silinmez; ters stok kaydıyla iptal edilir */
  Cancelled = 5,
  /** Depo malı kabul etmedi; stok işlenmedi, sipariş yeniden sevke açıldı */
  Rejected = 6
}

/** Alış faturasında PO × mal kabul × tedarikçi faturası eşleşme sonucu */
export enum ThreeWayMatchStatus {
  NotApplicable = 1,
  Matched = 2,
  PriceVarianceAccepted = 3,
  QuantityVarianceAccepted = 4
}

export interface InvoiceLine {
  id: string;
  stockMovementId?: string | null;
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  orderedUnitPrice?: number | null;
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
  dueDate?: string | null;
  matchStatus?: ThreeWayMatchStatus;
  matchNote?: string | null;
  matchOverrideReason?: string | null;
  matchedAt?: string | null;
  sourcePurchaseOrderId?: string | null;
  sourcePurchaseOrderNumber?: string | null;
  sourceSalesOrderId?: string | null;
  sourceSalesOrderNumber?: string | null;
  sourceInvoiceId?: string | null;
  sourceInvoiceNumber?: string | null;
  appliedToSourceAmount?: number;
  affectsStock?: boolean;
  subTotal: number;
  taxTotal: number;
  grandTotal: number;
  paidAmount: number;
  remainingAmount: number;
  description?: string | null;
  sourceWaybillId?: string | null;
  sourceWaybillNumber?: string | null;
  cancelledAt?: string | null;
  cancellationReason?: string | null;
  createdAt: string;
  lines: InvoiceLine[];
}

export interface SupplierInvoiceLineDto {
  invoiceLineId: string;
  quantity: number;
  unitPrice: number;
}

export interface CreateInvoiceFromWaybillDto {
  externalInvoiceNumber?: string | null;
  issueDate?: string | null;
  lines?: SupplierInvoiceLineDto[];
  matchOverrideReason?: string | null;
}

export interface ThreeWayMatchLine {
  invoiceLineId: string;
  productId: string;
  productName: string;
  orderedQuantity: number;
  receivedQuantity: number;
  invoicedQuantity: number;
  orderedUnitPrice: number;
  invoicedUnitPrice: number;
  quantityVariance: number;
  priceVariance: number;
  priceVariancePercent: number;
  isBlocking: boolean;
  note?: string | null;
}

export interface ThreeWayMatchResult {
  waybillId: string;
  purchaseOrderId?: string | null;
  purchaseOrderNumber?: string | null;
  isMatched: boolean;
  hasBlockingVariance: boolean;
  requiresOverrideReason: boolean;
  suggestedStatus: ThreeWayMatchStatus;
  summary: string;
  lines: ThreeWayMatchLine[];
}

export interface CreateAdjustmentDocumentDto {
  customerId: string;
  type: InvoiceType;
  documentKind: DocumentKind;
  sourceInvoiceId?: string | null;
  affectsStock: boolean;
  externalDocumentNumber?: string | null;
  issueDate?: string | null;
  description?: string | null;
  lines: CreateTradeDocumentLineDto[];
}

export interface AdjustmentDocument {
  invoiceId: string;
  invoiceNumber: string;
  documentKind: DocumentKind;
  type: InvoiceType;
  status: InvoiceStatus;
  affectsStock: boolean;
  sourceInvoiceId?: string | null;
  sourceInvoiceNumber?: string | null;
  appliedToSourceAmount: number;
  subTotal: number;
  taxTotal: number;
  grandTotal: number;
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
  /** Tüm miktar depo onayı ile fiilen çıktı */
  Fulfilled = 4,
  /** En az bir sevk irsaliyesi depo onayı bekliyor */
  Shipping = 5,
  /** Bir kısmı sevk edildi; kalan için yeni irsaliye açılabilir */
  PartiallyFulfilled = 6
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
  shippedQuantity: number;
  deliveredQuantity: number;
  remainingQuantity: number;
  pendingWarehouseQuantity: number;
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
  requestedDeliveryDate?: string | null;
  paymentTermDays?: number | null;
  status: SalesOrderStatus;
  description?: string | null;
  warehouseId?: string | null;
  warehouseName?: string | null;
  lastFulfilledInvoiceId?: string | null;
  lastFulfilledInvoiceNumber?: string | null;
  subTotal: number;
  /** Belge oluşturulduğunda uygulanacak varsayılan vergilerin tutarı */
  taxTotal: number;
  grandTotal: number;
  lines: SalesOrderLine[];
}

export interface FulfillSalesOrderLineDto {
  productId: string;
  quantity: number;
}

export interface FulfillSalesOrderDto {
  lines?: FulfillSalesOrderLineDto[] | null;
  description?: string | null;
}

export interface UpsertSalesOrderLineDto {
  productId: string;
  quantity: number;
  unitPrice: number;
}

export interface CreateSalesOrderDto {
  customerId: string;
  orderDate?: string | null;
  requestedDeliveryDate?: string | null;
  paymentTermDays?: number | null;
  description?: string | null;
  warehouseId?: string | null;
  lines: UpsertSalesOrderLineDto[];
}

export interface UpdateSalesOrderDto {
  customerId: string;
  orderDate: string;
  requestedDeliveryDate?: string | null;
  paymentTermDays?: number | null;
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
  Received = 5,
  /** Mal kabul irsaliyesi kesildi; stok girişi depo onayını bekliyor */
  AwaitingWarehouse = 6
}

export interface PurchaseOrderLine {
  id: string;
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  /** Mal kabul belgesine alınan toplam */
  shippedQuantity: number;
  /** Depo onayı verilmiş, stoğa giren miktar */
  receivedQuantity: number;
  /** İrsaliyesi kesilmiş, depo onayı bekleyen miktar */
  pendingWarehouseQuantity: number;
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
  requestedDeliveryDate?: string | null;
  paymentTermDays?: number | null;
  status: PurchaseOrderStatus;
  description?: string | null;
  warehouseId?: string | null;
  warehouseName?: string | null;
  lastReceivedInvoiceId?: string | null;
  lastReceivedInvoiceNumber?: string | null;
  subTotal: number;
  /** Belge oluşturulduğunda uygulanacak varsayılan vergilerin tutarı */
  taxTotal: number;
  grandTotal: number;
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
  requestedDeliveryDate?: string | null;
  paymentTermDays?: number | null;
  description?: string | null;
  warehouseId?: string | null;
  lines: UpsertPurchaseOrderLineDto[];
}

export interface UpdatePurchaseOrderDto {
  supplierId: string;
  orderDate: string;
  requestedDeliveryDate?: string | null;
  paymentTermDays?: number | null;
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
  /** Tedarikçi irsaliye numarası (zorunlu) */
  externalDocumentNumber: string;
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
  incomingQty: number;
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

export interface CustomerAccountSide {
  grossInvoiceAmount: number;
  creditNoteAmount: number;
  paymentAmount: number;
  allocatedPaymentAmount: number;
  advanceAmount: number;
  ledgerBalance: number;
  openInvoiceBalance: number;
  overdueAmount: number;
  openInvoiceCount: number;
}

export interface CustomerAccountDocument {
  id: string;
  documentNumber: string;
  externalDocumentNumber?: string | null;
  type: InvoiceType;
  documentKind: DocumentKind;
  status: InvoiceStatus;
  issueDate: string;
  dueDate?: string | null;
  daysOverdue: number;
  grandTotal: number;
  paidAmount: number;
  remainingAmount: number;
  sourceWaybillId?: string | null;
  sourceWaybillNumber?: string | null;
  sourceSalesOrderId?: string | null;
  sourceSalesOrderNumber?: string | null;
  sourcePurchaseOrderId?: string | null;
  sourcePurchaseOrderNumber?: string | null;
  sourceInvoiceId?: string | null;
  sourceInvoiceNumber?: string | null;
}

export interface CustomerAccountPayment {
  id: string;
  paymentNumber: string;
  direction: PaymentDirection;
  method: PaymentMethod;
  accountName: string;
  paymentDate: string;
  amount: number;
  allocatedAmount: number;
  advanceAmount: number;
  referenceNumber?: string | null;
  description?: string | null;
  isCancelled: boolean;
}

export interface CustomerAccountEntry {
  date: string;
  entryType: string;
  documentNumber: string;
  description?: string | null;
  receivableChange: number;
  payableChange: number;
  netChange: number;
  runningNetPosition: number;
  invoiceId?: string | null;
  paymentId?: string | null;
}

export interface CustomerOrderLineProgress {
  productId: string;
  productName: string;
  sku: string;
  orderedQuantity: number;
  deliveredQuantity: number;
  invoicedQuantity: number;
  remainingDeliveryQuantity: number;
  remainingInvoiceQuantity: number;
  deliveryVarianceQuantity: number;
  invoiceVarianceQuantity: number;
  unitPrice: number;
  orderedNetAmount: number;
  invoicedAmount: number;
}

export interface CustomerOrderProgress {
  id: string;
  orderNumber: string;
  type: InvoiceType;
  orderDate: string;
  status: number;
  orderedNetAmount: number;
  invoicedAmount: number;
  orderedQuantity: number;
  deliveredQuantity: number;
  invoicedQuantity: number;
  remainingDeliveryQuantity: number;
  remainingInvoiceQuantity: number;
  lines: CustomerOrderLineProgress[];
  documents: CustomerAccountDocument[];
}

export interface CustomerAccountDetail {
  customerId: string;
  customerName: string;
  customerType: CustomerType;
  taxNumber?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  city?: string | null;
  defaultPaymentTermDays?: number | null;
  creditLimit?: number | null;
  asOf: string;
  sales: CustomerAccountSide;
  purchase: CustomerAccountSide;
  netPosition: number;
  documents: CustomerAccountDocument[];
  payments: CustomerAccountPayment[];
  entries: CustomerAccountEntry[];
  orders: CustomerOrderProgress[];
}

export enum TreasuryAccountType {
  Cash = 1,
  Bank = 2
}

export interface TreasuryAccount {
  id: string;
  name: string;
  type: TreasuryAccountType;
  accountNumber?: string | null;
  iban?: string | null;
  isActive: boolean;
  balance: number;
}

export interface CreateTreasuryAccountDto {
  name: string;
  type: TreasuryAccountType;
  accountNumber?: string | null;
  iban?: string | null;
}

export interface ReconciliationPreview {
  accountId: string;
  accountName: string;
  periodStart: string;
  periodEnd: string;
  openingBalance: number;
  systemClosingBalance: number;
  periodNet: number;
  movements: {
    paymentId: string;
    paymentNumber: string;
    paymentDate: string;
    direction: PaymentDirection;
    customerName: string;
    amount: number;
    signedAmount: number;
    referenceNumber?: string | null;
    description?: string | null;
  }[];
}

export interface AccountReconciliation {
  id: string;
  accountId: string;
  accountName: string;
  periodStart: string;
  periodEnd: string;
  statementDate: string;
  openingBalance: number;
  expectedClosingBalance: number;
  systemClosingBalance: number;
  difference: number;
  isReconciled: boolean;
  reconciledAt?: string | null;
  notes?: string | null;
  createdAt: string;
}

export interface CreateReconciliationDto {
  accountId: string;
  periodStart: string;
  periodEnd: string;
  expectedClosingBalance: number;
  notes?: string | null;
  forceReconcile?: boolean;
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
  accountId: string;
  accountName: string;
  amount: number;
  allocatedAmount: number;
  unallocatedAmount: number;
  paymentDate: string;
  referenceNumber?: string | null;
  description?: string | null;
  createdAt: string;
  isCancelled: boolean;
  cancelledAt?: string | null;
  cancellationReason?: string | null;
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
  accountId?: string | null;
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
  receivableBalance: number;
  payableBalance: number;
  balance: number;
  openInvoiceCount: number;
}

export interface AgingInvoice {
  invoiceId: string;
  invoiceNumber: string;
  externalInvoiceNumber?: string | null;
  issueDate: string;
  dueDate?: string | null;
  daysOverdue: number;
  grandTotal: number;
  paidAmount: number;
  remainingAmount: number;
  bucketIndex: number;
}

export interface AgingCustomer {
  customerId: string;
  customerName: string;
  total: number;
  overdueTotal: number;
  bucketAmounts: number[];
  invoices: AgingInvoice[];
}

export interface AgingBucket {
  label: string;
  fromDay?: number | null;
  toDay?: number | null;
  amount: number;
  invoiceCount: number;
}

export interface AgingReport {
  direction: PaymentDirection;
  asOf: string;
  total: number;
  overdueTotal: number;
  buckets: AgingBucket[];
  customers: AgingCustomer[];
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
  reservedQuantity?: number;
  issuedQuantity?: number;
  backflushOperationId?: string | null;
  currentStock?: number | null;
}

export interface ProductionOrderOperation {
  id: string;
  operationId: string;
  operationName: string;
  workCenterId?: string | null;
  workCenterCode?: string | null;
  workCenterName?: string | null;
  sequence: number;
  durationMinutes: number;
  completedQuantity: number;
  scrappedQuantity: number;
  reworkedQuantity: number;
  maxCompletableQuantity: number;
  maxScrapableQuantity: number;
  maxReworkableQuantity: number;
  inWipQuantity: number;
  status: ProductionOrderOperationStatus;
  startedAt?: string | null;
  completedAt?: string | null;
}

export interface ProductionOrderConfirmation {
  id: string;
  productionOrderOperationId: string;
  operationName: string;
  sequence: number;
  quantity: number;
  scrapQuantity: number;
  scrapReason?: string | null;
  reworkQuantity: number;
  reworkReason?: string | null;
  userId?: string | null;
  isReversed: boolean;
  createdAt: string;
}

export interface ProductionOrder {
  id: string;
  orderNumber: string;
  productId: string;
  productName: string;
  productSku: string;
  productTrackLots: boolean;
  warehouseId: string;
  warehouseName?: string | null;
  quantity: number;
  producedQuantity: number;
  scrappedQuantity: number;
  reworkedQuantity: number;
  status: ProductionOrderStatus;
  salesOrderId?: string | null;
  salesOrderNumber?: string | null;
  parentProductionOrderId?: string | null;
  description?: string | null;
  plannedStart?: string | null;
  plannedEnd?: string | null;
  estimatedDurationMinutes: number;
  createdAt: string;
  completedAt?: string | null;
  nextOperationId?: string | null;
  completedOperationCount: number;
  lines: ProductionOrderLine[];
  operations: ProductionOrderOperation[];
  confirmations: ProductionOrderConfirmation[];
}

export interface CreateProductionOrderDto {
  productId: string;
  quantity: number;
  warehouseId?: string | null;
  salesOrderId?: string | null;
  description?: string | null;
  plannedStart?: string | null;
  plannedEnd?: string | null;
}

export interface CompleteProductionOperationDto {
  quantity: number;
  scrapQuantity: number;
  scrapReason?: string | null;
  reworkQuantity?: number;
  reworkReason?: string | null;
  finishedLotExpiryDate?: string | null;
  finishedLotNumber?: string | null;
}

export interface ScrapProductionOperationDto {
  scrapQuantity: number;
  scrapReason: string;
}

export interface ReworkProductionOperationDto {
  reworkQuantity: number;
  reworkReason: string;
}

export interface SplitProductionOrderDto {
  quantity: number;
}

export interface ShortCloseDto {
  scrapReason?: string | null;
}

export interface ShopFloorQueueItem {
  productionOrderId: string;
  orderNumber: string;
  productId: string;
  productName: string;
  productSku: string;
  operationId: string;
  productionOrderOperationId: string;
  operationName: string;
  workCenterId?: string | null;
  workCenterCode?: string | null;
  workCenterName?: string | null;
  sequence: number;
  durationMinutes: number;
  orderQuantity: number;
  completedQuantity: number;
  maxCompletableQuantity: number;
  maxScrapableQuantity: number;
  maxReworkableQuantity: number;
  inWipQuantity: number;
  plannedStart?: string | null;
  plannedEnd?: string | null;
}

export interface WorkCenterLoad {
  workCenterId: string;
  code: string;
  name: string;
  capacityPerHour?: number | null;
  remainingMinutes: number;
  loadRatio?: number | null;
  openOperationCount: number;
}

export interface WorkCenter {
  id: string;
  code: string;
  name: string;
  isActive: boolean;
  capacityPerHour?: number | null;
}

export interface CreateWorkCenterDto {
  code: string;
  name: string;
  capacityPerHour?: number | null;
}

export interface UpdateWorkCenterDto {
  code: string;
  name: string;
  isActive: boolean;
  capacityPerHour?: number | null;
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

