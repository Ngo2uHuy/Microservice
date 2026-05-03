using System.Collections.Generic;
using MediatR;
using OrderService.Application.Queries.Models;

namespace OrderService.Application.Queries.GetOrders
{
    public class GetOrdersQuery : IRequest<IReadOnlyList<OrderDocument>>
    {
        // Có thể mở rộng thêm phân trang (Page, PageSize), search theo CustomerId
        public string? CustomerId { get; set; }
    }
}
