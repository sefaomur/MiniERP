import type { Product } from '../types';

interface ProductInfoCardProps {
  product: Product;
  mainProduct?: Product | null;
}

export const ProductInfoCard = ({ product, mainProduct }: ProductInfoCardProps) => {
  const attributes = product.attributes?.length
    ? product.attributes.map(a => `${a.attributeName}: ${a.value}`).join(', ')
    : null;

  return (
    <div className="bg-sky-50 border border-sky-100 rounded-lg p-3 text-sm grid grid-cols-2 gap-2">
      <div>
        <span className="text-sky-600 text-xs font-semibold uppercase">Ürün Adı</span>
        <p className="font-medium text-slate-800">{product.name}</p>
      </div>
      <div>
        <span className="text-sky-600 text-xs font-semibold uppercase">SKU</span>
        <p className="text-slate-700">{product.sku || '—'}</p>
      </div>
      <div>
        <span className="text-sky-600 text-xs font-semibold uppercase">Mevcut Stok</span>
        <p className="font-bold text-slate-800">{product.currentStock} Adet</p>
      </div>
      <div>
        <span className="text-sky-600 text-xs font-semibold uppercase">Liste Fiyatı</span>
        <p className="text-slate-700">₺{product.price.toLocaleString('tr-TR', { minimumFractionDigits: 2 })}</p>
      </div>
      {mainProduct && mainProduct.id !== product.id && (
        <div className="col-span-2">
          <span className="text-sky-600 text-xs font-semibold uppercase">Ana Ürün</span>
          <p className="text-slate-700">{mainProduct.name}</p>
        </div>
      )}
      {attributes && (
        <div className="col-span-2">
          <span className="text-sky-600 text-xs font-semibold uppercase">Varyant</span>
          <p className="text-slate-700">{attributes}</p>
        </div>
      )}
    </div>
  );
};
