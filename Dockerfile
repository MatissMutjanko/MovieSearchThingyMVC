FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy everything needed for restore in one go so paths stay correct
COPY MovieSearchThingyMVC/ MovieSearchThingyMVC/
COPY MovieSearchThingyMVC.Tests/ MovieSearchThingyMVC.Tests/

# Restore using the .sln in its correct subfolder
WORKDIR /src/MovieSearchThingyMVC
RUN dotnet restore MovieSearchThingyMVC.sln

# Run tests
WORKDIR /src/MovieSearchThingyMVC.Tests
RUN dotnet test --no-restore

# Publish
WORKDIR /src/MovieSearchThingyMVC
RUN dotnet publish -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "MovieSearchThingyMVC.dll"]
