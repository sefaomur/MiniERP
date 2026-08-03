import { Roles, getStoredUser } from './roles';

/**
 * Backend RoleNames sabitlerinin birebir aynası.
 * Sayfaya erişim (roles.tsx) ile o sayfadaki tekil aksiyon yetkisi farklıdır:
 * ör. Depo rolü depoları görebilir ama düzenleyemez. UI bu ayrımı
 * gizlemezse kullanıcı butona basar ve 403 alır.
 */
const CAPABILITIES = {
  productWrite: [Roles.Admin],
  warehouseWrite: [Roles.Admin],
  salesOps: [Roles.Admin, Roles.Sales],
  invoiceDelete: [Roles.Admin],
  paymentOps: [Roles.Admin, Roles.Accounting],
  customerWrite: [Roles.Admin, Roles.Sales, Roles.Purchasing],
  customerDelete: [Roles.Admin],
  customerRead: [Roles.Admin, Roles.Sales, Roles.Purchasing, Roles.Accounting],
  purchasingOps: [Roles.Admin, Roles.Purchasing],
  productionOps: [Roles.Admin, Roles.Production],
} as const;

export type Capability = keyof typeof CAPABILITIES;

export function roleCan(role: string | undefined, capability: Capability): boolean {
  if (!role) return false;
  return (CAPABILITIES[capability] as readonly string[]).includes(role);
}

/** Oturumdaki kullanıcının rolü; yoksa boş string. */
export function currentRole(): string {
  return getStoredUser()?.role ?? '';
}

export function can(capability: Capability): boolean {
  return roleCan(currentRole(), capability);
}
