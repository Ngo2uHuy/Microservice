using System;
using System.Collections.Generic;

namespace SharedKernel.Events
{
    /// <summary>
    /// Integration Event published when a new order is created.
    /// InventoryService will subscribe to this to reserve items.
    /// </summary>
    public class OrderCreatedEvent
    {
        public Guid EventId { get; set; } = Guid.NewGuid();
        public Guid OrderId { get; set; }
        public string CustomerId { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<OrderItemMessage> Items { get; set; } = new();
    }

    public class OrderItemMessage
    {
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }
}
