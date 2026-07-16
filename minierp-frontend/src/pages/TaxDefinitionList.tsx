import { useState } from 'react';
import { BadgePercent, Edit, Plus, Trash2 } from 'lucide-react';
import { Modal } from '../components/Modal';
import {
  useCreateTaxDefinition,
  useDeleteTaxDefinition,
  useTaxDefinitions,
  useUpdateTaxDefinition,
} from '../hooks/useTaxDefinitions';
import { getErrorMessage } from '../services/api';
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
      onError: (error: unknown) => alert(getErrorMessage(error)),
    };
    if (editingId) updateMutation.mutate({ id: editingId, data: form }, options);
    else createMutation.mutate(form, options);
  };

  const deactivate = (tax: TaxDefinition) => {
    if (window.confirm(`"${tax.name}" vergi tanımını pasifleştirmek istiyor musunuz?`)) {
      deleteMutation.mutate(tax.id, {
        onError: error => alert(getErrorMessage(error)),
      });
    }
  };

  const applicabilityLabel = (value: TaxApplicability) =>
    value === TaxApplicability.Purchase ? 'Satın Alma'
      : value === TaxApplicability.Sales ? 'Satış' : 'Her İkisi';

  if (isLoading) return <div className="text-xl text-slate-600">Vergiler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Vergiler yüklenirken hata oluştu.</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800 flex items-center gap-2">
          <BadgePercent size={28} /> Vergi Tanımları
        </h1>
        <button onClick={() => setIsOpen(true)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2">
          <Plus size={20} /> Yeni Vergi
        </button>
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4">Ad / Kod</th>
              <th className="p-4">Hesaplama</th>
              <th className="p-4">Varsayılan</th>
              <th className="p-4">Kullanım</th>
              <th className="p-4">Durum</th>
              <th className="p-4 text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {data?.map(tax => (
              <tr key={tax.id} className="hover:bg-slate-50">
                <td className="p-4"><span className="font-medium text-slate-900">{tax.name}</span><span className="block text-xs">{tax.code}</span></td>
                <td className="p-4">{tax.calculationType === TaxCalculationType.Percentage ? 'Yüzde' : 'Sabit Tutar'}</td>
                <td className="p-4">{tax.calculationType === TaxCalculationType.Percentage ? `%${tax.defaultValue}` : `₺${tax.defaultValue}`}{tax.isDefault && <span className="ml-2 text-xs text-blue-600">Otomatik seçilir</span>}</td>
                <td className="p-4">{applicabilityLabel(tax.applicability)}</td>
                <td className="p-4"><span className={`px-2 py-1 rounded text-xs ${tax.isActive ? 'bg-green-50 text-green-700' : 'bg-slate-100 text-slate-500'}`}>{tax.isActive ? 'Aktif' : 'Pasif'}</span></td>
                <td className="p-4 text-right space-x-2">
                  <button onClick={() => edit(tax)} className="text-blue-600"><Edit size={18} /></button>
                  {tax.isActive && <button onClick={() => deactivate(tax)} className="text-red-500"><Trash2 size={18} /></button>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Modal isOpen={isOpen} onClose={close} title={editingId ? 'Vergi Düzenle' : 'Yeni Vergi'}>
        <form onSubmit={submit} className="space-y-4">
          <div className="grid grid-cols-2 gap-3">
            <div><label className="block text-sm mb-1">Vergi Adı</label><input required className="w-full border rounded-lg px-3 py-2" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></div>
            <div><label className="block text-sm mb-1">Kod</label><input required className="w-full border rounded-lg px-3 py-2 uppercase" value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} /></div>
          </div>
          <div className="grid grid-cols-2 gap-3">
            <div><label className="block text-sm mb-1">Hesaplama</label><select className="w-full border rounded-lg px-3 py-2 bg-white" value={form.calculationType} onChange={e => setForm({ ...form, calculationType: Number(e.target.value) })}><option value={TaxCalculationType.Percentage}>Yüzde</option><option value={TaxCalculationType.FixedAmount}>Sabit Tutar</option></select></div>
            <div><label className="block text-sm mb-1">Varsayılan Değer</label><input type="number" min="0" step="0.01" required className="w-full border rounded-lg px-3 py-2" value={form.defaultValue} onChange={e => setForm({ ...form, defaultValue: Number(e.target.value) })} /></div>
          </div>
          <div><label className="block text-sm mb-1">Kullanılacağı İşlem</label><select className="w-full border rounded-lg px-3 py-2 bg-white" value={form.applicability} onChange={e => setForm({ ...form, applicability: Number(e.target.value) })}><option value={TaxApplicability.Purchase}>Satın Alma</option><option value={TaxApplicability.Sales}>Satış</option><option value={TaxApplicability.Both}>Her İkisi</option></select></div>
          <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.isDefault} onChange={e => setForm({ ...form, isDefault: e.target.checked })} />İlgili işlem ekranında otomatik seç</label>
          <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} />Aktif</label>
          <button type="submit" className="w-full bg-blue-600 text-white py-2 rounded-lg">{editingId ? 'Güncelle' : 'Kaydet'}</button>
        </form>
      </Modal>
    </div>
  );
};
