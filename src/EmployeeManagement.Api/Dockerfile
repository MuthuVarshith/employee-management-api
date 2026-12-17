# Build stage: restore and publish against the SDK image.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY *.sln ./
COPY src/EmployeeManagement.Domain/*.csproj src/EmployeeManagement.Domain/
COPY src/EmployeeManagement.Application/*.csproj src/EmployeeManagement.Application/
COPY src/EmployeeManagement.Infrastructure/*.csproj src/EmployeeManagement.Infrastructure/
COPY src/EmployeeManagement.Api/*.csproj src/EmployeeManagement.Api/
COPY tests/EmployeeManagement.Tests/*.csproj tests/EmployeeManagement.Tests/
# Restore before copying the rest, so a code-only change reuses the cached package layer.
RUN dotnet restore

COPY . .
RUN dotnet publish src/EmployeeManagement.Api/EmployeeManagement.Api.csproj -c Release -o /app --no-restore

# Runtime stage: the ASP.NET image only, so the SDK never ships to production.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Run as a non-root user.
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EmployeeManagement.Api.dll"]
