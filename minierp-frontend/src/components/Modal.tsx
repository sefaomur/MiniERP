// src/components/Modal.tsx
import { X } from 'lucide-react';
import type { ReactNode } from 'react';

// TypeScript ile bu bileşenin dışarıdan hangi özellikleri (props) alacağını tanımlıyoruz
interface ModalProps {
  isOpen: boolean;
  onClose: () => void;
  title: string;
  children: ReactNode; // Modalın içine koyacağımız her şey (Form vb.)
}

export const Modal = ({ isOpen, onClose, title, children }: ModalProps) => {
  // Eğer isOpen 'false' ise ekrana hiçbir şey çizme
  if (!isOpen) return null;

  return (
    // Arka planı karartan (overlay) kısım
    <div className="fixed inset-0 bg-black bg-opacity-50 flex justify-center items-center z-50 transition-opacity">
      
      {/* Beyaz açılır pencerenin kendisi */}
      <div className="bg-white rounded-xl shadow-lg w-full max-w-md overflow-hidden animate-in fade-in zoom-in duration-200">
        
        {/* Modal Başlığı ve Kapatma Butonu */}
        <div className="px-6 py-4 border-b border-slate-200 flex justify-between items-center bg-slate-50">
          <h2 className="text-lg font-bold text-slate-800">{title}</h2>
          <button onClick={onClose} className="text-slate-500 hover:text-slate-800 transition rounded-full p-1 hover:bg-slate-200">
            <X size={20} />
          </button>
        </div>
        
        {/* Modal İçeriği (Form buraya gelecek) */}
        <div className="p-6">
          {children}
        </div>

      </div>
    </div>
  );
};