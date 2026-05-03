using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using MediatR;
using AccountingService.Application.Commands;

namespace AccountingService.Api.Jobs
{
    // Đây là "Con robot" cày cuốc ngầm (Background Worker) sử dụng nền tảng Hangfire.
    // Robot này cứ cuối ngày sẽ tự động thức dậy dọn dẹp số liệu. Nó không cần có mặt của User đăng nhập vào web bấm nút.
    public class DailyReconciliationJob
    {
        private readonly ILogger<DailyReconciliationJob> _logger;
        private readonly IMediator _mediator;

        public DailyReconciliationJob(ILogger<DailyReconciliationJob> logger, IMediator mediator)
        {
            _logger = logger;
            _mediator = mediator;
        }

        // Hàm này sẽ tự được gọi khi đến khung giờ H (ví dụ: 12h đêm)
        public async Task ExecuteAsync()
        {
            _logger.LogInformation("Robot kế toán bắt đầu đối soát sổ sách tại {time}", DateTime.UtcNow);
            
            // [Pattern] Gọi ngược lệnh vào hệ thống CQRS
            // Kể cả là robot quét ngầm hay giao diện khách hàng, quy trình xử lý dữ liệu phải CÙNG 1 ĐƯỜNG (Cùng ném phong bì thư vào Mediator).
            // Tránh việc copy paste code xử lý tạo Hóa đơn (Invoice) từ chỗ nọ sang chỗ kia.
            var dummyOrderId = Guid.NewGuid();
            await _mediator.Send(new GenerateInvoiceCommand 
            {
                OrderId = dummyOrderId,
                CustomerId = "BATCH_CUSTOMER",
                TotalAmount = 999.99m
            });

            _logger.LogInformation("Robot đối soát sổ sách đã xong việc ngủ ngon tại {time}", DateTime.UtcNow);
        }
    }
}
