import { useState } from 'react';
import { Edit, Plus, Trash2 } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useToast, useConfirm } from '../components/feedback';
import {
  useCreateTaxDefinition,
  useDeleteTaxDefinition,
  useTaxDefinitions,
  useUpdateTaxDefinition,
} from '../hooks/useTaxDefinitions';
import {
  TaxApplicability,
  TaxCalculationType,
  type TaxDefinition,
  type TaxDefinitionInput,
} from '../types';

const emptyForm: TaxDefinitionInput = {
  name: '',
  code: '',
  calculationType: TaxCalculationType.Percentage,
  defaultValue: 20,
  applicability: TaxApplicability.Both,
  isDefault: false,
  isActive: true,
};

export const TaxDefinitionList = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const { data, isLoading, isError } = useTaxDefinitions();
  const createMutation = useCreateTaxDefinition();
  const updateMutation = useUpdateTaxDefinition();
  const deleteMutation = useDeleteTaxDefinition();
  const [isOpen, setIsOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [form, setForm] = useState<TaxDefinitionInput>({ ...emptyForm });

  const close = () => {
    setIsOpen(false);
    setEditingId(null);
    setForm({ ...emptyForm });
  };

  const edit = (tax: TaxDefinition) => {
    setEditingId(tax.id);
    setForm({
      name: tax.name,
      code: tax.code,
      calculationType: tax.calculationType,
      defaultValue: tax.defaultValue,
      applicability: tax.applicability,
      isDefault: tax.isDefault,
      isActive: tax.isActive,
    });
    setIsOpen(true);
  };

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    const options = {
      onSuccess: close,
      onError: (error: unknown) => toast.apiError(error),
    };
    if (editingId) updateMutation.mutate({ id: editingId, data: form }, options);
    else createMutation.mutate(form, options);
  };

  const deactivate = async (tax: TaxDefinition) => {
    const ok = await confirm({
      title: 'Vergiyi pasifleştir',
      message: `"${tax.name}" vergi tanımını pasifleştirmek istiyor musunuz?`,
      confirmLabel: 'Pasifleştir',
      tone: 'danger',
    });
    if (!ok) return;
    deleteMutation.mutate(tax.id, {
      onError: error => toast.apiError(error),
    });
  };

  const applicabilityLabel = (value: TaxApplicability) =>
    value === TaxApplicability.Purchase ? 'Satın Alma'
      : value === TaxApplicability.Sales ? 'Satış' : 'Her İkisi';

  return (
    <div className="space-y-6">
      <PageHeader
        title="Vergi Tanımları"
        description="Belge kalemlerinde kullanılacak KDV ve diğer vergi oranları."
        actions={
          <button type="button" onClick={() => setIsOpen(true)} className="btn-primary">
            <Plus size={18} /> Yeni Vergi
          </button>
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Vergiler yüklenirken hata oluştu."
        emptyText="Henüz vergi tanımı eklenmemiş."
        searchPlaceholder="Vergi ara…"
        rows={data ?? []}
        rowKey={tax => tax.id}
        columns={[
          {
            id: 'name',
            header: 'Ad / Kod',
            searchValue: tax => `${tax.name} ${tax.code}`,
            cell: tax => (
              <>
                <span className="font-medium text-slate-900">{tax.name}</span>
                <span className="block text-xs text-slate-500">{tax.code}</span>
              </>
            ),
          },
          {
            id: 'calculationType',
            header: 'Hesaplama',
            cell: tax => (tax.calculationType === TaxCalculationType.Percentage ? 'Yüzde' : 'Sabit Tutar'),
          },
          {
            id: 'defaultValue',
            header: 'Varsayılan',
            cell: tax => (
              <>
                {tax.calculationType === TaxCalculationType.Percentage ? `%${tax.defaultValue}` : `₺${tax.defaultValue}`}
                {tax.isDefault && <span className="ml-2 text-xs text-blue-600">Otomatik seçilir</span>}
              </>
            ),
          },
          {
            id: 'applicability',
            header: 'Kullanım',
            cell: tax => applicabilityLabel(tax.applicability),
          },
          {
            id: 'status',
            header: 'Durum',
            cell: tax => (
              <StatusBadge tone={tax.isActive ? 'emerald' : 'slate'}>
                {tax.isActive ? 'Aktif' : 'Pasif'}
              </StatusBadge>
            ),
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: tax => (
              <div className="flex justify-end gap-1">
                <button
                  type="button"
                  onClick={() => edit(tax)}
                  className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                  aria-label="Düzenle"
                >
                  <Edit size={16} />
                </button>
                {tax.isActive && (
                  <button
                    type="button"
                    onClick={() => deactivate(tax)}
                    className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                    aria-label="Pasifleştir"
                  >
                    <Trash2 size={16} />
                  </button>
                )}
              </div>
            ),
          },
        ]}
      />

      <Modal isOpen={isOpen} onClose={close} title={editingId ? 'Vergi Düzenle' : 'Yeni Vergi'}>
        <form onSubmit={submit} className="space-y-4">
          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="field-label">Vergi Adı</label>
              <input required className="field-input" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} />
            </div>
            <div>
              <label className="field-label">Kod</label>
              <input required className="field-input uppercase" value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} />
            </div>
          </div>
          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="field-label">Hesaplama</label>
              <select className="field-input bg-white" value={form.calculationType} onChange={e => setForm({ ...form, calculationType: Number(e.target.value) })}>
                <option value={TaxCalculationType.Percentage}>Yüzde</option>
                <option value={TaxCalculationType.FixedAmount}>Sabit Tutar</option>
              </select>
            </div>
            <div>
              <label className="field-label">Varsayılan Değer</label>
              <input type="number" min="0" step="0.01" required className="field-input" value={form.defaultValue} onChange={e => setForm({ ...form, defaultValue: Number(e.target.value) })} />
            </div>
          </div>
          <div>
            <label className="field-label">Kullanılacağı İşlem</label>
            <select className="field-input bg-white" value={form.applicability} onChange={e => setForm({ ...form, applicability: Number(e.target.value) })}>
              <option value={TaxApplicability.Purchase}>Satın Alma</option>
              <option value={TaxApplicability.Sales}>Satış</option>
              <option value={TaxApplicability.Both}>Her İkisi</option>
            </select>
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={form.isDefault}
              onChange={e => setForm({ ...form, isDefault: e.target.checked })}
            />
            İlgili işlem ekranında otomatik seç
          </label>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              className="rounded border-slate-300 text-brand-600 focus:ring-brand-500/30"
              checked={form.isActive}
              onChange={e => setForm({ ...form, isActive: e.target.checked })}
            />
            Aktif
          </label>
          <ModalFormFooter
            onCancel={close}
            submitLabel={editingId ? 'Güncelle' : 'Kaydet'}
            isSubmitting={createMutation.isPending || updateMutation.isPending}
          />
        </form>
      </Modal>
    </div>
  );
};
