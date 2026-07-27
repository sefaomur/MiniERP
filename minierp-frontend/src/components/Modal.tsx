// src/components/Modal.tsx
import { X } from 'lucide-react';
import type { ReactNode } from 'react';

interface ModalProps {
  isOpen: boolean;
  onClose: () => void;
  title: string;
  children: ReactNode;
  /** Tailwind max-width class; default max-w-md */
  maxWidthClass?: string;
}

export const Modal = ({ isOpen, onClose, title, children, maxWidthClass = 'max-w-md' }: ModalProps) => {
  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 bg-black bg-opacity-50 flex justify-center items-center z-50 transition-opacity p-4">
      <div className={`bg-white rounded-xl shadow-lg w-full ${maxWidthClass} overflow-hidden animate-in fade-in zoom-in duration-200 max-h-[90vh] flex flex-col`}>
        <div className="px-6 py-4 border-b border-slate-200 flex justify-between items-center bg-slate-50 shrink-0">
          <h2 className="text-lg font-bold text-slate-800">{title}</h2>
          <button onClick={onClose} className="text-slate-500 hover:text-slate-800 transition rounded-full p-1 hover:bg-slate-200">
            <X size={20} />
          </button>
        </div>
        <div className="p-6 overflow-y-auto">
          {children}
        </div>
      </div>
    </div>
  );
};
