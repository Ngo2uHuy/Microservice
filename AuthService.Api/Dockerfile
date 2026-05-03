FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ErpMicroservices.sln ./
COPY SharedKernel/SharedKernel.csproj SharedKernel/
COPY AuthService.Api/AuthService.Api.csproj AuthService.Api/
RUN dotnet restore AuthService.Api/AuthService.Api.csproj
COPY SharedKernel/ SharedKernel/
COPY AuthService.Api/ AuthService.Api/
WORKDIR /src/AuthService.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AuthService.Api.dll"]
