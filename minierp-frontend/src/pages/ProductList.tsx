// src/pages/ProductList.tsx
import React, { useState } from 'react';
import { useProducts, useDeleteProduct, useCreateProduct, useUpdateProduct } from '../hooks/useProducts';
import { useCategories } from '../hooks/useCategories';
import { useProductAttributes } from '../hooks/useProductAttributes';
import { Plus, Trash2, Edit, ChevronDown, ChevronRight, Layers, ListTree, Package } from 'lucide-react';
import { Modal } from '../components/Modal';
import { PageHeader } from '../components/PageHeader';
import { DataTable } from '../components/DataTable';
import { StatusBadge } from '../components/StatusBadge';
import { ModalFormFooter } from '../components/ModalFormFooter';
import { BomModal } from '../components/BomModal';
import { ProductLotsModal } from '../components/ProductLotsModal';
import { useToast, useConfirm } from '../components/feedback';
import { can } from '../auth/permissions';
import { ProductType, type Product, type ProductAttributeValueDto } from '../types';

const productTypeLabel = (t: ProductType) => {
  switch (t) {
    case ProductType.RawMaterial: return 'Hammadde';
    case ProductType.SemiFinished: return 'Yarı mamül';
    case ProductType.Finished: return 'Mamül';
    case ProductType.Consumable: return 'Sarf';
    default: return '-';
  }
};

const productTypeTone = (t: ProductType): 'amber' | 'violet' | 'emerald' | 'slate' => {
  switch (t) {
    case ProductType.RawMaterial: return 'amber';
    case ProductType.SemiFinished: return 'violet';
    case ProductType.Finished: return 'emerald';
    default: return 'slate';
  }
};

const canHaveBom = (t: ProductType) =>
  t === ProductType.SemiFinished || t === ProductType.Finished;

export const ProductList = () => {
  const toast = useToast();
  const confirm = useConfirm();
  const { data: products, isLoading, isError } = useProducts();
  const { data: categories } = useCategories();
  const { data: availableAttributes } = useProductAttributes();
  const isAdmin = can('productWrite');

  const deleteMutation = useDeleteProduct();
  const createMutation = useCreateProduct();
  const updateMutation = useUpdateProduct();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);

  // Hangi ana ürünlerin alt varyantlarının açık olduğunu tutan state (Accordion)
  const [expandedProductIds, setExpandedProductIds] = useState<Record<string, boolean>>({});

  const [bomProduct, setBomProduct] = useState<Product | null>(null);
  const [lotsProduct, setLotsProduct] = useState<Product | null>(null);

  // Form State’i
  const [formData, setFormData] = useState({
    name: '',
    sku: '',
    categoryId: '',
    productType: ProductType.Finished,
    price: 0,
    criticalStockLevel: 0,
    trackLots: false,
    parentProductId: '' as string | null,
    attributes: [] as ProductAttributeValueDto[]
  });

  // Varyant satırını açıp kapatma fonksiyonu
  const toggleExpand = (id: string) => {
    setExpandedProductIds(prev => ({ ...prev, [id]: !prev[id] }));
  };

  // 🌟 YENİ: Ana ürün seçildiğinde kategorisini otomatik al
  const handleParentChange = (parentId: string) => {
    if (parentId) {
      const parent = products?.find(p => p.id === parentId);
      setFormData({
        ...formData,
        parentProductId: parentId,
        categoryId: parent?.categoryId || '',
        productType: parent?.productType ?? ProductType.Finished,
      });
    } else {
      setFormData({ ...formData, parentProductId: null, categoryId: '' });
    }
  };

  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingId(null);
    setFormData({
      name: '',
      sku: '',
      categoryId: '',
      productType: ProductType.Finished,
      price: 0,
      criticalStockLevel: 0,
      trackLots: false,
      parentProductId: null,
      attributes: [],
    });
  };

  const handleDelete = async (id: string, name: string) => {
    const ok = await confirm({
      title: 'Ürünü sil',
      message: `${name} adlı ürünü silmek istediğinize emin misiniz?`,
      confirmLabel: 'Sil',
      tone: 'danger',
    });
    if (!ok) return;
    deleteMutation.mutate(id, {
      onError: (error) => toast.apiError(error, 'Ürün silinirken bir hata oluştu.'),
    });
  };

  const handleEdit = (product: Product) => {
    setEditingId(product.id);
    setFormData({
      name: product.name,
      sku: product.sku,
      categoryId: product.categoryId,
      productType: product.productType ?? ProductType.Finished,
      price: product.price,
      criticalStockLevel: product.criticalStockLevel,
      trackLots: product.trackLots ?? false,
      parentProductId: product.parentProductId || null,
      attributes: product.attributes || []
    });
    setIsModalOpen(true);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!formData.categoryId) return toast.error("Lütfen bir kategori seçiniz!");

    // 🌟 Otomatik SKU Üretici (Boş bırakıldıysa)
    let finalSku = formData.sku.trim();
    if (!finalSku) {
      finalSku = `PRD-${Math.floor(100000 + Math.random() * 900000)}`; // Örn: PRD-458129
    }

    const cleanedAttributes = formData.attributes.filter(a => a.attributeId !== '' && a.value.trim() !== '');

    const dataToSend = {
      ...formData,
      sku: finalSku, // Otomatik veya girilen SKU
      price: formData.price || 0, // Boşsa 0 kabul et
      parentProductId: formData.parentProductId === "" ? null : formData.parentProductId,
      attributes: cleanedAttributes
    };

    if (editingId) {
      updateMutation.mutate(
        { id: editingId, data: dataToSend },
        {
          onSuccess: () => handleCloseModal(),
          onError: () => toast.error("Güncelleme sırasında bir hata oluştu! Lütfen verileri kontrol edin.")
        }
      );
    } else {
      createMutation.mutate(dataToSend, { onSuccess: () => handleCloseModal() });
    }
  };

  const addAttributeRow = () => {
    setFormData({ ...formData, attributes: [...formData.attributes, { attributeId: '', value: '' }] });
  };

  const removeAttributeRow = (index: number) => {
    const newAttrs = formData.attributes.filter((_, i) => i !== index);
    setFormData({ ...formData, attributes: newAttrs });
  };

  const handleAttributeChange = (index: number, field: 'attributeId' | 'value', val: string) => {
    const newAttrs = [...formData.attributes];
    newAttrs[index][field] = val;
    setFormData({ ...formData, attributes: newAttrs });
  };

  const productActions = (product: Product, parentName?: string) => (
    <div className="flex justify-end gap-1">
      {product.trackLots && (
        <button
          type="button"
          title="Partiler"
          onClick={() => setLotsProduct(product)}
          className="rounded-lg p-1.5 text-amber-600 hover:bg-amber-50"
        >
          <Package size={16} />
        </button>
      )}
      {isAdmin && canHaveBom(product.productType) && (
        <button
          type="button"
          title="Reçete"
          onClick={() => setBomProduct(product)}
          className="rounded-lg p-1.5 text-violet-600 hover:bg-violet-50"
        >
          <ListTree size={16} />
        </button>
      )}
      {isAdmin && (
        <>
          <button
            type="button"
            onClick={() => handleEdit(product)}
            className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
            aria-label="Düzenle"
          >
            <Edit size={16} />
          </button>
          <button
            type="button"
            onClick={() => handleDelete(product.id, parentName ? `${parentName} (Varyant)` : product.name)}
            className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
            aria-label="Sil"
          >
            <Trash2 size={16} />
          </button>
        </>
      )}
    </div>
  );

  return (
    <div className="space-y-6">
      <PageHeader
        title="Stok Yönetimi"
        description="Ürün kartları, varyantlar, reçeteler ve depo bazlı stok bakiyeleri."
        actions={
          isAdmin && (
            <button
              type="button"
              onClick={() => { handleCloseModal(); setIsModalOpen(true); }}
              className="btn-primary"
            >
              <Plus size={18} /> Yeni Ürün Ekle
            </button>
          )
        }
      />

      <DataTable
        isLoading={isLoading}
        isError={isError}
        errorText="Ürünler yüklenirken hata oluştu."
        emptyText="Sistemde kayıtlı ürün yok."
        searchPlaceholder="SKU veya ürün adı ara…"
        rows={products ?? []}
        rowKey={p => p.id}
        isRowExpanded={p => !!expandedProductIds[p.id]}
        renderExpanded={product => {
          const variants = product.variants ?? [];
          if (variants.length === 0) return null;
          return (
            <div className="overflow-hidden rounded-xl border border-slate-200 border-l-4 border-l-brand-500 bg-white">
              <table className="w-full text-left text-xs text-slate-600">
                <thead className="border-b border-slate-200 bg-slate-50 text-slate-700">
                  <tr>
                    <th className="p-3 pl-4 font-semibold">Varyant SKU</th>
                    <th className="p-3 font-semibold">Varyant</th>
                    <th className="p-3 font-semibold">Tür</th>
                    <th className="p-3 font-semibold">Özellikler</th>
                    <th className="p-3 font-semibold">Fiyat</th>
                    <th className="p-3 font-semibold">Stok</th>
                    <th className="p-3 pr-4 text-right font-semibold">İşlemler</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {variants.map(variant => (
                    <tr key={variant.id} className="hover:bg-slate-50/80">
                      <td className="p-3 pl-4 font-mono text-slate-700">{variant.sku}</td>
                      <td className="p-3 font-medium text-slate-900">{variant.name}</td>
                      <td className="p-3">
                        <StatusBadge tone={productTypeTone(variant.productType)}>
                          {productTypeLabel(variant.productType)}
                        </StatusBadge>
                      </td>
                      <td className="p-3">
                        <div className="flex flex-wrap gap-1">
                          {variant.attributes?.map((attr, idx) => (
                            <StatusBadge key={idx} tone="blue">
                              {attr.attributeName}: {attr.value}
                            </StatusBadge>
                          ))}
                        </div>
                      </td>
                      <td className="p-3 font-semibold text-emerald-600">
                        ₺{variant.price.toLocaleString('tr-TR')}
                      </td>
                      <td className="p-3">
                        <span className={variant.currentStock <= variant.criticalStockLevel ? 'font-bold text-rose-500' : ''}>
                          {variant.currentStock}
                        </span>
                      </td>
                      <td className="p-3 pr-4 text-right">{productActions(variant, product.name)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          );
        }}
        columns={[
          {
            id: 'expand',
            header: '',
            className: 'w-10',
            cell: product => {
              const hasVariants = (product.variants?.length ?? 0) > 0;
              if (!hasVariants) return null;
              const open = !!expandedProductIds[product.id];
              return (
                <button
                  type="button"
                  onClick={() => toggleExpand(product.id)}
                  className="rounded-lg p-1 text-slate-500 hover:bg-slate-100 hover:text-slate-800"
                  aria-label={open ? 'Daralt' : 'Genişlet'}
                >
                  {open ? <ChevronDown size={16} /> : <ChevronRight size={16} />}
                </button>
              );
            },
          },
          {
            id: 'sku',
            header: 'SKU',
            searchValue: p => p.sku,
            cell: p => <span className="font-mono text-slate-700">{p.sku || '—'}</span>,
          },
          {
            id: 'name',
            header: 'Ürün Adı',
            searchValue: p => p.name,
            cell: product => {
              const hasVariants = (product.variants?.length ?? 0) > 0;
              return (
                <div className="flex flex-wrap items-center gap-2 font-medium text-slate-900">
                  {product.name}
                  {hasVariants && (
                    <StatusBadge tone="blue">
                      <Layers size={10} className="mr-0.5" /> {product.variants.length} Varyant
                    </StatusBadge>
                  )}
                  {product.trackLots && <StatusBadge tone="amber">Parti</StatusBadge>}
                </div>
              );
            },
          },
          {
            id: 'type',
            header: 'Tür',
            searchValue: p => productTypeLabel(p.productType),
            cell: p => (
              <StatusBadge tone={productTypeTone(p.productType)}>
                {productTypeLabel(p.productType)}
              </StatusBadge>
            ),
          },
          {
            id: 'category',
            header: 'Kategori',
            searchValue: p => p.categoryName,
            cell: p => <StatusBadge>{p.categoryName}</StatusBadge>,
          },
          {
            id: 'price',
            header: 'Fiyat',
            cell: p =>
              (p.variants?.length ?? 0) > 0
                ? <span className="text-slate-500">Varyantlı</span>
                : `₺${p.price.toLocaleString('tr-TR')}`,
          },
          {
            id: 'stock',
            header: 'Stok',
            cell: p => {
              if ((p.variants?.length ?? 0) > 0) {
                const total = p.variants.reduce((acc, v) => acc + v.currentStock, 0);
                return <span className="text-slate-500">Toplam: {total}</span>;
              }
              return (
                <span className={p.currentStock <= p.criticalStockLevel ? 'font-bold text-rose-500' : 'text-slate-700'}>
                  {p.currentStock}
                </span>
              );
            },
          },
          {
            id: 'actions',
            header: 'İşlemler',
            className: 'text-right',
            cell: product => {
              const hasVariants = (product.variants?.length ?? 0) > 0;
              if (hasVariants) {
                return isAdmin ? (
                  <div className="flex justify-end gap-1">
                    <button
                      type="button"
                      onClick={() => handleEdit(product)}
                      className="rounded-lg p-1.5 text-brand-600 hover:bg-brand-50"
                    >
                      <Edit size={16} />
                    </button>
                    <button
                      type="button"
                      onClick={() => handleDelete(product.id, product.name)}
                      className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50"
                    >
                      <Trash2 size={16} />
                    </button>
                  </div>
                ) : null;
              }
              return productActions(product);
            },
          },
        ]}
      />

      {/* ÜRÜN EKLEME / DÜZENLEME MODALI */}
      <Modal isOpen={isModalOpen} onClose={handleCloseModal} title={editingId ? "Ürünü Düzenle" : "Yeni Ürün Ekle"}>
        <form onSubmit={handleSubmit} className="space-y-4">

          {/* 🌟 YENİ: ANA ÜRÜN MÜ VARYANT MI SEÇİM ALANI */}
          {!editingId && (
            <div className="bg-slate-50 p-3 rounded-lg border border-slate-200">
              <label className="field-label text-xs">Ürün</label>
              <select
                className="field-input py-1.5 text-sm"
                value={formData.parentProductId || ""}
                onChange={(e) => handleParentChange(e.target.value)}
              >
                <option value="">-- Yeni Ana Ürün Oluştur (Çatı Ürün) --</option>
                {products?.filter(p => p.parentProductId == null).map(p => (
                  <option key={p.id} value={p.id}>Şunun Altına Varyant Ekle: {p.name}</option>
                ))}
              </select>
            </div>
          )}

          <div>
            <label className="field-label">
              {formData.parentProductId ? "Varyant Tanımı" : "Ürün Adı / Çatı Adı"}
            </label>
            <input
              type="text" required
              className="field-input"
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
            />
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="field-label">Stok Kodu (SKU)</label>
              <input type="text" placeholder="Opsiyonel (Boşsa oto-üretilir)"
                className="field-input"
                value={formData.sku} onChange={(e) => setFormData({ ...formData, sku: e.target.value })}
              />
            </div>
            <div>
              <label className="field-label">Ürün Türü</label>
              <select
                required
                disabled={!!formData.parentProductId}
                className="field-input disabled:bg-slate-100"
                value={formData.productType}
                onChange={(e) => setFormData({ ...formData, productType: parseInt(e.target.value) })}
              >
                <option value={ProductType.RawMaterial}>Hammadde</option>
                <option value={ProductType.SemiFinished}>Yarı mamül</option>
                <option value={ProductType.Finished}>Mamül</option>
                <option value={ProductType.Consumable}>Sarf</option>
              </select>
            </div>
          </div>

          <div>
              <label className="field-label">Kategori</label>
              <select
                required
                disabled={!!formData.parentProductId}
                className="field-input disabled:bg-slate-100 disabled:text-slate-500"
                value={formData.categoryId}
                onChange={(e) => setFormData({ ...formData, categoryId: e.target.value })}
              >
                <option value="">Kategori Seçin...</option>
                {categories?.map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </select>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="field-label">Fiyat (₺)</label>
              <input type="number" step="0.01" min="0" required className="field-input"
                value={formData.price} onChange={(e) => setFormData({ ...formData, price: parseFloat(e.target.value) })} />
            </div>
            <div>
              <label className="field-label">Kritik Stok Seviyesi</label>
              <input type="number" min="0" required className="field-input"
                value={formData.criticalStockLevel} onChange={(e) => setFormData({ ...formData, criticalStockLevel: parseInt(e.target.value) })} />
            </div>
          </div>

          <label className="flex items-start gap-3 p-3 rounded-lg border border-slate-200 bg-slate-50 cursor-pointer">
            <input
              type="checkbox"
              className="mt-1 rounded border-slate-300"
              checked={formData.trackLots}
              onChange={e => setFormData({ ...formData, trackLots: e.target.checked })}
            />
            <span>
              <span className="block text-sm font-medium text-slate-800">Parti (lot) takibi</span>
              <span className="block text-xs text-slate-500 mt-0.5">
                Açıkken satın alma onayında parti no zorunlu; satış/üretim çıkışında FEFO (en yakın SKT önce) uygulanır.
                Mevcut stok varken açılırsa ACILIS partisi oluşturulur.
              </span>
            </span>
          </label>

          {/* DİNAMİK ÖZELLİKLER BÖLÜMÜ (Özellikle Varyantlar için çok kritik) */}
          <div className="border-t border-slate-200 pt-4 mt-6">
            <div className="flex justify-between items-center mb-3">
              <label className="block text-sm font-bold text-slate-700">Ürün Seçenek Değerleri (Renk, Hafıza vb.)</label>
              <button type="button" onClick={addAttributeRow} className="text-xs bg-blue-50 text-blue-600 hover:bg-blue-100 font-semibold px-2 py-1 rounded transition">
                + Seçenek Ekle
              </button>
            </div>

            <div className="space-y-2 max-h-40 overflow-y-auto pr-1">
              {formData.attributes.map((attr, index) => (
                <div key={index} className="flex gap-2">
                  <select
                    required
                    className="field-input flex-1 py-1 text-sm"
                    value={attr.attributeId}
                    onChange={(e) => handleAttributeChange(index, 'attributeId', e.target.value)}
                  >
                    <option value="">Özellik Seç...</option>
                    {availableAttributes?.map(a => <option key={a.id} value={a.id}>{a.name}</option>)}
                  </select>
                  <input
                    type="text" required placeholder="Değer"
                    className="field-input flex-1 py-1 text-sm"
                    value={attr.value} onChange={(e) => handleAttributeChange(index, 'value', e.target.value)}
                  />
                  <button type="button" onClick={() => removeAttributeRow(index)} className="rounded-lg p-1.5 text-rose-500 hover:bg-rose-50 transition">
                    <Trash2 size={16} />
                  </button>
                </div>
              ))}
            </div>
          </div>

          <ModalFormFooter
            onCancel={handleCloseModal}
            submitLabel={editingId ? 'Güncelle' : 'Kaydet'}
            isSubmitting={createMutation.isPending || updateMutation.isPending}
          />
        </form>
      </Modal>

      <BomModal product={bomProduct} onClose={() => setBomProduct(null)} />
      <ProductLotsModal product={lotsProduct} onClose={() => setLotsProduct(null)} />
    </div>
  );
};