// src/pages/CustomerList.tsx
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useProducts } from '../hooks/useProducts'; // 🌟 Ürünleri listelemek için
import { useCustomerPrices, useCreateCustomerPrice, useDeleteCustomerPrice } from '../hooks/useCustomerPrices'; // 🌟 Özel fiyatlar için
import { Plus, Trash2, Edit, Building2, User, Tag, Eye } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { useToast, useConfirm } from '../components/feedback';
import { can } from '../auth/permissions';
import type { Customer } from '../types';
import { useCustomers, useCreateCustomer, useDeleteCustomer, useUpdateCustomer } from '../hooks/useCustomers'; // useUpdateCustomer eklendi

export const CustomerList = () => {
  const navigate = useNavigate();
  const toast = useToast();
  const confirm = useConfirm();
  const canWrite = can('customerWrite');
  const canDelete = can('customerDelete');
  const canManagePrices = can('salesOps');

  const updateMutation = useUpdateCustomer(); // 🌟 YENİ

  // Hangi müşteriyi düzenlediğimizi tutan state
  const [editingId, setEditingId] = useState<string | null>(null); // 🌟 YENİ

  const emptyForm = {
    name: '',
    taxNumber: '',
    phone: '',
    email: '',
    address: '',
    city: '',
    defaultPaymentTermDays: '' as string | number,
    creditLimit: '' as string | number,
    type: 1,
  };

  // Modalı kapatıp formu sıfırlayan yardımcı fonksiyon
  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingId(null);
    setFormData(emptyForm);
  };

  // 🌟 YENİ: Düzenle butonuna tıklandığında çalışacak fonksiyon
  const handleEdit = (customer: Customer) => {
    setEditingId(customer.id);
    setFormData({
      name: customer.name,
      taxNumber: customer.taxNumber || '',
      phone: customer.phone || '',
      email: customer.email || '',
      address: customer.address || '',
      city: customer.city || '',
      defaultPaymentTermDays: customer.defaultPaymentTermDays ?? '',
      creditLimit: customer.creditLimit ?? '',
      type: customer.type,
    });
    setIsModalOpen(true);
  };

  // Veri Çekme İşlemleri
  const { data: customers, isLoading, isError } = useCustomers();
  const { data: products } = useProducts();
  const { data: allPrices } = useCustomerPrices();

  // Mutasyon İşlemleri (Ekle/Sil)
  const deleteMutation = useDeleteCustomer();
  const createMutation = useCreateCustomer();
  const createPriceMutation = useCreateCustomerPrice();
  const deletePriceMutation = useDeleteCustomerPrice();

  // Modal ve Form Stateleri
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [formData, setFormData] = useState(emptyForm);

  // 🌟 ÖZEL FİYAT STATELERİ
  const [isPriceModalOpen, setIsPriceModalOpen] = useState(false);
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [priceFormData, setPriceFormData] = useState({ mainProductId: '', productId: '', specialPrice: 0 });

  const selectedMainProduct = products?.find(p => p.id === priceFormData.mainProductId);
  const hasVariants = !!selectedMainProduct?.variants?.length;

  // 🌟 O an seçili olan müşterinin özel fiyatlarını filtrele
  const currentCustomerPrices = allPrices?.filter(p => p.customerId === selectedCustomer?.id) || [];

  const handleDelete = async (id: string, name: string) => {
    const ok = await confirm({
      title: 'Cariyi sil',
      message: `${name} adlı cariyi silmek istediğinize emin misiniz?`,
      confirmLabel: 'Sil',
      tone: 'danger',
    });
    if (!ok) return;
    deleteMutation.mutate(id, { onError: err => toast.apiError(err) });
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const onError = (err: unknown) => toast.apiError(err);
    const payload = {
      name: formData.name,
      taxNumber: formData.taxNumber || null,
      phone: formData.phone || null,
      email: formData.email || null,
      address: formData.address || null,
      city: formData.city || null,
      defaultPaymentTermDays:
        formData.defaultPaymentTermDays === ''
          ? null
          : Number(formData.defaultPaymentTermDays),
      creditLimit:
        formData.creditLimit === '' ? null : Number(formData.creditLimit),
      type: formData.type,
    };

    if (editingId) {
      updateMutation.mutate(
        { id: editingId, data: payload },
        { onSuccess: () => handleCloseModal(), onError }
      );
    } else {
      createMutation.mutate(payload, {
        onSuccess: () => handleCloseModal(),
        onError,
      });
    }
  };

  // 🌟 ÖZEL FİYAT EKLEME FONKSİYONU
  const handleAddPrice = (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCustomer) return;

    const finalProductId = hasVariants ? priceFormData.productId : priceFormData.mainProductId;
    if (!finalProductId) return toast.error('Lütfen ürün veya varyant seçiniz!');

    createPriceMutation.mutate(
      { customerId: selectedCustomer.id, productId: finalProductId, specialPrice: priceFormData.specialPrice },
      { onSuccess: () => setPriceFormData({ mainProductId: '', productId: '', specialPrice: 0 }) }
    );
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Cari Yönetimi"
        description="Müşteri ve tedarikçi kartları ile müşteriye özel fiyat tanımları."
        actions={
          canWrite ? (
            <button type="button" onClick={() => setIsModalOpen(true)} className="btn-primary">
              <Plus size={18} /> Yeni Cari Ekle
            </button>
          ) : undefined
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Cariler yüklenirken hata oluştu."
        emptyText="Sistemde kayıtlı cari bulunmuyor."
        searchPlaceholder="Cari ara…"
        rows={customers ?? []}
        rowKey={c => c.id}
        columns={[
          {
            id: 'type',
            header: 'Tip',
            cell: c =>
              c.type === 1 ? (
                <StatusBadge tone="blue">
                  <span className="flex items-center gap-1"><User size={14} /> Müşteri</span>
                </StatusBadge>
              ) : c.type === 3 ? (
                <StatusBadge tone="violet">
                  <span className="flex items-center gap-1"><Building2 size={14} /> Her ikisi</span>
                </StatusBadge>
              ) : (
                <StatusBadge tone="violet">
                  <span className="flex items-center gap-1"><Building2 size={14} /> Tedarikçi</span>
                </StatusBadge>
              ),
          },
          {
            id: 'name',
            header: 'Cari Adı / Ünvan',
            searchValue: c => c.name,
            cell: c => <span className="font-medium text-slate-900">{c.name}</span>,
          },
          {
            id: 'city',
            header: 'Şehir',
            searchValue: c => c.city,
            cell: c => c.city || '-',
          },
          {
            id: 'phone',
            header: 'Telefon',
            searchValue: c => c.phone,
            cell: c => c.phone || '-',
          },
          {
            id: 'terms',
            header: 'Vade / Limit',
            cell: c => (
              <span className="text-xs text-slate-600">
                {c.defaultPaymentTermDays != null ? `${c.defaultPaymentTermDays} gün` : '—'}
                {' · '}
                {c.creditLimit != null
                  ? `₺${c.creditLimit.toLocaleString('tr-TR')}`
                  : 'limitsiz'}
              </span>
            ),
          },
          {
            id: 'email',
            header: 'E-Posta',
            searchValue: c => c.email,
            cell: c => c.email || '-',
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: c => (
              <div className="flex justify-end gap-1">
                <button
                  type="button"
                  onClick={() => navigate(`/customers/${c.id}`)}
                  title="Cari detayı"
                  className="rounded-lg p-1.5 text-slate-600 hover:bg-slate-100"
                  aria-label="Cari detayı"
                >
                  <Eye size={16} />
                </button>
                {canManagePrices && (
                  <button
                    type="button"
                    onClick={() => { setSelectedCustomer(c); setIsPriceModalOpen(true); }}
                    title="Özel Fiyatlar"
                    className="rounded-lg p-1.5 text-emerald-600 hover:bg-emerald-50"
                    aria-label="Özel Fiyatlar"
                  >
                    <Tag size={16} />
                  </button>
                )}
                {canWrite && (
                  <button
                    type="button"
                    onClick={() => handleEdit(c)}
                    className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                    aria-label="Düzenle"
                  >
                    <Edit size={16} />
                  </button>
                )}
                {canDelete && (
                  <button
                    type="button"
                    onClick={() => handleDelete(c.id, c.name)}
                    className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                    aria-label="Sil"
                  >
                    <Trash2 size={16} />
                  </button>
                )}
              </div>
            ),
          },
        ]}
      />

      {/* Mevcut Cari Ekleme Modalı (Aynı Bırakıyoruz) */}
      <Modal
        isOpen={isModalOpen}
        onClose={handleCloseModal}
        title={editingId ? "Cariyi Düzenle" : "Yeni Cari Ekle"}
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          {/* (Cari Formu Kodu Kısaltıldı, Yapı Aynı) */}
          <div>
            <label className="field-label">Cari Tipi</label>
            <div className="flex flex-wrap gap-4">
              <label className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
                <input type="radio" checked={formData.type === 1} onChange={() => setFormData({ ...formData, type: 1 })} /> Müşteri
              </label>
              <label className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
                <input type="radio" checked={formData.type === 2} onChange={() => setFormData({ ...formData, type: 2 })} /> Tedarikçi
              </label>
              <label className="flex items-center gap-2 cursor-pointer text-sm text-slate-700">
                <input type="radio" checked={formData.type === 3} onChange={() => setFormData({ ...formData, type: 3 })} /> Her ikisi
              </label>
            </div>
          </div>
          <div>
            <label className="field-label">Cari Adı / Ünvan</label>
            <input type="text" required className="field-input" value={formData.name} onChange={(e) => setFormData({ ...formData, name: e.target.value })} />
          </div>
          <div>
            <label className="field-label">Vergi No</label>
            <input type="text" className="field-input" value={formData.taxNumber} onChange={(e) => setFormData({ ...formData, taxNumber: e.target.value })} />
          </div>
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="field-label">Telefon</label>
              <input type="text" className="field-input" value={formData.phone} onChange={(e) => setFormData({ ...formData, phone: e.target.value })} />
            </div>
            <div>
              <label className="field-label">E-Posta</label>
              <input type="email" className="field-input" value={formData.email} onChange={(e) => setFormData({ ...formData, email: e.target.value })} />
            </div>
          </div>
          <div>
            <label className="field-label">Adres</label>
            <textarea
              className="field-input"
              rows={2}
              value={formData.address}
              onChange={e => setFormData({ ...formData, address: e.target.value })}
            />
          </div>
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="field-label">Şehir</label>
              <input
                type="text"
                className="field-input"
                value={formData.city}
                onChange={e => setFormData({ ...formData, city: e.target.value })}
              />
            </div>
            <div>
              <label className="field-label">Varsayılan vade (gün)</label>
              <input
                type="number"
                min={0}
                max={3650}
                className="field-input"
                placeholder="Örn. 30"
                value={formData.defaultPaymentTermDays}
                onChange={e => setFormData({ ...formData, defaultPaymentTermDays: e.target.value })}
              />
            </div>
          </div>
          <div>
            <label className="field-label">Risk / kredi limiti (₺)</label>
            <input
              type="number"
              min={0}
              step="0.01"
              className="field-input"
              placeholder="Boş = limitsiz"
              value={formData.creditLimit}
              onChange={e => setFormData({ ...formData, creditLimit: e.target.value })}
            />
          </div>
          <ModalFormFooter
            onCancel={handleCloseModal}
            submitLabel={editingId ? 'Güncelle' : 'Kaydet'}
            isSubmitting={createMutation.isPending || updateMutation.isPending}
          />
        </form>
      </Modal>

      {/* 🌟 YENİ: ÖZEL FİYAT YÖNETİMİ MODALI */}
      <Modal
        isOpen={isPriceModalOpen}
        onClose={() => { setIsPriceModalOpen(false); setSelectedCustomer(null); setPriceFormData({ mainProductId: '', productId: '', specialPrice: 0 }); }}
        title={`${selectedCustomer?.name} - Özel Fiyatlar`}
      >
        <div className="space-y-6">
          {/* Fiyat Ekleme Formu */}
          <form onSubmit={handleAddPrice} className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200">
            <div>
              <label className="field-label">Ürün Seçin</label>
              <select
                required
                className="field-input bg-white"
                value={priceFormData.mainProductId}
                onChange={(e) => setPriceFormData({ ...priceFormData, mainProductId: e.target.value, productId: '' })}
              >
                <option value="">-- Ürün Seç --</option>
                {products?.map(p => (
                  <option key={p.id} value={p.id}>
                    {p.name}{p.variants?.length ? ` (${p.variants.length} varyant)` : ''} — Liste: ₺{p.price.toLocaleString('tr-TR')}
                  </option>
                ))}
              </select>
            </div>

            {hasVariants && (
              <div>
                <label className="field-label text-brand-700">Varyant Seçin</label>
                <select
                  required
                  className="field-input border-brand-300 bg-white"
                  value={priceFormData.productId}
                  onChange={(e) => setPriceFormData({ ...priceFormData, productId: e.target.value })}
                >
                  <option value="">-- Varyant Seç --</option>
                  {selectedMainProduct?.variants.map(v => {
                    const label = v.attributes.map(a => `${a.attributeName}: ${a.value}`).join(', ');
                    return (
                      <option key={v.id} value={v.id}>
                        {v.name}{label ? ` (${label})` : ''} — ₺{v.price.toLocaleString('tr-TR')}
                      </option>
                    );
                  })}
                </select>
              </div>
            )}

            <div className="flex gap-2 items-end">
              <div className="flex-1">
                <label className="field-label">Özel Fiyat (₺)</label>
                <input
                  type="number" step="0.01" required min="0.1"
                  className="field-input"
                  value={priceFormData.specialPrice}
                  onChange={(e) => setPriceFormData({ ...priceFormData, specialPrice: parseFloat(e.target.value) })}
                />
              </div>
              <button
                type="submit"
                disabled={createPriceMutation.isPending}
                className="btn-primary"
              >
                Ekle
              </button>
            </div>
          </form>

          {/* Mevcut Özel Fiyatların Listesi */}
          <div>
            <h3 className="text-sm font-bold text-slate-800 mb-3 border-b pb-2">Tanımlı Fiyatlar</h3>
            <div className="max-h-60 overflow-y-auto pr-1 space-y-2">
              {currentCustomerPrices.length === 0 ? (
                <p className="text-sm text-slate-500 italic text-center py-4">Bu müşteriye özel bir fiyat tanımlanmamış.</p>
              ) : (
                currentCustomerPrices.map(price => (
                  <div key={price.id} className="flex justify-between items-center bg-white border border-slate-200 p-3 rounded-lg shadow-sm">
                    <div>
                      <p className="font-semibold text-slate-800 text-sm">{price.productName}</p>
                      <p className="text-xs text-slate-500">Müşteriye Özel:</p>
                    </div>
                    <div className="flex items-center gap-3">
                      <span className="font-bold text-emerald-600">₺{price.specialPrice.toLocaleString('tr-TR')}</span>
                      <button
                        onClick={() => deletePriceMutation.mutate(price.id)}
                        className="text-rose-500 hover:bg-rose-50 p-1.5 rounded-lg transition"
                      >
                        <Trash2 size={16} />
                      </button>
                    </div>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      </Modal>
    </div>
  );
};
