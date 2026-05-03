using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OrderService.Domain.Entities;
using SharedKernel;
using SharedKernel.Events;
using SharedKernel.Outbox;
using Microsoft.AspNetCore.Http;

namespace OrderService.Application.Commands.CreateOrder
{
    // [Pattern] CQRS (Command Query Responsibility Segregation)
    // Class này đóng vai trò là "Mệnh lệnh" (Command) gửi đi.
    // Dành cho người mới: Hãy tưởng tượng đây là một "Phong bì thư" chứa thông tin giỏ hàng của khách.
    // IRequest<Guid> báo hiệu rằng khi xử lý xong bức thư này, nó sẽ trả về kết quả là một mã ID (Guid).
    public class CreateOrderCommand : IRequest<Guid>
    {
        public string CustomerId { get; set; } = string.Empty;
        public List<OrderItemDto> Items { get; set; } = new();
    }

    public class OrderItemDto
    {
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }

    // [Pattern] CQRS - Handler
    // Class này là "Người xử lý" (Handler). Nó sẽ nhận bức thư (CreateOrderCommand) ở trên để giải quyết.
    // Dành cho người mới: Tại sao phải tách ra? Thúc đẩy tính SOLID (Single Responsibility) - Chỉ một class làm 1 việc duy nhất là tạo Đơn, code không bị rối và lặp khi dự án phình to.
    public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
    {
        // Inject (Nhúng) các công cụ cần thiết vào.
        // IUnitOfWork: Trưởng trạm kiểm soát lưu database chung (giúp lưu nhiều lệnh 1 lúc mà không bị nửa lưu nửa mất nêú xảy ra lỗi)
        // IOrderRepository: Lớp trừu tượng chuyên gọi xuống kho dữ liệu Postgres liên quan đến Đơn hàng.
        // IPublishEndpoint: Cây anten của RabbitMQ để phát sóng (publish) cho dịch vụ khác biết.
        private readonly IUnitOfWork _unitOfWork;
        private readonly OrderService.Domain.Repositories.IOrderRepository _orderRepository;
        private readonly IOutboxStore _outbox;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CreateOrderCommandHandler(
            IUnitOfWork unitOfWork, 
            OrderService.Domain.Repositories.IOrderRepository orderRepository,
            IOutboxStore outbox,
            IHttpContextAccessor httpContextAccessor)
        {
            _unitOfWork = unitOfWork;
            _orderRepository = orderRepository;
            _outbox = outbox;
            _httpContextAccessor = httpContextAccessor;
        }

        // Hàm Handle: Nơi mọi phép thuật bắt đầu khi có request gửi tới
        public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
        {
            // 1. Tạo thực thể Order (Biến thông tin từ bức thư thành Đơn Hàng chính thức ở trong trí nhớ của máy tính)
            var order = new Order(request.CustomerId);
            foreach (var item in request.Items)
            {
                // Gọi hàm bên trong bản thân class Order (chuẩn mực OOP Đóng gói - Encapsulation)
                order.AddItem(item.ProductId, item.ProductName, item.UnitPrice, item.Quantity);
            }

            // 2. Nhét đơn hàng này vào hàng đợi của cơ sở dữ liệu
            await _orderRepository.AddAsync(order, cancellationToken);
            
            // 3. Commit (Lưu chính thức vào PostgreSQL)
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // [Pattern] Event-Driven Architecture (Kiến trúc hướng sự kiện)
            // 4. Outbox: ghi event vào DB (cùng transaction) để publish async, tránh mất event khi broker lỗi.
            var correlationId = _httpContextAccessor.HttpContext?.Request.Headers["X-Correlation-ID"].ToString() ?? Guid.NewGuid().ToString("N");
            await _outbox.EnqueueAsync(new OrderCreatedEvent
            {
                OrderId = order.Id,
                CustomerId = order.CustomerId,
                TotalAmount = order.TotalAmount,
                Status = order.Status.ToString(),
                CreatedAt = order.CreatedAt,
                Items = request.Items.Select(i => new OrderItemMessage 
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity
                }).ToList()
            }, correlationId, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Trả về ID cái hóa đơn cho Client (Angular / Postman)
            return order.Id;
        }
    }
}
