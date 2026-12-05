FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/RiadNova.Domain/RiadNova.Domain.csproj src/RiadNova.Domain/
COPY src/RiadNova.Application/RiadNova.Application.csproj src/RiadNova.Application/
COPY src/RiadNova.Infrastructure/RiadNova.Infrastructure.csproj src/RiadNova.Infrastructure/
COPY src/RiadNova.Web/RiadNova.Web.csproj src/RiadNova.Web/

RUN dotnet restore src/RiadNova.Web/RiadNova.Web.csproj

COPY src/ src/

RUN dotnet publish src/RiadNova.Web/RiadNova.Web.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

RUN mkdir -p /app/logs && chown app:app /app/logs

USER app

ENTRYPOINT ["dotnet", "RiadNova.Web.dll"]
