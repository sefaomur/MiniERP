// src/services/api.ts
import axios from 'axios';

// Backend terminalinde gördüğün port numarasını buraya yazmalısın. 
// Örneğin sende 5227 idi: http://localhost:5227/api
export const api = axios.create({
  baseURL: 'http://localhost:5227/api',
  headers: {
    'Content-Type': 'application/json',
    'X-Tenant-Id': 'default-tenant' // Backend'deki güvenlik kilidimizi açan anahtar
  }
});