# The Aronia host (AroniaSite.Cms). Build from the repository root:
#   docker build -f deploy/cms.Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# NuGet audit findings (NU1901-NU1904) stay warnings here, so a new advisory doesn't block a deploy.
ARG BUILD_PROPS="-p:ContinuousIntegrationBuild=true -p:WarningsNotAsErrors=NU1901%3BNU1902%3BNU1903%3BNU1904"
COPY Directory.Build.props Directory.Packages.props ./
COPY AroniaSite.Model/AroniaSite.Model.csproj AroniaSite.Model/packages.lock.json AroniaSite.Model/
COPY AroniaSite.Cms/AroniaSite.Cms.csproj AroniaSite.Cms/packages.lock.json AroniaSite.Cms/
RUN dotnet restore AroniaSite.Cms/AroniaSite.Cms.csproj $BUILD_PROPS
COPY AroniaSite.Model/ AroniaSite.Model/
COPY AroniaSite.Cms/ AroniaSite.Cms/
RUN dotnet publish AroniaSite.Cms/AroniaSite.Cms.csproj -c Release -o /app --no-restore $BUILD_PROPS

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
# Npgsql loads GSSAPI at startup and logs an error without it.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
# Uploads and highlighted code blocks live in volumes mounted here; the image runs as the non-root "app" user.
RUN mkdir -p /data/blobs /data/highlight && chown app:app /data/blobs /data/highlight
ENV Blobs__Root=/data/blobs \
    Highlighting__Directory=/data/highlight \
    ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "AroniaSite.Cms.dll"]
