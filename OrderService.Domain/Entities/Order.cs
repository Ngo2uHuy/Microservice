using System;
using System.Collections.Generic;
using SharedKernel;

namespace OrderService.Domain.Entities
{
    public enum OrderStatus
    {
        Pending,   // Đang chờ
        Paid,      // Đã thanh toán
        Shipped,   // Đã gửi hàng
        Completed, // Đã hoàn thành (Saga finish)
        Cancelled  // Đã hủy
    }

    /// <summary>
    /// [Pattern] Aggregate Root (Gốc tập hợp)
    /// Dành cho người mới: Hãy coi class Order này là cái "Phong bì mẹ" bọc lại các "Tờ giấy con" (OrderItem).
    /// Khách sửa gì cũng phải đi qua class Order, tuyệt đối không được móc trực tiếp vào bên trong (Bảo đảm nguyên tắc Đóng gói OOP).
    /// [SOLID] Single Responsibility Principle - Nó chỉ chịu trách nhiệm quản lý Đơn Hàng.
    /// </summary>
    public class Order : BaseEntity<Guid>
    {
        // Các thuộc tính (Properties) mà bên ngoài chỉ được Bấm XEM (get), không được tự ý SET (sửa). 
        // Muốn sửa thì phải gọi hàm. (Thỏa mãn tính Đóng Gói - Encapsulation trong OOP)
        public string CustomerId { get; private set; } = null!;
        public OrderStatus Status { get; private set; }
        public decimal TotalAmount { get; private set; }

        // Một đơn hàng có thể có nhiều sản phẩm. 
        // Bắt buộc phải là readonly List để ngăn người khác đập đi xây lại cái List này.
        private readonly List<OrderItem> _items = new();
        
        // IReadOnlyCollection: Tính năng này chỉ phơi cái danh sách ra cho người khác nhìn (Read-only), tuyệt đối cấm chèn món mới vào danh sách này từ bên ngoài.
        public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

        // Cấu trúc trống bắt buộc để làm hài lòng thư viện lưu CSDL (Entity Framework Core)
        protected Order() { }

        // Hàm khởi tạo: Khi gọi `new Order(...)`, hệ thống sẽ chạy vào đây.
        public Order(string customerId)
        {
            Id = Guid.NewGuid(); // Random 1 chuỗi dài ngoằng làm ID tự động
            CustomerId = customerId;
            Status = OrderStatus.Pending; // Mặc định là chờ xử lý
            CreatedAt = DateTime.UtcNow;
        }

        public void AddItem(Guid productId, string productName, decimal unitPrice, int quantity)
        {
            var item = new OrderItem(Id, productId, productName, unitPrice, quantity);
            _items.Add(item);
            CalculateTotal();
        }

        private void CalculateTotal()
        {
            decimal total = 0;
            foreach (var item in _items)
            {
                total += item.UnitPrice * item.Quantity;
            }
            TotalAmount = total;
        }

        public void MarkAsPaid()
        {
            Status = OrderStatus.Paid;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Complete()
        {
            Status = OrderStatus.Completed;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Cancel(string reason)
        {
            Status = OrderStatus.Cancelled;
            UpdatedAt = DateTime.UtcNow;
            // Optionally log reason
        }
    }
}
