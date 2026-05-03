<template>
  <div class="accounting-container fade-in">
    <header class="header-section">
      <div class="title-wrap">
        <h2><span class="icon">🧾</span> Kế toán & Hóa đơn</h2>
        <p class="subtitle">Quản lý hóa đơn tự động tạo từ hệ thống sau khi đơn hàng thành công.</p>
      </div>
    </header>

    <div v-if="loading" class="loading-state">
      <div class="spinner"></div>
      <p>Đang tải dữ liệu hóa đơn...</p>
    </div>
    
    <div v-else-if="error" class="error-state">
      <p>{{ error }}</p>
      <button @click="fetchInvoices" class="btn-outline">Thử lại</button>
    </div>

    <div v-else class="table-card glass-panel">
      <table class="data-table">
        <thead>
          <tr>
            <th>Mã Hóa Đơn</th>
            <th>Mã Đơn Hàng (Order ID)</th>
            <th>Tổng Tiền</th>
            <th>Trạng Thái</th>
            <th>Ngày Lập</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="inv in invoices" :key="inv.id" class="table-row">
            <td class="font-mono text-sm leading-tight text-gray-500">{{ inv.id }}</td>
            <td class="font-mono text-sm leading-tight text-gray-500">{{ inv.orderId }}</td>
            <td class="font-semibold text-primary">{{ new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(inv.totalAmount) }}</td>
            <td>
              <span :class="['badge', inv.status === 'Paid' ? 'badge-success' : 'badge-warning']">
                {{ inv.status === 'Paid' ? 'Đã thanh toán' : 'Chờ xử lý' }}
              </span>
            </td>
            <td class="text-muted">{{ new Date(inv.createdAt).toLocaleString() }}</td>
          </tr>
          <tr v-if="invoices.length === 0">
            <td colspan="5" class="text-center py-8">Chưa có dữ liệu hóa đơn.</td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { api, type ApiResponse } from '../services/api';

interface Invoice {
  id: string;
  orderId: string;
  totalAmount: number;
  status: string;
  createdAt: string;
}

const invoices = ref<Invoice[]>([]);
const loading = ref(true);
const error = ref('');

async function fetchInvoices() {
  loading.value = true;
  error.value = '';
  try {
    const { data } = await api.get<ApiResponse<Invoice[]>>('/api/invoices');
    invoices.value = data.data;
  } catch (err: any) {
    error.value = err.response?.data?.message || 'Có lỗi xảy ra khi tải dữ liệu hóa đơn.';
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  fetchInvoices();
});
</script>

<style scoped>
.accounting-container {
  max-width: 1200px;
  margin: 0 auto;
  padding: 2rem;
  color: var(--text-color);
}
.header-section {
  margin-bottom: 2rem;
}
.title-wrap h2 {
  font-size: 2rem;
  font-weight: 700;
  background: linear-gradient(135deg, #10b981, #059669);
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
  margin-bottom: 0.5rem;
}
.subtitle {
  color: #64748b;
  font-size: 1rem;
}
.glass-panel {
  background: rgba(255, 255, 255, 0.7);
  backdrop-filter: blur(16px);
  -webkit-backdrop-filter: blur(16px);
  border: 1px solid rgba(255, 255, 255, 0.4);
  filter: drop-shadow(0 10px 15px rgba(0,0,0,0.05));
  border-radius: 16px;
  overflow: hidden;
}
.data-table {
  width: 100%;
  border-collapse: collapse;
}
.data-table th, .data-table td {
  padding: 1rem 1.5rem;
  text-align: left;
  border-bottom: 1px solid rgba(0,0,0,0.05);
}
.data-table th {
  background-color: rgba(0,0,0,0.02);
  font-weight: 600;
  color: #475569;
  text-transform: uppercase;
  font-size: 0.85rem;
  letter-spacing: 0.05em;
}
.table-row:hover {
  background-color: rgba(0,0,0,0.01);
  transition: all 0.2s ease;
}
.badge {
  padding: 0.35rem 0.75rem;
  border-radius: 999px;
  font-size: 0.85rem;
  font-weight: 600;
  display: inline-block;
}
.badge-success { background-color: #dcfce7; color: #166534; }
.badge-warning { background-color: #fef08a; color: #854d0e; }

.font-mono { font-family: monospace; }
.text-sm { font-size: 0.875rem; }
.text-gray-500 { color: #6b7280; }
.text-primary { color: #059669; }
.font-semibold { font-weight: 600; }
.text-muted { color: #64748b; }
.text-center { text-align: center; }
.py-8 { padding-top: 2rem; padding-bottom: 2rem; }

/* Animations */
.fade-in { animation: fadeIn 0.5s ease-out; }
@keyframes fadeIn { from { opacity: 0; } to { opacity: 1; } }

.spinner {
  width: 40px; height: 40px;
  border: 4px solid rgba(0,0,0,0.1);
  border-left-color: #059669;
  border-radius: 50%;
  animation: spin 1s linear infinite;
  margin: 0 auto 1rem;
}
@keyframes spin { 100% { transform: rotate(360deg); } }
.loading-state, .error-state { text-align: center; padding: 4rem 0; }
</style>
