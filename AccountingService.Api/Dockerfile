FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ErpMicroservices.sln ./
COPY SharedKernel/SharedKernel.csproj SharedKernel/
COPY AccountingService.Domain/AccountingService.Domain.csproj AccountingService.Domain/
COPY AccountingService.Application/AccountingService.Application.csproj AccountingService.Application/
COPY AccountingService.Infrastructure/AccountingService.Infrastructure.csproj AccountingService.Infrastructure/
COPY AccountingService.Api/AccountingService.Api.csproj AccountingService.Api/
RUN dotnet restore AccountingService.Api/AccountingService.Api.csproj
COPY SharedKernel/ SharedKernel/
COPY AccountingService.Domain/ AccountingService.Domain/
COPY AccountingService.Application/ AccountingService.Application/
COPY AccountingService.Infrastructure/ AccountingService.Infrastructure/
COPY AccountingService.Api/ AccountingService.Api/
WORKDIR /src/AccountingService.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AccountingService.Api.dll"]
