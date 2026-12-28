# https://hub.docker.com/_/microsoft-dotnet
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY *.sln .
COPY feedbacker.Application/*.csproj ./feedbacker.Application/
COPY feedbacker.client/*.csproj ./feedbacker.client/
COPY feedbacker.Domain/*.csproj ./feedbacker.Domain/
COPY feedbacker.Infrastructure/*.csproj ./feedbacker.Infrastructure/
COPY feedbacker.Server/*.csproj ./feedbacker.Server/

RUN dotnet restore

COPY feedbacker.Application/. ./feedbacker.Application/
COPY feedbacker.client/. ./feedbacker.client/
COPY feedbacker.Domain/. ./feedbacker.Domain/
COPY feedbacker.Infrastructure/. ./feedbacker.Infrastructure/
COPY feedbacker.Server/. ./feedbacker.Server/

WORKDIR /source/feedbacker.Server
RUN dotnet publish -c release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
ENTRYPOINT ["dotnet", "feedbacker.Server.dll"]
