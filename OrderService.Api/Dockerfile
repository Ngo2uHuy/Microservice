# Build context: repository root (see Jenkinsfile: docker build ... -f OrderService.Api/Dockerfile .)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ErpMicroservices.sln ./
COPY SharedKernel/SharedKernel.csproj SharedKernel/
COPY OrderService.Domain/OrderService.Domain.csproj OrderService.Domain/
COPY OrderService.Application/OrderService.Application.csproj OrderService.Application/
COPY OrderService.Infrastructure/OrderService.Infrastructure.csproj OrderService.Infrastructure/
COPY OrderService.Api/OrderService.Api.csproj OrderService.Api/
RUN dotnet restore OrderService.Api/OrderService.Api.csproj
COPY SharedKernel/ SharedKernel/
COPY OrderService.Domain/ OrderService.Domain/
COPY OrderService.Application/ OrderService.Application/
COPY OrderService.Infrastructure/ OrderService.Infrastructure/
COPY OrderService.Api/ OrderService.Api/
WORKDIR /src/OrderService.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OrderService.Api.dll"]
