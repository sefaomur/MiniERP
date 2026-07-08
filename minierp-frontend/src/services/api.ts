import axios from 'axios';

export const api = axios.create({
  baseURL: 'http://localhost:5227/api',
});

// Araya Girici (Interceptor): İstek sunucuya gitmeden hemen önce çalışır
api.interceptors.request.use((config) => {
  // Tarayıcının hafızasından (localStorage) token'ı al
  const token = localStorage.getItem('token');
  
  // Eğer token varsa, isteğin "Authorization" başlığına ekle
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  
  return config;
}, (error) => {
  return Promise.reject(error);
});