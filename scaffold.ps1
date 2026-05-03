$ErrorActionPreference = "Stop"

Write-Host "Creating Solution..."
dotnet new sln -n ErpMicroservices

Write-Host "Creating SharedKernel..."
dotnet new classlib -n SharedKernel
dotnet sln add SharedKernel/SharedKernel.csproj

Write-Host "Creating ApiGateway (YARP)..."
dotnet new web -n ApiGateway
dotnet sln add ApiGateway/ApiGateway.csproj

$services = @("OrderService", "InventoryService", "AccountingService", "NotificationService")

foreach ($service in $services) {
    Write-Host "Creating Clean Architecture for $service..."
    
    # Create projects
    dotnet new webapi -n "$service.Api" --use-controllers
    dotnet new classlib -n "$service.Domain"
    dotnet new classlib -n "$service.Application"
    dotnet new classlib -n "$service.Infrastructure"

    # Add to solution
    dotnet sln add "$service.Api/$service.Api.csproj"
    dotnet sln add "$service.Domain/$service.Domain.csproj"
    dotnet sln add "$service.Application/$service.Application.csproj"
    dotnet sln add "$service.Infrastructure/$service.Infrastructure.csproj"

    # Add project references to follow Clean Architecture Dependency Rule
    # API -> Application, Infrastructure
    dotnet add "$service.Api/$service.Api.csproj" reference "$service.Application/$service.Application.csproj"
    dotnet add "$service.Api/$service.Api.csproj" reference "$service.Infrastructure/$service.Infrastructure.csproj"
    
    # Infrastructure -> Application
    dotnet add "$service.Infrastructure/$service.Infrastructure.csproj" reference "$service.Application/$service.Application.csproj"
    
    # Application -> Domain
    dotnet add "$service.Application/$service.Application.csproj" reference "$service.Domain/$service.Domain.csproj"

    # All inner layers can refer to SharedKernel
    dotnet add "$service.Domain/$service.Domain.csproj" reference "SharedKernel/SharedKernel.csproj"
    dotnet add "$service.Application/$service.Application.csproj" reference "SharedKernel/SharedKernel.csproj"
}

Write-Host "Scaffolding Complete!"
