FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FileStoringService/FileStoringService.Entity/*.csproj          FileStoringService/FileStoringService.Entity/
COPY FileStoringService/FileStoringService.UseCases/*.csproj        FileStoringService/FileStoringService.UseCases/
COPY FileStoringService/FileStoringService.Infrastructure/*.csproj  FileStoringService/FileStoringService.Infrastructure/
COPY FileStoringService/FileStoringService.Web/*.csproj             FileStoringService/FileStoringService.Web/

RUN dotnet restore FileStoringService/FileStoringService.Web/FileStoringService.Web.csproj

COPY FileStoringService/ FileStoringService/

RUN dotnet publish FileStoringService/FileStoringService.Web/FileStoringService.Web.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FileStoringService.Web.dll"]