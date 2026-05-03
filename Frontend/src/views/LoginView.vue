<script setup lang="ts">
import { ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useAuthStore } from '../stores/auth';

const auth = useAuthStore();
const route = useRoute();
const router = useRouter();
const username = ref('demo');
const password = ref('');
const loading = ref(false);
const error = ref<string | null>(null);

async function onSubmit(): Promise<void> {
  error.value = null;
  loading.value = true;
  try {
    await auth.login(username.value, password.value);
    const redirect = (route.query.redirect as string) || '/orders';
    await router.push(redirect);
  } catch (e: unknown) {
    const msg =
      typeof e === 'object' && e !== null && 'response' in e
        ? (e as { response?: { data?: { message?: string } } }).response?.data?.message
        : null;
    error.value = msg || 'Đăng nhập thất bại. Kiểm tra mật khẩu (demo: 123).';
  } finally {
    loading.value = false;
  }
}
</script>

<template>
  <div class="mx-auto max-w-md rounded-2xl border border-slate-800 bg-slate-900/50 p-8 shadow-xl">
    <h1 class="mb-2 text-2xl font-bold text-white">Đăng nhập</h1>
    <p class="mb-6 text-sm text-slate-400">
      JWT do <code class="rounded bg-slate-800 px-1 py-0.5 text-emerald-300">ApiGateway</code> cấp. Mật khẩu mock:
      <strong class="text-slate-200">123</strong>
    </p>

    <form class="space-y-4" @submit.prevent="onSubmit">
      <div>
        <label class="mb-1 block text-sm font-medium text-slate-300">Tên đăng nhập</label>
        <input
          v-model="username"
          type="text"
          autocomplete="username"
          class="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-white outline-none ring-emerald-500 focus:ring-2"
        />
      </div>
      <div>
        <label class="mb-1 block text-sm font-medium text-slate-300">Mật khẩu</label>
        <input
          v-model="password"
          type="password"
          autocomplete="current-password"
          class="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-white outline-none ring-emerald-500 focus:ring-2"
        />
      </div>
      <p v-if="error" class="text-sm text-rose-400">{{ error }}</p>
      <button
        type="submit"
        :disabled="loading"
        class="w-full rounded-lg bg-emerald-600 py-2.5 font-medium text-white hover:bg-emerald-500 disabled:opacity-50"
      >
        {{ loading ? 'Đang xử lý…' : 'Lấy JWT' }}
      </button>
    </form>
  </div>
</template>
