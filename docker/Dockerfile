FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY *.sln ./
COPY src/ src/
COPY tests/ tests/

RUN dotnet restore

RUN dotnet build -c Release --no-restore

RUN dotnet publish src/Bridge.Api/Bridge.Api.csproj -c Release -o /app/publish --no-build

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Bridge.Api.dll"]
