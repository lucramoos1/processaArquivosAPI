FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY CsvProcessor.Domain/CsvProcessor.Domain.csproj           CsvProcessor.Domain/
COPY CsvProcessor.Application/CsvProcessor.Application.csproj CsvProcessor.Application/
COPY CsvProcessor.Infrastructure/CsvProcessor.Infrastructure.csproj CsvProcessor.Infrastructure/
COPY CsvProcessor.Api/CsvProcessor.Api.csproj                 CsvProcessor.Api/

RUN dotnet restore CsvProcessor.Api/CsvProcessor.Api.csproj

COPY . .

RUN dotnet publish CsvProcessor.Api/CsvProcessor.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "CsvProcessor.Api.dll"]
