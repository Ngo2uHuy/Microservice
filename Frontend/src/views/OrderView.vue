<script setup lang="ts">
import { computed, ref, onMounted } from 'vue';
import { createOrder, type OrderItemPayload } from '../services/api';
import { notificationService } from '../services/notification';

const customerId = ref('CUST-0099');
const newItem = ref({
  productName: 'Gaming Mouse',
  unitPrice: 50,
  quantity: 1,
});
const items = ref<OrderItemPayload[]>([]);
const loading = ref(false);
const toast = ref<{ title: string; text: string } | null>(null);

// Saga Status Tracking
const currentOrderId = ref<string | null>(null);
const sagaState = ref<'idle' | 'pending' | 'reserved' | 'completed' | 'failed'>('idle');
const sagaMessage = ref('');

onMounted(() => {
  notificationService.onMessage((msg) => {
    console.log('Notification received:', msg);
    // Logic to update sagaState based on message content
    if (msg.orderId === currentOrderId.value) {
        if (msg.type === 'StockReserved') {
            sagaState.value = 'reserved';
            sagaMessage.value = 'Kho đã xác nhận giữ hàng, đang xử lý thanh toán...';
        } else if (msg.type === 'OrderCompleted') {
            sagaState.value = 'completed';
            sagaMessage.value = 'Đơn hàng đã hoàn tất thành công!';
            loading.value = false;
        } else if (msg.type === 'OrderCancelled' || msg.type === 'StockReservationFailed' || msg.type === 'PaymentFailed') {
            sagaState.value = 'failed';
            sagaMessage.value = `Thất bại: ${msg.reason || 'Lỗi hệ thống'}`;
            loading.value = false;
        }
    }
  });
});

function addItem(): void {
  const mockGuid = crypto.randomUUID();
  items.value.push({
    productId: mockGuid,
    productName: newItem.value.productName,
    unitPrice: newItem.value.unitPrice,
    quantity: newItem.value.quantity,
  });
}

const lineTotal = (i: OrderItemPayload): number => i.unitPrice * i.quantity;

const cartTotal = computed(() => items.value.reduce((s, i) => s + lineTotal(i), 0));

function showToast(title: string, text: string): void {
  toast.value = { title, text };
  setTimeout(() => {
    toast.value = null;
  }, 5000);
}

async function submitOrder(): Promise<void> {
  loading.value = true;
  sagaState.value = 'pending';
  sagaMessage.value = 'Đang khởi tạo đơn hàng...';
  
  try {
    const res = await createOrder({
      customerId: customerId.value,
      items: items.value,
    });
    currentOrderId.value = res.orderId;
    items.value = [];
    showToast('Đã gửi', `Đơn hàng ${res.orderId} đang được xử lý bởi Saga...`);
  } catch (e: unknown) {
    sagaState.value = 'failed';
    const hint = 'Lỗi kết nối. Hãy kiểm tra dịch vụ.';
    showToast('Lỗi', hint);
    loading.value = false;
  }
}
</script>

<template>
  <div class="mx-auto max-w-2xl rounded-2xl border border-slate-800 bg-slate-900/40 p-8 shadow-xl">
    <h2 class="mb-6 border-b border-slate-800 pb-3 text-2xl font-bold text-white">Tạo đơn hàng</h2>
    <p class="mb-6 text-sm text-slate-400">
      Request đi qua
      <span class="text-emerald-400">ApiGateway</span> kèm header
      <code class="rounded bg-slate-800 px-1 text-xs text-slate-300">Authorization: Bearer &lt;JWT&gt;</code>
    </p>

    <form class="space-y-6" @submit.prevent="submitOrder">
      <div>
        <label class="mb-1 block text-sm font-medium text-slate-300">Mã khách hàng</label>
        <input
          v-model="customerId"
          type="text"
          class="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-white outline-none ring-emerald-500 focus:ring-2"
        />
      </div>

      <div class="rounded-xl border border-slate-800 bg-slate-950/50 p-4">
        <h3 class="mb-3 text-lg font-medium text-white">Thêm sản phẩm</h3>
        <div class="grid grid-cols-2 gap-3">
          <div class="col-span-2 sm:col-span-1">
            <label class="text-xs text-slate-500">Tên sản phẩm</label>
            <input
              v-model="newItem.productName"
              type="text"
              class="mt-1 w-full rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-sm text-white"
            />
          </div>
          <div>
            <label class="text-xs text-slate-500">Đơn giá</label>
            <input
              v-model.number="newItem.unitPrice"
              type="number"
              min="0"
              step="0.01"
              class="mt-1 w-full rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-sm text-white"
            />
          </div>
          <div>
            <label class="text-xs text-slate-500">Số lượng</label>
            <input
              v-model.number="newItem.quantity"
              type="number"
              min="1"
              class="mt-1 w-full rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-sm text-white"
            />
          </div>
        </div>
        <button
          type="button"
          class="mt-3 rounded-md bg-indigo-600 px-3 py-1.5 text-xs font-medium text-white hover:bg-indigo-500"
          @click="addItem"
        >
          Thêm vào giỏ
        </button>
      </div>

      <div v-if="items.length > 0">
        <h4 class="mb-2 text-sm font-medium text-slate-200">Giỏ hàng</h4>
        <ul class="divide-y divide-slate-800 rounded-lg border border-slate-800">
          <li v-for="(item, idx) in items" :key="idx" class="flex justify-between px-3 py-2 text-sm text-slate-300">
            <span>{{ item.productName }} (×{{ item.quantity }})</span>
            <span class="font-medium text-emerald-400">${{ lineTotal(item).toFixed(2) }}</span>
          </li>
        </ul>
        <p class="mt-2 text-right text-sm text-slate-400">Tạm tính: ${{ cartTotal.toFixed(2) }}</p>
      </div>

      <button
        type="submit"
        :disabled="loading || items.length === 0"
        class="w-full rounded-lg bg-emerald-600 py-2.5 font-medium text-white hover:bg-emerald-500 disabled:opacity-40"
      >
        {{ loading ? 'Đang xử lý…' : 'Xác nhận đặt hàng' }}
      </button>

      <!-- Saga Progress Stepper -->
      <div v-if="sagaState !== 'idle'" class="mt-8 rounded-xl border border-slate-800 bg-slate-950/80 p-6 shadow-inner">
        <h4 class="mb-4 text-center text-sm font-semibold uppercase tracking-wider text-slate-500">Tiến độ đơn hàng (Distributed Saga)</h4>
        <div class="flex items-center justify-between">
          <!-- Step 1: Pending -->
          <div class="flex flex-col items-center">
            <div :class="['flex h-8 w-8 items-center justify-center rounded-full border-2 transition-all', sagaState !== 'idle' ? 'border-emerald-500 bg-emerald-500/20 text-emerald-500' : 'border-slate-700 text-slate-700']">1</div>
            <span class="mt-2 text-[10px] font-medium text-slate-400">Khởi tạo</span>
          </div>
          <div :class="['h-0.5 flex-1 transition-all', sagaState === 'reserved' || sagaState === 'completed' ? 'bg-emerald-500' : 'bg-slate-800']"></div>
          
          <!-- Step 2: Reserved -->
          <div class="flex flex-col items-center">
            <div :class="['flex h-8 w-8 items-center justify-center rounded-full border-2 transition-all', (sagaState === 'reserved' || sagaState === 'completed') ? 'border-emerald-500 bg-emerald-500/20 text-emerald-500' : 'border-slate-700 text-slate-700']">2</div>
            <span class="mt-2 text-[10px] font-medium text-slate-400">Giữ kho</span>
          </div>
          <div :class="['h-0.5 flex-1 transition-all', sagaState === 'completed' ? 'bg-emerald-500' : 'bg-slate-800']"></div>

          <!-- Step 3: Completed -->
          <div class="flex flex-col items-center">
            <div :class="['flex h-8 w-8 items-center justify-center rounded-full border-2 transition-all', sagaState === 'completed' ? 'border-emerald-500 bg-emerald-500/20 text-emerald-500' : (sagaState === 'failed' ? 'border-red-500 bg-red-500/20 text-red-500' : 'border-slate-700 text-slate-700')]">
               <template v-if="sagaState === 'completed'">✓</template>
               <template v-else-if="sagaState === 'failed'">✕</template>
               <template v-else>3</template>
            </div>
            <span class="mt-2 text-[10px] font-medium text-slate-400">{{ sagaState === 'failed' ? 'Lỗi' : 'Hoàn tất' }}</span>
          </div>
        </div>
        <p :class="['mt-4 text-center text-sm italic transition-colors', sagaState === 'failed' ? 'text-red-400' : 'text-emerald-400']">
          {{ sagaMessage }}
        </p>
      </div>
    </form>

    <div
      v-if="toast"
      class="fixed bottom-6 right-6 z-50 max-w-sm rounded-xl border border-slate-700 bg-slate-900 p-4 shadow-2xl"
    >
      <p class="font-medium text-white">{{ toast.title }}</p>
      <p class="mt-1 text-sm text-slate-400">{{ toast.text }}</p>
    </div>
  </div>
</template>
