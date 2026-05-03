using System;
using SharedKernel;

namespace AccountingService.Domain.Entities
{
    public class Invoice : BaseEntity<Guid>
    {
        public Guid OrderId { get; private set; }
        public string CustomerId { get; private set; } = string.Empty;
        public decimal TotalAmount { get; private set; }
        public bool IsPaid { get; private set; }

        protected Invoice() { }

        public Invoice(Guid orderId, string customerId, decimal totalAmount)
        {
            Id = Guid.NewGuid();
            OrderId = orderId;
            CustomerId = customerId;
            TotalAmount = totalAmount;
            IsPaid = false;
        }

        public void MarkAsPaid()
        {
            IsPaid = true;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
