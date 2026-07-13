import axios from 'axios';

export const api = axios.create({
  baseURL: 'http://localhost:5227/api',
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
    }
    return Promise.reject(error);
  }
);

export const getErrorMessage = (error: unknown, fallback = 'Bir hata oluştu.'): string => {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as { title?: string; message?: string; Message?: string } | undefined;
    return data?.title || data?.message || data?.Message || fallback;
  }
  return fallback;
};
