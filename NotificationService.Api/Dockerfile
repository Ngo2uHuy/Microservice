FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ErpMicroservices.sln ./
COPY SharedKernel/SharedKernel.csproj SharedKernel/
COPY NotificationService.Domain/NotificationService.Domain.csproj NotificationService.Domain/
COPY NotificationService.Application/NotificationService.Application.csproj NotificationService.Application/
COPY NotificationService.Infrastructure/NotificationService.Infrastructure.csproj NotificationService.Infrastructure/
COPY NotificationService.Api/NotificationService.Api.csproj NotificationService.Api/
RUN dotnet restore NotificationService.Api/NotificationService.Api.csproj
COPY SharedKernel/ SharedKernel/
COPY NotificationService.Domain/ NotificationService.Domain/
COPY NotificationService.Application/ NotificationService.Application/
COPY NotificationService.Infrastructure/ NotificationService.Infrastructure/
COPY NotificationService.Api/ NotificationService.Api/
WORKDIR /src/NotificationService.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "NotificationService.Api.dll"]
