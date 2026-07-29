/** React dışı (ör. axios interceptor) toast göstermek için köprü. */

export type ToastBridgeTone = 'success' | 'error' | 'info';

type ToastBridge = (message: string, tone?: ToastBridgeTone) => void;

let toastBridge: ToastBridge | null = null;

export function setToastBridge(fn: ToastBridge | null) {
  toastBridge = fn;
}

export function notifyViaBridge(message: string, tone: ToastBridgeTone = 'error') {
  toastBridge?.(message, tone);
}
