using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;

namespace NotificationService.Api.Hubs
{
    // Đây là "TỔNG ĐÀI ĐIỆN THOẠI TRỰC TUYẾN" dùng thuật toán WebSocket (SignalR).
    // Khác với API truy cập web bình thường (Bấm F5 tự gọi 1 lần rồi cúp máy),
    // SignalR cho phép điện thoại luôn "nhấc máy". Server (Backend) hễ có gì hot là tự động hót thẳng vào chảo Frontend (Angular) cho nó nảy chữ lên.
    [Authorize]
    public class NotificationHub : Hub
    {
        // Hàm này dùng để gọi từ Server phát lại tin nhắn xuống thiết bị cụ thể hoặc tất cả (All)
        public async Task SendMessage(string user, string message)
        {
            // Ra lệnh truyền xuống hàm 'ReceiveMessage' cài sẵn dưới Angular.
            await Clients.All.SendAsync("ReceiveMessage", user, message);
        }
    }
}
