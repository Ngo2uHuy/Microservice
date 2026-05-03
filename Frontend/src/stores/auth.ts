import { computed, ref } from 'vue';
import { defineStore } from 'pinia';
import { getStoredToken, login as apiLogin, setStoredToken } from '../services/api';

export const useAuthStore = defineStore('auth', () => {
  const token = ref<string | null>(getStoredToken());

  const isAuthenticated = computed(() => Boolean(token.value));

  async function login(username: string, password: string): Promise<void> {
    const res = await apiLogin(username, password);
    token.value = res.token;
    setStoredToken(res.token);
  }

  function logout(): void {
    token.value = null;
    setStoredToken(null);
  }

  return { token, isAuthenticated, login, logout };
});
