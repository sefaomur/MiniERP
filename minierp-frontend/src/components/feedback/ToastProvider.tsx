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
import axios from 'axios';
import { AlertTriangle, CheckCircle2, Info, X } from 'lucide-react';
import { getErrorMessage } from '../../services/api';
import { setToastBridge } from './toastBridge';

export type ToastTone = 'success' | 'error' | 'info';

type ToastItem = {
  id: string;
  tone: ToastTone;
  message: string;
};

type ToastApi = {
  success: (message: string) => void;
  error: (message: string) => void;
  info: (message: string) => void;
  apiError: (error: unknown, fallback?: string) => void;
};

const ToastContext = createContext<ToastApi | null>(null);

const MAX_TOASTS = 4;
const DURATION: Record<ToastTone, number> = {
  success: 4000,
  info: 4000,
  error: 7000,
};

let toastSeq = 0;
const nextId = () => `toast-${++toastSeq}-${Date.now()}`;

const toneStyles: Record<
  ToastTone,
  { bar: string; icon: string; Icon: typeof CheckCircle2 }
> = {
  success: {
    bar: 'bg-emerald-500',
    icon: 'text-emerald-600',
    Icon: CheckCircle2,
  },
  error: {
    bar: 'bg-rose-500',
    icon: 'text-rose-600',
    Icon: AlertTriangle,
  },
  info: {
    bar: 'bg-brand-500',
    icon: 'text-brand-600',
    Icon: Info,
  },
};

export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([]);
  const timers = useRef<Map<string, ReturnType<typeof setTimeout>>>(new Map());

  const dismiss = useCallback((id: string) => {
    const timer = timers.current.get(id);
    if (timer) {
      clearTimeout(timer);
      timers.current.delete(id);
    }
    setItems(prev => prev.filter(t => t.id !== id));
  }, []);

  const push = useCallback(
    (tone: ToastTone, message: string) => {
      const id = nextId();
      setItems(prev => {
        const next = [...prev, { id, tone, message }];
        return next.length > MAX_TOASTS ? next.slice(next.length - MAX_TOASTS) : next;
      });
      const timer = setTimeout(() => dismiss(id), DURATION[tone]);
      timers.current.set(id, timer);
    },
    [dismiss]
  );

  useEffect(() => {
    setToastBridge((message, tone = 'error') => push(tone, message));
    return () => {
      setToastBridge(null);
      timers.current.forEach(clearTimeout);
      timers.current.clear();
    };
  }, [push]);

  const api = useMemo<ToastApi>(
    () => ({
      success: message => push('success', message),
      error: message => push('error', message),
      info: message => push('info', message),
      apiError: (error, fallback) => {
        // Ağ hatası interceptor köprüsünde zaten gösterildi.
        if (axios.isAxiosError(error) && !error.response && !axios.isCancel(error)) return;
        push('error', getErrorMessage(error, fallback));
      },
    }),
    [push]
  );

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div
        className="pointer-events-none fixed inset-x-0 top-0 z-[60] flex flex-col items-end gap-2 p-4 sm:p-6"
        aria-live="polite"
      >
        {items.map(item => {
          const { bar, icon, Icon } = toneStyles[item.tone];
          return (
            <div
              key={item.id}
              role={item.tone === 'error' ? 'alert' : 'status'}
              className="pointer-events-auto flex w-full max-w-sm animate-fade-in-up overflow-hidden rounded-xl
                         border border-slate-200 bg-white shadow-elevated"
            >
              <span className={`w-1 shrink-0 ${bar}`} aria-hidden="true" />
              <div className="flex min-w-0 flex-1 items-start gap-3 px-4 py-3">
                <Icon size={18} className={`mt-0.5 shrink-0 ${icon}`} />
                <p className="min-w-0 flex-1 text-sm font-medium text-slate-800">{item.message}</p>
                <button
                  type="button"
                  onClick={() => dismiss(item.id)}
                  aria-label="Bildirimi kapat"
                  className="shrink-0 rounded-md p-1 text-slate-400 transition hover:bg-slate-100 hover:text-slate-700"
                >
                  <X size={14} />
                </button>
              </div>
            </div>
          );
        })}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast(): ToastApi {
  const ctx = useContext(ToastContext);
  if (!ctx) throw new Error('useToast, ToastProvider içinde kullanılmalıdır.');
  return ctx;
}
