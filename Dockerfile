# syntax=docker/dockerfile:1

# The SDK runs on the build machine's own architecture and cross-publishes for the target one (amd64 or arm64),
# so multi-architecture images build without emulation.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src

COPY . .
# The amd64 and arm64 builds run side by side: one at a time in the shared package cache.
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish Presentation/FamkesMakeupCollection.Presentation.Server/FamkesMakeupCollection.Presentation.Server.csproj \
        --configuration Release \
        --arch $TARGETARCH \
        --self-contained false \
        --output /app \
        -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# The non-root user the .NET images come with.
USER $APP_UID
ENTRYPOINT ["dotnet", "FamkesMakeupCollection.Presentation.Server.dll"]
