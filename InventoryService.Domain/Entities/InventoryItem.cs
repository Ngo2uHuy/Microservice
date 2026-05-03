using System;
using SharedKernel;

namespace InventoryService.Domain.Entities
{
    public class InventoryItem : BaseEntity<Guid>
    {
        public string ProductName { get; private set; } = null!;
        public int AvailableQuantity { get; private set; }

        protected InventoryItem() { }

        // Hàm khởi tạo để nhập hàng mới toanh vào kho
        public InventoryItem(Guid id, string productName, int initialQuantity)
        {
            Id = id;
            ProductName = productName;
            AvailableQuantity = initialQuantity;
        }

        // Hàm trừ kho
        // Dành cho người mới: Tại sao không để "AvailableQuantity -= 5" công khai ở ngoài?
        // Trả lời: Nếu ai cũng được trừ kho ở ngoài, họ có thể lỡ tay trừ kho về số Âm. 
        // Bắt buộc phải thông qua hàm này, ta viết được chữ IF để CHẶN nó lại nếu không đủ hàng (Tính đóng gói OOP bảo vệ vẹn toàn dữ liệu).
        public void DeductQuantity(int quantity)
        {
            if (AvailableQuantity < quantity)
            {
                throw new InvalidOperationException($"Úi, không đủ hàng bán cho cái này: {ProductName}");
            }
            AvailableQuantity -= quantity;
            UpdatedAt = DateTime.UtcNow;
        }

        public void AddQuantity(int quantity)
        {
            AvailableQuantity += quantity;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
