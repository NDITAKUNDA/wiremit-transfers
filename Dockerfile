# Build stage: restore and publish the API with the full .NET SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project file first: this restore layer stays cached until
# the package references change, not on every code edit.
COPY api/api/api.csproj api/api/
RUN dotnet restore api/api/api.csproj

COPY api/api/ api/api/
RUN dotnet publish api/api/api.csproj -c Release -o /app --no-restore

# Runtime stage: only the ASP.NET runtime and the published output, no SDK or sources.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# The aspnet image ships a non-root "app" user.
USER app

ENTRYPOINT ["dotnet", "api.dll"]
