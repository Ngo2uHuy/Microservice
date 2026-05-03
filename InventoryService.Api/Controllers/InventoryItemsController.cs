using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using InventoryService.Infrastructure.Data;
using InventoryService.Domain.Entities;
using SharedKernel.Responses;

namespace InventoryService.Api.Controllers
{
    [ApiController]
    [Route("api/inventory")]
    [Authorize]
    public class InventoryItemsController : ControllerBase
    {
        private readonly InventoryDbContext _dbContext;

        public InventoryItemsController(InventoryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> GetInventory()
        {
            var items = await _dbContext.InventoryItems.ToListAsync();
            return Ok(ApiResponse<object>.Ok(items, "Success"));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddItem([FromBody] AddItemRequest request)
        {
            var item = new InventoryItem(Guid.NewGuid(), request.ProductName, request.InitialQuantity);
            _dbContext.InventoryItems.Add(item);
            await _dbContext.SaveChangesAsync();

            return Ok(ApiResponse<object>.Ok(item, "Item added successfully"));
        }

        [HttpPut("{id}/add")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddStock(Guid id, [FromBody] int quantity)
        {
            var item = await _dbContext.InventoryItems.FindAsync(id);
            if (item == null) return NotFound(ApiResponse<object>.Fail("Item not found"));

            item.AddQuantity(quantity);
            await _dbContext.SaveChangesAsync();

            return Ok(ApiResponse<object>.Ok(item, "Stock added"));
        }

        public class AddItemRequest
        {
            public string ProductName { get; set; } = string.Empty;
            public int InitialQuantity { get; set; }
        }
    }
}
