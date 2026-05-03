FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ErpMicroservices.sln ./
COPY SharedKernel/SharedKernel.csproj SharedKernel/
COPY InventoryService.Domain/InventoryService.Domain.csproj InventoryService.Domain/
COPY InventoryService.Application/InventoryService.Application.csproj InventoryService.Application/
COPY InventoryService.Infrastructure/InventoryService.Infrastructure.csproj InventoryService.Infrastructure/
COPY InventoryService.Api/InventoryService.Api.csproj InventoryService.Api/
RUN dotnet restore InventoryService.Api/InventoryService.Api.csproj
COPY SharedKernel/ SharedKernel/
COPY InventoryService.Domain/ InventoryService.Domain/
COPY InventoryService.Application/ InventoryService.Application/
COPY InventoryService.Infrastructure/ InventoryService.Infrastructure/
COPY InventoryService.Api/ InventoryService.Api/
WORKDIR /src/InventoryService.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "InventoryService.Api.dll"]
