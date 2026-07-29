import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { AlertTriangle } from 'lucide-react';
import { Modal } from '../Modal';

export type ConfirmTone = 'primary' | 'danger';

export type ConfirmOptions = {
  title: string;
  message: string;
  confirmLabel?: string;
  cancelLabel?: string;
  tone?: ConfirmTone;
};

type ConfirmFn = (options: ConfirmOptions) => Promise<boolean>;

const ConfirmContext = createContext<ConfirmFn | null>(null);

type Pending = ConfirmOptions & {
  resolve: (value: boolean) => void;
};

export function ConfirmProvider({ children }: { children: ReactNode }) {
  const [pending, setPending] = useState<Pending | null>(null);
  const confirmBtnRef = useRef<HTMLButtonElement>(null);

  const confirm = useCallback<ConfirmFn>(
    options =>
      new Promise<boolean>(resolve => {
        setPending({ ...options, resolve });
      }),
    []
  );

  const settle = useCallback((value: boolean) => {
    setPending(current => {
      current?.resolve(value);
      return null;
    });
  }, []);

  useEffect(() => {
    if (pending) {
      // Modal açıldıktan sonra onay düğmesine odaklan.
      const id = requestAnimationFrame(() => confirmBtnRef.current?.focus());
      return () => cancelAnimationFrame(id);
    }
  }, [pending]);

  const value = useMemo(() => confirm, [confirm]);
  const tone = pending?.tone ?? 'primary';

  return (
    <ConfirmContext.Provider value={value}>
      {children}
      <Modal
        isOpen={!!pending}
        onClose={() => settle(false)}
        title={pending?.title ?? ''}
        maxWidthClass="max-w-md"
      >
        <div className="space-y-5">
          <div className="flex gap-3">
            {tone === 'danger' && (
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-rose-50 text-rose-600">
                <AlertTriangle size={20} />
              </div>
            )}
            <p className="text-sm leading-relaxed text-slate-600">{pending?.message}</p>
          </div>

          <div className="flex justify-end gap-2">
            <button type="button" className="btn-secondary" onClick={() => settle(false)}>
              {pending?.cancelLabel ?? 'Vazgeç'}
            </button>
            <button
              ref={confirmBtnRef}
              type="button"
              className={tone === 'danger' ? 'btn-danger' : 'btn-primary'}
              onClick={() => settle(true)}
            >
              {pending?.confirmLabel ?? 'Onayla'}
            </button>
          </div>
        </div>
      </Modal>
    </ConfirmContext.Provider>
  );
}

export function useConfirm(): ConfirmFn {
  const ctx = useContext(ConfirmContext);
  if (!ctx) throw new Error('useConfirm, ConfirmProvider içinde kullanılmalıdır.');
  return ctx;
}
