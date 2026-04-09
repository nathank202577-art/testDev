# ---------------------------------------------------------------------------
# Stage 1: base runtime image
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

# Run as non-root for security
RUN addgroup --system --gid 1001 appgroup \
    && adduser --system --uid 1001 --ingroup appgroup appuser
USER appuser

# ---------------------------------------------------------------------------
# Stage 2: build
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first to maximise Docker layer cache hit rate
COPY ["src/PetFoodPricing.Server/PetFoodPricing.Server.csproj", "src/PetFoodPricing.Server/"]
COPY ["src/PetFoodPricing.Shared/PetFoodPricing.Shared.csproj", "src/PetFoodPricing.Shared/"]

RUN dotnet restore "src/PetFoodPricing.Server/PetFoodPricing.Server.csproj"

# Copy the rest of the source
COPY . .

WORKDIR "/src/src/PetFoodPricing.Server"
RUN dotnet build "PetFoodPricing.Server.csproj" \
        --no-restore \
        -c ${BUILD_CONFIGURATION} \
        -o /app/build

# ---------------------------------------------------------------------------
# Stage 3: publish
# ---------------------------------------------------------------------------
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "PetFoodPricing.Server.csproj" \
        --no-build \
        -c ${BUILD_CONFIGURATION} \
        -o /app/publish \
        /p:UseAppHost=false

# ---------------------------------------------------------------------------
# Stage 4: final runtime image
# ---------------------------------------------------------------------------
FROM base AS final
WORKDIR /app
COPY --from=publish --chown=appuser:appgroup /app/publish .
ENTRYPOINT ["dotnet", "PetFoodPricing.Server.dll"]
