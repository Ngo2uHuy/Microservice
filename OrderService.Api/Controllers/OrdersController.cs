using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using OrderService.Application.Commands.CreateOrder;
using OrderService.Application.Queries.GetOrders;
using OrderService.Application.Queries.GetOrderById;

namespace OrderService.Api.Controllers
{
    [ApiController] // Báo cho .NET biết đây là 1 Controller phục vụ API (Tự động binding data và trả về 400 nếu lỗi)
    [Route("api/orders")] // Đường dẫn của API này trên trình duyệt: localhost:xxxx/api/orders
    [Authorize] // Bảo mật: Bất kỳ ai không có chứng minh nhân dân (JWT Token) sẽ bị bảo vệ đuổi ra ngoài ngay lập tức (Lỗi 401 Unauthorized)
    public class OrdersController : ControllerBase
    {
        // IMediator là người đưa thư.
        // Controller tuyệt đối không tự xử lý logic, nó chỉ nhận request rồi vứt qua cho IMediator mang đi phân phát.
        private readonly IMediator _mediator;

        public OrdersController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderCommand command)
        {
            // _mediator.Send() sẽ cầm cái phong bì CreateOrderCommand chạy lòng vòng trong Project 
            // để tìm class CreateOrderCommandHandler và thả phong bì vào đó xử lý.
            var orderId = await _mediator.Send(command);
            
            // Xong việc thì trả về thông báo Tốt đẹp (HTTP 200 OK) cùng với ID đơn hàng
            return Ok(SharedKernel.Responses.ApiResponse<object>.Ok(new { OrderId = orderId }, "Order created successfully"));
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders([FromQuery] string? customerId)
        {
            var query = new GetOrdersQuery { CustomerId = customerId };
            var result = await _mediator.Send(query);
            return Ok(SharedKernel.Responses.ApiResponse<object>.Ok(result, "Orders fetched successfully"));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetOrderById(Guid id)
        {
            var query = new GetOrderByIdQuery(id);
            var result = await _mediator.Send(query);
            
            if (result == null)
            {
                return NotFound(SharedKernel.Responses.ApiResponse<object>.Fail("Order not found in Elasticsearch"));
            }

            return Ok(SharedKernel.Responses.ApiResponse<object>.Ok(result, "Order fetched successfully"));
        }
    }
}
