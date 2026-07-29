import type { ReactNode } from 'react';

type ModalFormFooterProps = {
  onCancel: () => void;
  submitLabel?: string;
  cancelLabel?: string;
  isSubmitting?: boolean;
  /** Varsayılan primary; silme formlarında danger */
  submitTone?: 'primary' | 'danger';
  extra?: ReactNode;
};

export const ModalFormFooter = ({
  onCancel,
  submitLabel = 'Kaydet',
  cancelLabel = 'Vazgeç',
  isSubmitting = false,
  submitTone = 'primary',
  extra,
}: ModalFormFooterProps) => (
  <div className="flex flex-col-reverse gap-2 border-t border-slate-100 pt-4 sm:flex-row sm:items-center sm:justify-end">
    {extra}
    <button type="button" className="btn-secondary" onClick={onCancel} disabled={isSubmitting}>
      {cancelLabel}
    </button>
    <button
      type="submit"
      className={submitTone === 'danger' ? 'btn-danger' : 'btn-primary'}
      disabled={isSubmitting}
    >
      {isSubmitting ? 'Kaydediliyor…' : submitLabel}
    </button>
  </div>
);
