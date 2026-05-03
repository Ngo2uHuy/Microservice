<script setup lang="ts">
import { ref, watch, onMounted, onUnmounted } from 'vue';
import { RouterLink, RouterView } from 'vue-router';
import { useAuthStore } from './stores/auth';
import * as signalR from '@microsoft/signalr';

const auth = useAuthStore();
const notifications = ref<string[]>([]);
let connection: signalR.HubConnection | null = null;

const startSignalR = async () => {
  if (!auth.token) return;
  
  if (connection) {
    await connection.stop();
  }

  connection = new signalR.HubConnectionBuilder()
    .withUrl('http://localhost:5214/hub/notifications', {
      accessTokenFactory: () => auth.token || ''
    })
    .withAutomaticReconnect()
    .build();

  connection.on('ReceiveMessage', (user: string, message: string) => {
    notifications.value.push(`[${user}]: ${message}`);
    setTimeout(() => {
      notifications.value.shift();
    }, 5000);
  });

  try {
    await connection.start();
    console.log('SignalR Connected');
  } catch (err) {
    console.error('SignalR Connection Error: ', err);
  }
};

onMounted(() => {
  if (auth.isAuthenticated) startSignalR();
});

watch(() => auth.isAuthenticated, (newVal) => {
  if (newVal) startSignalR();
  else if (connection) connection.stop();
});

onUnmounted(() => {
  if (connection) connection.stop();
});
</script>

<template>
  <div class="min-h-screen bg-slate-950 text-slate-100">
    <header
      class="border-b border-slate-800 bg-slate-900/80 backdrop-blur supports-[backdrop-filter]:bg-slate-900/60"
    >
      <div class="mx-auto flex max-w-5xl items-center justify-between px-4 py-3">
        <RouterLink to="/" class="text-lg font-semibold tracking-tight text-emerald-400">
          ERP Microservice
        </RouterLink>
        <nav class="flex items-center gap-4 text-sm">
          <RouterLink
            v-if="auth.isAuthenticated"
            to="/orders"
            class="text-slate-300 hover:text-white"
            active-class="text-emerald-400"
          >
            Đặt hàng
          </RouterLink>
          <RouterLink
            v-if="auth.isAuthenticated"
            to="/inventory"
            class="text-slate-300 hover:text-white"
            active-class="text-emerald-400"
          >
            Kho Hàng
          </RouterLink>
          <RouterLink
            v-if="auth.isAuthenticated"
            to="/accounting"
            class="text-slate-300 hover:text-white"
            active-class="text-emerald-400"
          >
            Kế Toán
          </RouterLink>
          <RouterLink
            v-if="!auth.isAuthenticated"
            to="/login"
            class="rounded-md bg-emerald-600 px-3 py-1.5 font-medium text-white hover:bg-emerald-500"
          >
            Đăng nhập
          </RouterLink>
          <button
            v-else
            type="button"
            class="text-slate-400 hover:text-rose-400"
            @click="auth.logout(); $router.push('/login')"
          >
            Đăng xuất
          </button>
        </nav>
      </div>
    </header>
    <main class="mx-auto max-w-5xl px-4 py-8 relative">
      <!-- Toast Notifications Container -->
      <div class="fixed bottom-4 right-4 z-50 flex flex-col gap-2">
        <transition-group name="toast">
          <div 
            v-for="(msg, index) in notifications" 
            :key="index"
            class="bg-emerald-600 text-white px-4 py-3 rounded-md shadow-lg flex items-center gap-2"
          >
            <span>🔔</span> {{ msg }}
          </div>
        </transition-group>
      </div>

      <RouterView />
    </main>
  </div>
</template>

<style>
.toast-enter-active,
.toast-leave-active {
  transition: all 0.3s ease;
}
.toast-enter-from {
  opacity: 0;
  transform: translateX(30px);
}
.toast-leave-to {
  opacity: 0;
  transform: translateY(-30px);
}
</style>
