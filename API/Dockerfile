FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files first to leverage Docker layer caching
COPY API/API.csproj API/
COPY Application/Application.csproj Application/
COPY Domain/Domain.csproj Domain/
COPY Infrastructure.InMemory/Infrastructure.InMemory.csproj Infrastructure.InMemory/
COPY Infrastructure.PostgreSQL/Infrastructure.PostgreSQL.csproj Infrastructure.PostgreSQL/
# No local Utils project; dependencies restored via NuGet

RUN dotnet restore API/API.csproj

# Copy the rest of the source
COPY . .

WORKDIR /src/API
RUN dotnet publish API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:10022
EXPOSE 10022
ENTRYPOINT ["dotnet", "API.dll"]


