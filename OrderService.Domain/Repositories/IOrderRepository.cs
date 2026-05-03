using System;
using SharedKernel;
using OrderService.Domain.Entities;

namespace OrderService.Domain.Repositories
{
    public interface IOrderRepository : IRepository<Order, Guid>
    {
        // Add specific methods for Order repository here if needed
    }
}
