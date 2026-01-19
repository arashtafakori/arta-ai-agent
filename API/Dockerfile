FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files first to leverage Docker layer caching
COPY arta-ai-agent-service/API/API.csproj arta-ai-agent-service/API/
COPY arta-ai-agent-service/Application/Application.csproj arta-ai-agent-service/Application/
COPY arta-ai-agent-service/Domain/Domain.csproj arta-ai-agent-service/Domain/
COPY arta-ai-agent-service/Infrastructure.InMemory/Infrastructure.InMemory.csproj arta-ai-agent-service/Infrastructure.InMemory/
COPY arta-ai-agent-service/Infrastructure.MongoDB/Infrastructure.MongoDB.csproj arta-ai-agent-service/Infrastructure.MongoDB/

# Copy base projects to allow local builds to include changes in these projects
COPY arta-dotnet-base/ActionFramework/Artasoft.ActionFramework.csproj arta-dotnet-base/ActionFramework/
COPY arta-dotnet-base/Utils/Artasoft.Utils.csproj arta-dotnet-base/Utils/

RUN dotnet restore arta-ai-agent-service/API/API.csproj

# Copy the rest of the source
COPY . .

WORKDIR /src/arta-ai-agent-service/API
RUN dotnet publish API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:10022
EXPOSE 10022
ENTRYPOINT ["dotnet", "API.dll"]
