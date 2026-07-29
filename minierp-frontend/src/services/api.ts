import axios from 'axios';
import { notifyViaBridge } from '../components/feedback/toastBridge';

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5227/api',
});

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401 && !error.config?.url?.includes('/Auth/login')) {
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      window.location.href = '/';
    } else if (!error.response && !axios.isCancel(error)) {
      notifyViaBridge('Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.');
    }
    return Promise.reject(error);
  }
);

type ProblemError = {
  propertyName?: string;
  errorMessage?: string;
  PropertyName?: string;
  ErrorMessage?: string;
};

type ProblemBody = {
  title?: string;
  message?: string;
  Message?: string;
  errors?: ProblemError[];
};

export const getErrorMessage = (error: unknown, fallback = 'Bir hata oluştu.'): string => {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as ProblemBody | undefined;
    if (data?.errors?.length) {
      const messages = data.errors
        .map(e => e.errorMessage || e.ErrorMessage)
        .filter((m): m is string => !!m);
      if (messages.length > 0) return messages.join(' ');
    }
    return data?.title || data?.message || data?.Message || fallback;
  }
  return fallback;
};
