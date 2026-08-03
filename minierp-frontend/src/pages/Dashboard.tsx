import { useEffect } from 'react';
import { useDashboardMe } from '../hooks/useDashboard';
import { useToast } from '../components/feedback';
import { getStoredUser, Roles, roleLabels } from '../auth/roles';
import { DashboardErrorState, DashboardShell } from '../components/dashboard/helpers';
import { MetricStripSkeleton } from '../components/dashboard/MetricStrip';
import { AdminRoleDashboard } from './dashboards/AdminRoleDashboard';
import { SalesRoleDashboard } from './dashboards/SalesRoleDashboard';
import { PurchasingRoleDashboard } from './dashboards/PurchasingRoleDashboard';
import { ProductionRoleDashboard } from './dashboards/ProductionRoleDashboard';
import { AccountingRoleDashboard } from './dashboards/AccountingRoleDashboard';
import { WarehouseRoleDashboard } from './dashboards/WarehouseRoleDashboard';

export const Dashboard = () => {
  const toast = useToast();
  const { data, isLoading, isError, isFetching, refetch } = useDashboardMe();
  const user = getStoredUser();
  const role = user?.role || data?.role || '';
  const firstName = user?.fullName?.trim().split(/\s+/)[0] || 'Kullanıcı';
  const hour = new Date().getHours();
  const greeting = hour < 12 ? 'Günaydın' : hour < 18 ? 'İyi günler' : 'İyi akşamlar';
  const today = new Intl.DateTimeFormat('tr-TR', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
  }).format(new Date());
  const roleLabel = roleLabels[role] || role || 'Operasyon';

  useEffect(() => {
    if (isError) toast.error('Gösterge paneli yüklenemedi. Backend çalışıyor mu?');
  }, [isError, toast]);

  const title = `${greeting}, ${firstName}`;
  const description = `${today} · ${roleLabel} operasyon özeti`;
  const refresh = () => {
    void refetch();
  };

  if (isError && !data) {
    return (
      <DashboardShell title={title} description={description} refreshing={isFetching} onRefresh={refresh}>
        <DashboardErrorState onRetry={refresh} fetching={isFetching} />
      </DashboardShell>
    );
  }

  if (isLoading || !data) {
    return (
      <DashboardShell title={title} description={description} refreshing={isFetching} onRefresh={refresh}>
        <MetricStripSkeleton count={6} />
        <div className="grid grid-cols-1 gap-4 xl:grid-cols-2">
          <div className="card h-64 animate-pulse bg-slate-100/80" />
          <div className="card h-64 animate-pulse bg-slate-100/80" />
        </div>
      </DashboardShell>
    );
  }

  return (
    <DashboardShell title={title} description={description} refreshing={isFetching} onRefresh={refresh}>
      {role === Roles.Admin && data.admin && <AdminRoleDashboard data={data.admin} />}
      {role === Roles.Sales && data.sales && <SalesRoleDashboard data={data.sales} />}
      {role === Roles.Purchasing && data.purchasing && <PurchasingRoleDashboard data={data.purchasing} />}
      {role === Roles.Production && data.production && <ProductionRoleDashboard data={data.production} />}
      {role === Roles.Accounting && data.accounting && <AccountingRoleDashboard data={data.accounting} />}
      {role === Roles.Warehouse && data.warehouse && <WarehouseRoleDashboard data={data.warehouse} />}
      {!data.admin &&
        !data.sales &&
        !data.purchasing &&
        !data.production &&
        !data.accounting &&
        !data.warehouse && (
          <div className="card p-8 text-center text-sm text-slate-500">
            Bu rol için operasyonel dashboard içeriği bulunamadı.
          </div>
        )}
    </DashboardShell>
  );
};
