FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /source

RUN apt-get update && apt-get install -y curl && \
    curl -fsSL https://deb.nodesource.com/setup_20.x | bash - && \
    apt-get install -y nodejs && \
    rm -rf /var/lib/apt/lists/*

COPY feedbacker.Application/. ./feedbacker.Application/
COPY feedbacker.Domain/. ./feedbacker.Domain/
COPY feedbacker.Infrastructure/. ./feedbacker.Infrastructure/
COPY feedbacker.Server/. ./feedbacker.Server/
COPY feedbacker.client/. ./feedbacker.client/

WORKDIR /source/feedbacker.Server
RUN dotnet publish feedbacker.Server.csproj -c release -o /app 

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
ENTRYPOINT ["dotnet", "feedbacker.Server.dll"]
