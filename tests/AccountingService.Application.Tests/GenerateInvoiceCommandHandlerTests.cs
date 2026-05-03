using System;
using System.Threading;
using System.Threading.Tasks;
using AccountingService.Application.Abstractions;
using AccountingService.Application.Commands;
using AccountingService.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SharedKernel;
using Xunit;

namespace AccountingService.Application.Tests;

public class GenerateInvoiceCommandHandlerTests
{
    [Fact]
    public async Task Handle_adds_invoice_and_saves_unit_of_work()
    {
        var invoiceRepository = new Mock<IInvoiceRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new GenerateInvoiceCommandHandler(
            invoiceRepository.Object,
            unitOfWork.Object,
            NullLogger<GenerateInvoiceCommandHandler>.Instance);

        var orderId = Guid.NewGuid();
        var command = new GenerateInvoiceCommand
        {
            OrderId = orderId,
            CustomerId = "customer-42",
            TotalAmount = 250.5m
        };

        var invoiceId = await handler.Handle(command, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, invoiceId);
        invoiceRepository.Verify(
            r => r.AddAsync(It.Is<Invoice>(i => i.OrderId == orderId && i.CustomerId == "customer-42" && i.TotalAmount == 250.5m),
                It.IsAny<CancellationToken>()),
            Times.Once);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
