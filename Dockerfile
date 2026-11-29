FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first so the restore layer is cached until dependencies change.
COPY global.json Pulse.slnx Directory.Build.props Directory.Packages.props ./
COPY src/Pulse.Domain/Pulse.Domain.csproj src/Pulse.Domain/
COPY src/Pulse.Application/Pulse.Application.csproj src/Pulse.Application/
COPY src/Pulse.Infrastructure/Pulse.Infrastructure.csproj src/Pulse.Infrastructure/
COPY src/Pulse.Agent/Pulse.Agent.csproj src/Pulse.Agent/
COPY src/Pulse.Api/Pulse.Api.csproj src/Pulse.Api/
RUN dotnet restore src/Pulse.Api

COPY src/ src/
RUN dotnet publish src/Pulse.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# 10000 is the default port Render expects.
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER app
ENTRYPOINT ["dotnet", "Pulse.Api.dll"]
