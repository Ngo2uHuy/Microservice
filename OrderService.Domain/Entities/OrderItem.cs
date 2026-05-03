using System;
using SharedKernel;

namespace OrderService.Domain.Entities
{
    /// <summary>
    /// OrderItem entity. Child of Order aggregate root.
    /// </summary>
    public class OrderItem : BaseEntity<Guid>
    {
        public Guid OrderId { get; private set; }
        public Guid ProductId { get; private set; }
        public string ProductName { get; private set; } = null!;
        public decimal UnitPrice { get; private set; }
        public int Quantity { get; private set; }

        protected OrderItem() { }

        internal OrderItem(Guid orderId, Guid productId, string productName, decimal unitPrice, int quantity)
        {
            Id = Guid.NewGuid();
            OrderId = orderId;
            ProductId = productId;
            ProductName = productName;
            UnitPrice = unitPrice;
            Quantity = quantity;
        }
    }
}
