FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/LibraryManagement.BuildingBlocks/LibraryManagement.BuildingBlocks.csproj", "src/LibraryManagement.BuildingBlocks/"]
COPY ["src/LibraryManagement.Domain/LibraryManagement.Domain.csproj", "src/LibraryManagement.Domain/"]
COPY ["src/LibraryManagement.Application/LibraryManagement.Application.csproj", "src/LibraryManagement.Application/"]
COPY ["src/LibraryManagement.Infrastructure/LibraryManagement.Infrastructure.csproj", "src/LibraryManagement.Infrastructure/"]
COPY ["src/LibraryManagement.Api/LibraryManagement.Api.csproj", "src/LibraryManagement.Api/"]

RUN dotnet restore "src/LibraryManagement.Api/LibraryManagement.Api.csproj"

COPY src/ src/
RUN dotnet publish "src/LibraryManagement.Api/LibraryManagement.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV HttpsRedirection__Enabled=false
ENV Swagger__Enabled=true
ENV Swagger__RedirectRootToSwagger=true

COPY --from=build /app/publish .
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "exec dotnet LibraryManagement.Api.dll --urls http://0.0.0.0:${PORT:-8080}"]
