FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FileAnalysisService/FileAnalysisService.Entity/FileAnalysisService.Entity.csproj \
     FileAnalysisService/FileAnalysisService.Entity/
COPY FileAnalysisService/FileAnalysisService.UseCases/FileAnalysisService.UseCases.csproj \
     FileAnalysisService/FileAnalysisService.UseCases/
COPY FileAnalysisService/FileAnalysisService.Infrastructure/FileAnalysisService.Infrastructure.csproj \
     FileAnalysisService/FileAnalysisService.Infrastructure/
COPY FileAnalysisService/FileAnalysisService.Web/FileAnalysisService.Web.csproj \
     FileAnalysisService/FileAnalysisService.Web/

RUN dotnet restore FileAnalysisService/FileAnalysisService.Web/FileAnalysisService.Web.csproj

COPY FileAnalysisService/ FileAnalysisService/

RUN dotnet publish FileAnalysisService/FileAnalysisService.Web/FileAnalysisService.Web.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FileAnalysisService.Web.dll"]