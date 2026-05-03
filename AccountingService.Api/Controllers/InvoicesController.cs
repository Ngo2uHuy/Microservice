using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using AccountingService.Infrastructure.Data;
using AccountingService.Domain.Entities;
using SharedKernel.Responses;

namespace AccountingService.Api.Controllers
{
    [ApiController]
    [Route("api/invoices")]
    [Authorize]
    public class InvoicesController : ControllerBase
    {
        private readonly AccountingDbContext _dbContext;

        public InvoicesController(AccountingDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoices()
        {
            var invoices = await _dbContext.Invoices.OrderByDescending(i => i.CreatedAt).ToListAsync();
            return Ok(ApiResponse<object>.Ok(invoices, "Success"));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetInvoice(Guid id)
        {
            var invoice = await _dbContext.Invoices.FindAsync(id);
            if (invoice == null) return NotFound(ApiResponse<object>.Fail("Invoice not found"));
            return Ok(ApiResponse<object>.Ok(invoice, "Success"));
        }
    }
}
