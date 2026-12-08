FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Gateway/Gateway.Entity/Gateway.Entity.csproj                         Gateway/Gateway.Entity/
COPY Gateway/Gateway.UseCases/Gateway.UseCases.csproj                     Gateway/Gateway.UseCases/
COPY Gateway/Gateway.Infrastructure/Gateway.Infrastructure.csproj         Gateway/Gateway.Infrastructure/
COPY Gateway/Gateway.Web/Gateway.Web.csproj                               Gateway/Gateway.Web/

RUN dotnet restore Gateway/Gateway.Web/Gateway.Web.csproj

COPY Gateway/ Gateway/

RUN dotnet publish Gateway/Gateway.Web/Gateway.Web.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Gateway.Web.dll"]