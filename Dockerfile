# syntax=docker/dockerfile:1

# Build stage: full SDK image, used only to compile and publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Copy only the files needed for restore first, so Docker can cache the
# restored packages and skip this layer when only source code changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/JamRoomBooking.Api/JamRoomBooking.Api.csproj src/JamRoomBooking.Api/
RUN dotnet restore src/JamRoomBooking.Api/JamRoomBooking.Api.csproj

COPY src/ src/
RUN dotnet publish src/JamRoomBooking.Api/JamRoomBooking.Api.csproj \
    --configuration Release --no-restore --output /app

# Runtime stage: small ASP.NET Core runtime image, no SDK or source code.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# The base image ships a non-root user; do not run the app as root.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "JamRoomBooking.Api.dll"]
