using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using AccountingService.Application.Abstractions;
using AccountingService.Domain.Entities;
using SharedKernel;

namespace AccountingService.Application.Commands
{
    public class GenerateInvoiceCommand : IRequest<Guid>
    {
        public Guid OrderId { get; set; }
    public string? CustomerId { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class GenerateInvoiceCommandHandler : IRequestHandler<GenerateInvoiceCommand, Guid>
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<GenerateInvoiceCommandHandler> _logger;

        public GenerateInvoiceCommandHandler(
            IInvoiceRepository invoiceRepository,
            IUnitOfWork unitOfWork,
            ILogger<GenerateInvoiceCommandHandler> logger)
        {
            _invoiceRepository = invoiceRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Guid> Handle(GenerateInvoiceCommand request, CancellationToken cancellationToken)
        {
        var customerId = string.IsNullOrWhiteSpace(request.CustomerId)
            ? "system-saga"
            : request.CustomerId;

        var invoice = new Invoice(request.OrderId, customerId, request.TotalAmount);
            await _invoiceRepository.AddAsync(invoice, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Invoice created successfully for Order: {OrderId}", request.OrderId);
            return invoice.Id;
        }
    }
}
