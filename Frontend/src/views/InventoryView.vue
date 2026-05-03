<template>
  <div class="inventory-container fade-in">
    <header class="header-section">
      <div class="title-wrap">
        <h2><span class="icon">📦</span> Tồn kho & Sản phẩm</h2>
        <p class="subtitle">Quản lý danh sách sản phẩm và mức lưu kho theo thời gian thực.</p>
      </div>
      <button v-if="isAdmin" class="btn-primary" @click="showAddModal = true">
        <span class="icon">+</span> Nhập sản phẩm mới
      </button>
    </header>

    <div v-if="loading" class="loading-state">
      <div class="spinner"></div>
      <p>Đang tải dữ liệu kho...</p>
    </div>
    
    <div v-else-if="error" class="error-state">
      <p>{{ error }}</p>
      <button @click="fetchInventory" class="btn-outline">Thử lại</button>
    </div>

    <div v-else class="table-card glass-panel">
      <table class="data-table">
        <thead>
          <tr>
            <th>Tên sản phẩm</th>
            <th>Tồn kho (Số lượng)</th>
            <th>Cập nhật gần nhất</th>
            <th v-if="isAdmin">Hành động</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="item in items" :key="item.id" class="table-row">
            <td class="font-semibold">{{ item.productName }}</td>
            <td>
              <span :class="['badge', item.availableQuantity > 0 ? 'badge-success' : 'badge-danger']">
                {{ item.availableQuantity }}
              </span>
            </td>
            <td class="text-muted">{{ new Date(item.updatedAt || item.createdAt).toLocaleString() }}</td>
            <td v-if="isAdmin">
              <button class="btn-small" @click="openAddStock(item)">Nhập thêm kho</button>
            </td>
          </tr>
          <tr v-if="items.length === 0">
            <td :colspan="isAdmin ? 4 : 3" class="text-center py-8">Chưa có dữ liệu tồn kho.</td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Modal Nhập sản phẩm mới -->
    <div v-if="showAddModal" class="modal-overlay" @click.self="showAddModal = false">
      <div class="modal glass-panel slide-up">
        <h3>Thêm Sản Phẩm Mới</h3>
        <div class="form-group">
          <label>Tên sản phẩm</label>
          <input v-model="newItem.productName" type="text" placeholder="Ví dụ: Bàn phím cơ" class="input-field" />
        </div>
        <div class="form-group">
          <label>Số lượng đầu vào</label>
          <input v-model="newItem.initialQuantity" type="number" min="0" class="input-field" />
        </div>
        <div class="modal-actions">
          <button @click="showAddModal = false" class="btn-ghost">Hủy</button>
          <button @click="addItem" class="btn-primary" :disabled="!newItem.productName">Lưu</button>
        </div>
      </div>
    </div>
    
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, computed } from 'vue';
import { api, type ApiResponse } from '../services/api';
import { useAuthStore } from '../stores/auth';

const authStore = useAuthStore();
const isAdmin = computed(() => {
  if (!authStore.token) return false;
  try {
    const payload = JSON.parse(atob(authStore.token.split('.')[1]));
    // In .NET Identity, role claim can be mapped differently, but usually it's role or http://.../role
    const role = payload.role || payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
    return role === 'Admin';
  } catch {
    return false;
  }
});

interface InventoryItem {
  id: string;
  productName: string;
  availableQuantity: number;
  createdAt: string;
  updatedAt?: string;
}

const items = ref<InventoryItem[]>([]);
const loading = ref(true);
const error = ref('');

const showAddModal = ref(false);
const newItem = ref({ productName: '', initialQuantity: 0 });

async function fetchInventory() {
  loading.value = true;
  error.value = '';
  try {
    const { data } = await api.get<ApiResponse<InventoryItem[]>>('/api/inventory');
    items.value = data.data;
  } catch (err: any) {
    error.value = err.response?.data?.message || 'Có lỗi xảy ra khi tải dữ liệu.';
  } finally {
    loading.value = false;
  }
}

async function addItem() {
  try {
    const { data } = await api.post<ApiResponse<InventoryItem>>('/api/inventory', newItem.value);
    items.value.push(data.data);
    showAddModal.value = false;
    newItem.value = { productName: '', initialQuantity: 0 };
  } catch (err: any) {
    alert(err.response?.data?.message || 'Lỗi khi thêm sản phẩm');
  }
}

async function openAddStock(item: InventoryItem) {
  const qty = prompt(`Nhập số lượng muốn thêm cho kho của ${item.productName}:`);
  if (qty && !isNaN(Number(qty))) {
    try {
      const { data } = await api.put<ApiResponse<InventoryItem>>(`/api/inventory/${item.id}/add`, Number(qty), {
        headers: { 'Content-Type': 'application/json' }
      });
      const idx = items.value.findIndex(i => i.id === item.id);
      if (idx !== -1) items.value[idx] = data.data;
    } catch (err: any) {
       alert(err.response?.data?.message || 'Lỗi khi cập nhật kho');
    }
  }
}

onMounted(() => {
  fetchInventory();
});
</script>

<style scoped>
.inventory-container {
  max-width: 1200px;
  margin: 0 auto;
  padding: 2rem;
  color: var(--text-color);
}
.header-section {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 2rem;
}
.title-wrap h2 {
  font-size: 2rem;
  font-weight: 700;
  background: linear-gradient(135deg, var(--primary-color), var(--accent-color));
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
.badge-success {
  background-color: #dcfce7;
  color: #166534;
}
.badge-danger {
  background-color: #fee2e2;
  color: #991b1b;
}

/* Modals */
.modal-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0,0,0,0.4);
  backdrop-filter: blur(4px);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
}
.modal {
  width: 100%;
  max-width: 450px;
  padding: 2rem;
  background: rgba(255, 255, 255, 0.95);
}
.modal h3 {
  margin-top: 0;
  font-size: 1.5rem;
  margin-bottom: 1.5rem;
}
.form-group {
  margin-bottom: 1rem;
}
.form-group label {
  display: block;
  font-size: 0.9rem;
  font-weight: 600;
  margin-bottom: 0.5rem;
}
.input-field {
  width: 100%;
  padding: 0.75rem 1rem;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  outline: none;
  transition: border-color 0.2s;
}
.input-field:focus {
  border-color: var(--primary-color);
  box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.1);
}
.modal-actions {
  display: flex;
  justify-content: flex-end;
  gap: 1rem;
  margin-top: 2rem;
}

/* Animations */
.fade-in {
  animation: fadeIn 0.5s ease-out;
}
@keyframes fadeIn {
  from { opacity: 0; }
  to { opacity: 1; }
}
.slide-up {
  animation: slideUp 0.3s cubic-bezier(0.16, 1, 0.3, 1);
}
@keyframes slideUp {
  from { opacity: 0; transform: translateY(20px) scale(0.95); }
  to { opacity: 1; transform: translateY(0) scale(1); }
}

.spinner {
  width: 40px; height: 40px;
  border: 4px solid rgba(0,0,0,0.1);
  border-left-color: var(--primary-color);
  border-radius: 50%;
  animation: spin 1s linear infinite;
  margin: 0 auto 1rem;
}
@keyframes spin { 100% { transform: rotate(360deg); } }
.loading-state, .error-state {
  text-align: center;
  padding: 4rem 0;
}
.text-muted { color: #64748b; }
.font-semibold { font-weight: 600; }
.text-center { text-align: center; }
.py-8 { padding-top: 2rem; padding-bottom: 2rem; }
</style>
