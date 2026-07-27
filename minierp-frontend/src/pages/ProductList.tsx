// src/pages/ProductList.tsx
import React, { useState } from 'react';
import { useProducts, useDeleteProduct, useCreateProduct, useUpdateProduct } from '../hooks/useProducts';
import { useCategories } from '../hooks/useCategories';
import { useProductAttributes } from '../hooks/useProductAttributes';
import { Plus, Trash2, Edit, ChevronDown, ChevronRight, Layers, ListTree, Package } from 'lucide-react';
import { Modal } from '../components/Modal';
import { BomModal } from '../components/BomModal';
import { ProductLotsModal } from '../components/ProductLotsModal';
import { getErrorMessage } from '../services/api';
import { Roles, getStoredUser } from '../auth/roles';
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

const productTypeBadge = (t: ProductType) => {
  const map: Record<ProductType, string> = {
    [ProductType.RawMaterial]: 'bg-orange-50 text-orange-700',
    [ProductType.SemiFinished]: 'bg-violet-50 text-violet-700',
    [ProductType.Finished]: 'bg-emerald-50 text-emerald-700',
    [ProductType.Consumable]: 'bg-slate-100 text-slate-600',
  };
  return map[t] ?? 'bg-slate-100 text-slate-600';
};

const canHaveBom = (t: ProductType) =>
  t === ProductType.SemiFinished || t === ProductType.Finished;

export const ProductList = () => {
  const { data: products, isLoading, isError } = useProducts();
  const { data: categories } = useCategories();
  const { data: availableAttributes } = useProductAttributes();
  const isAdmin = getStoredUser()?.role === Roles.Admin;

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

  const handleDelete = (id: string, name: string) => {
    if (window.confirm(`${name} adlı ürünü silmek istediğinize emin misiniz?`)) {
      deleteMutation.mutate(id, {
        onError: (error) => alert(getErrorMessage(error, 'Ürün silinirken bir hata oluştu.')),
      });
    }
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
    if (!formData.categoryId) return alert("Lütfen bir kategori seçiniz!");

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
          onError: () => alert("Güncelleme sırasında bir hata oluştu! Lütfen verileri kontrol edin.")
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

  if (isLoading) return <div className="text-xl text-slate-600">Ürünler yükleniyor...</div>;
  if (isError) return <div className="text-xl text-red-500">Ürünler yüklenirken hata oluştu!</div>;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <h1 className="text-3xl font-bold text-slate-800">Stok Yönetimi</h1>
        {isAdmin && (
          <button
            onClick={() => { handleCloseModal(); setIsModalOpen(true); }}
            className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition shadow-sm"
          >
            <Plus size={20} /> Yeni Ürün Ekle
          </button>
        )}
      </div>

      <div className="bg-white shadow-sm rounded-xl border border-slate-200 overflow-hidden">
        <table className="w-full text-left text-sm text-slate-600">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-800">
            <tr>
              <th className="p-4 w-10"></th> {/* Açma/Kapama oku için */}
              <th className="p-4 font-semibold">SKU</th>
              <th className="p-4 font-semibold">Ürün Adı</th>
              <th className="p-4 font-semibold">Tür</th>
              <th className="p-4 font-semibold">Kategori</th>
              <th className="p-4 font-semibold">Fiyat</th>
              <th className="p-4 font-semibold">Mevcut Stok</th>
              <th className="p-4 font-semibold text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {products?.length === 0 ? (
              <tr><td colSpan={8} className="p-8 text-center text-slate-500">Sistemde kayıtlı ürün yok.</td></tr>
            ) : (
              products?.map((product) => {
                const isExpanded = !!expandedProductIds[product.id];
                const hasVariants = product.variants && product.variants.length > 0;

                return (
                  <React.Fragment key={product.id}>
                    {/* ANA ÜRÜN SATIRI */}
                    <tr className="hover:bg-slate-50 transition font-medium text-slate-900">
                      <td className="p-4 text-center align-middle">
                        {hasVariants && (
                          <button onClick={() => toggleExpand(product.id)} className="text-slate-500 hover:text-slate-800 transition">
                            {isExpanded ? <ChevronDown size={18} /> : <ChevronRight size={18} />}
                          </button>
                        )}
                      </td>
                      <td className="p-4 align-middle">{product.sku || '-'}</td>
                      <td className="p-4 align-middle">
                        <div className="flex items-center gap-2 flex-wrap">
                          {product.name}
                          {hasVariants && (
                            <span className="bg-blue-50 text-blue-600 text-[10px] font-bold px-1.5 py-0.5 rounded-full flex items-center gap-0.5">
                              <Layers size={10} /> {product.variants.length} Varyant
                            </span>
                          )}
                          {product.trackLots && (
                            <span className="bg-amber-50 text-amber-700 text-[10px] font-bold px-1.5 py-0.5 rounded-full">
                              Parti
                            </span>
                          )}
                        </div>
                      </td>
                      <td className="p-4 align-middle">
                        <span className={`px-2 py-1 rounded-md text-xs font-semibold ${productTypeBadge(product.productType)}`}>
                          {productTypeLabel(product.productType)}
                        </span>
                      </td>
                      <td className="p-4 align-middle"><span className="bg-slate-100 text-slate-700 px-2 py-1 rounded-md text-xs">{product.categoryName}</span></td>
                      <td className="p-4 align-middle text-slate-600">
                        {hasVariants ? "Varyantlı Fiyat" : `₺${product.price.toLocaleString('tr-TR')}`}
                      </td>
                      <td className="p-4 align-middle">
                        {hasVariants ? (
                          <span className="text-slate-500 font-normal">Toplam: {product.variants.reduce((acc, v) => acc + v.currentStock, 0)}</span>
                        ) : (
                          <span className={product.currentStock <= product.criticalStockLevel ? 'text-red-500 font-bold' : 'text-slate-700'}>
                            {product.currentStock}
                          </span>
                        )}
                      </td>
                      <td className="p-4 align-middle">
                        <div className="flex justify-end gap-2">
                          {!hasVariants && product.trackLots && (
                            <button
                              title="Partiler"
                              onClick={() => setLotsProduct(product)}
                              className="p-2 text-amber-600 hover:bg-amber-50 rounded-lg transition"
                            >
                              <Package size={18} />
                            </button>
                          )}
                          {!hasVariants && isAdmin && canHaveBom(product.productType) && (
                            <button
                              title="Reçete"
                              onClick={() => setBomProduct(product)}
                              className="p-2 text-violet-600 hover:bg-violet-50 rounded-lg transition"
                            >
                              <ListTree size={18} />
                            </button>
                          )}
                          {isAdmin && (
                            <>
                              <button onClick={() => handleEdit(product)} className="p-2 text-blue-600 hover:bg-blue-50 rounded-lg transition"><Edit size={18} /></button>
                              <button onClick={() => handleDelete(product.id, product.name)} className="p-2 text-red-600 hover:bg-red-50 rounded-lg transition"><Trash2 size={18} /></button>
                            </>
                          )}
                        </div>
                      </td>
                    </tr>

                    {/* 🌟 YENİ: AŞAĞI DOĞRU GENİŞLEYEN ALT VARYANTLAR LİSTESİ */}
                    {hasVariants && isExpanded && (
                      <tr>
                        <td colSpan={8} className="bg-slate-50/50 p-4 border-l-4 border-blue-500">
                          <div className="overflow-hidden rounded-lg border border-slate-200 bg-white shadow-inner">
                            <table className="w-full text-left text-xs text-slate-600">
                              <thead className="bg-slate-100 text-slate-700 font-bold border-b border-slate-200">
                                <tr>
                                  <th className="p-3 pl-6">Varyant SKU</th>
                                  <th className="p-3">Varyant</th>
                                  <th className="p-3">Tür</th>
                                  <th className="p-3">Seçenek Özellikleri</th>
                                  <th className="p-3">Fiyat</th>
                                  <th className="p-3">Mevcut Stok</th>
                                  <th className="p-3 text-right pr-6">İşlemler</th>
                                </tr>
                              </thead>
                              <tbody className="divide-y divide-slate-100">
                                {product.variants.map((variant) => (
                                  <tr key={variant.id} className="hover:bg-slate-50/80 transition">
                                    <td className="p-3 pl-6 font-mono font-medium text-slate-700">{variant.sku}</td>
                                    <td className="p-3 font-medium text-slate-900">{variant.name}</td>
                                    <td className="p-3">
                                      <span className={`px-2 py-0.5 rounded text-[10px] font-semibold ${productTypeBadge(variant.productType)}`}>
                                        {productTypeLabel(variant.productType)}
                                      </span>
                                    </td>
                                    <td className="p-3">
                                      <div className="flex gap-1 flex-wrap">
                                        {variant.attributes?.map((attr, idx) => (
                                          <span key={idx} className="bg-blue-50 text-blue-700 border border-blue-100 px-2 py-0.5 rounded text-[10px] font-semibold">
                                            {attr.attributeName}: {attr.value}
                                          </span>
                                        ))}
                                      </div>
                                    </td>
                                    <td className="p-3 font-semibold text-green-600">₺{variant.price.toLocaleString('tr-TR')}</td>
                                    <td className="p-3">
                                      <span className={variant.currentStock <= variant.criticalStockLevel ? 'text-red-500 font-bold' : 'text-slate-600'}>
                                        {variant.currentStock}
                                      </span>
                                    </td>
                                    <td className="p-3 text-right pr-6 space-x-1">
                                      {variant.trackLots && (
                                        <button title="Partiler" onClick={() => setLotsProduct(variant)} className="p-1 text-amber-600 hover:bg-amber-50 rounded transition"><Package size={14} /></button>
                                      )}
                                      {isAdmin && canHaveBom(variant.productType) && (
                                        <button title="Reçete" onClick={() => setBomProduct(variant)} className="p-1 text-violet-600 hover:bg-violet-50 rounded transition"><ListTree size={14} /></button>
                                      )}
                                      {isAdmin && (
                                        <>
                                          <button onClick={() => handleEdit(variant)} className="p-1 text-blue-600 hover:bg-blue-50 rounded transition"><Edit size={14} /></button>
                                          <button onClick={() => handleDelete(variant.id, `${product.name} (Varyant)`)} className="p-1 text-red-600 hover:bg-red-50 rounded transition"><Trash2 size={14} /></button>
                                        </>
                                      )}
                                    </td>
                                  </tr>
                                ))}
                              </tbody>
                            </table>
                          </div>
                        </td>
                      </tr>
                    )}
                  </React.Fragment>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      {/* ÜRÜN EKLEME / DÜZENLEME MODALI */}
      <Modal isOpen={isModalOpen} onClose={handleCloseModal} title={editingId ? "Ürünü Düzenle" : "Yeni Ürün Ekle"}>
        <form onSubmit={handleSubmit} className="space-y-4">

          {/* 🌟 YENİ: ANA ÜRÜN MÜ VARYANT MI SEÇİM ALANI */}
          {!editingId && (
            <div className="bg-slate-50 p-3 rounded-lg border border-slate-200">
              <label className="block text-xs font-bold text-slate-700 mb-1">Ürün</label>
              <select
                className="w-full border border-slate-300 rounded-lg px-3 py-1.5 text-sm bg-white"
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
            <label className="block text-sm font-medium text-slate-700 mb-1">
              {formData.parentProductId ? "Varyant Tanımı" : "Ürün Adı / Çatı Adı"}
            </label>
            <input
              type="text" required
              className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
            />
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Stok Kodu (SKU)</label>
              <input type="text" placeholder="Opsiyonel (Boşsa oto-üretilir)"
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.sku} onChange={(e) => setFormData({ ...formData, sku: e.target.value })}
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Ürün Türü</label>
              <select
                required
                disabled={!!formData.parentProductId}
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500 bg-white disabled:bg-slate-100"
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
              <label className="block text-sm font-medium text-slate-700 mb-1">Kategori</label>
              <select
                required
                disabled={!!formData.parentProductId}
                className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500 bg-white disabled:bg-slate-100 disabled:text-slate-500"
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
              <label className="block text-sm font-medium text-slate-700 mb-1">Fiyat (₺)</label>
              <input type="number" step="0.01" min="0" required className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
                value={formData.price} onChange={(e) => setFormData({ ...formData, price: parseFloat(e.target.value) })} />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Kritik Stok Seviyesi</label>
              <input type="number" min="0" required className="w-full border border-slate-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500"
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
                    className="flex-1 border border-slate-300 rounded-lg px-2 py-1 text-sm bg-white"
                    value={attr.attributeId}
                    onChange={(e) => handleAttributeChange(index, 'attributeId', e.target.value)}
                  >
                    <option value="">Özellik Seç...</option>
                    {availableAttributes?.map(a => <option key={a.id} value={a.id}>{a.name}</option>)}
                  </select>
                  <input
                    type="text" required placeholder="Değer"
                    className="flex-1 border border-slate-300 rounded-lg px-2 py-1 text-sm"
                    value={attr.value} onChange={(e) => handleAttributeChange(index, 'value', e.target.value)}
                  />
                  <button type="button" onClick={() => removeAttributeRow(index)} className="text-red-500 hover:bg-red-50 p-2 rounded-lg transition">
                    <Trash2 size={16} />
                  </button>
                </div>
              ))}
            </div>
          </div>

          <div className="pt-4 flex justify-end space-x-3 border-t border-slate-100 mt-6">
            <button type="button" onClick={handleCloseModal} className="px-4 py-2 text-slate-600 hover:bg-slate-100 rounded-lg transition">İptal</button>
            <button type="submit" disabled={createMutation.isPending || updateMutation.isPending} className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-2 rounded-lg transition disabled:opacity-50">
              {editingId ? 'Güncelle' : 'Kaydet'}
            </button>
          </div>
        </form>
      </Modal>

      <BomModal product={bomProduct} onClose={() => setBomProduct(null)} />
      <ProductLotsModal product={lotsProduct} onClose={() => setLotsProduct(null)} />
    </div>
  );
};