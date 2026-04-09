# ---------------------------------------------------------------------------
# Stage 1: build Blazor WASM app
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first to maximise Docker layer cache hit rate
COPY ["src/PetFoodPricing.Client/PetFoodPricing.Client.csproj", "src/PetFoodPricing.Client/"]
COPY ["src/PetFoodPricing.Shared/PetFoodPricing.Shared.csproj", "src/PetFoodPricing.Shared/"]

RUN dotnet restore "src/PetFoodPricing.Client/PetFoodPricing.Client.csproj"

# Copy the rest of the source
COPY . .

WORKDIR "/src/src/PetFoodPricing.Client"
RUN dotnet publish "PetFoodPricing.Client.csproj" \
        -c ${BUILD_CONFIGURATION} \
        -o /app/publish

# ---------------------------------------------------------------------------
# Stage 2: serve static files via nginx
# ---------------------------------------------------------------------------
FROM nginx:alpine AS final

# Remove default nginx static assets
RUN rm -rf /usr/share/nginx/html/*

# Copy Blazor WASM wwwroot output
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html

# Copy custom nginx configuration (SPA routing + compression + caching)
COPY src/PetFoodPricing.Client/nginx.conf /etc/nginx/nginx.conf

EXPOSE 80
