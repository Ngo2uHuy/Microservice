import axios, { type AxiosInstance, type AxiosError } from 'axios';
import router from '../router';

const storageKey = 'erp_jwt';

function resolveBaseURL(): string {
  const fromEnv = import.meta.env.VITE_API_BASE_URL;
  if (fromEnv) return fromEnv.replace(/\/$/, '');
  if (import.meta.env.DEV) return '';
  return 'http://localhost:5211';
}

export function getStoredToken(): string | null {
  return localStorage.getItem(storageKey);
}

export function setStoredToken(token: string | null): void {
  if (token) localStorage.setItem(storageKey, token);
  else localStorage.removeItem(storageKey);
}

export const api: AxiosInstance = axios.create({
  baseURL: resolveBaseURL(),
  headers: { 'Content-Type': 'application/json' },
});

api.interceptors.request.use((config) => {
  const token = getStoredToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    if (error.response?.status === 401) {
      setStoredToken(null);
      router.push({ name: 'login' });
    }
    return Promise.reject(error);
  }
);

export interface ApiResponse<T> {
  success: boolean;
  data: T;
  message: string;
  errors?: string[];
}

export interface LoginResponse {
  token: string;
  expiration: string;
}

export async function login(username: string, password: string): Promise<LoginResponse> {
  const { data } = await api.post<LoginResponse>('/api/auth/login', { username, password });
  return data;
}

export interface OrderItemPayload {
  productId: string;
  productName: string;
  unitPrice: number;
  quantity: number;
}

export interface CreateOrderPayload {
  customerId: string;
  items: OrderItemPayload[];
}

export interface CreateOrderResponse {
  orderId: string;
}

export async function createOrder(body: CreateOrderPayload): Promise<CreateOrderResponse> {
  const { data } = await api.post<ApiResponse<CreateOrderResponse>>('/api/orders', body);
  return data.data;
}
