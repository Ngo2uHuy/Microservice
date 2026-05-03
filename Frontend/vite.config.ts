import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';

/** Đổi nếu ApiGateway chạy cổng khác (launchSettings mặc định 5211). */
const gatewayTarget = 'http://localhost:5211';

export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: gatewayTarget,
        changeOrigin: true,
      },
    },
  },
});
