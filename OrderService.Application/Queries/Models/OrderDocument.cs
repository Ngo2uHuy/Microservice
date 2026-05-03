using System;
using System.Collections.Generic;

namespace OrderService.Application.Queries.Models
{
    public class OrderDocument
    {
        public Guid Id { get; set; }
        public string CustomerId { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<OrderItemDocument> Items { get; set; } = new();
    }

    public class OrderItemDocument
    {
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }
}
