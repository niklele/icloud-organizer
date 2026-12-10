# The Linux test environment: the .NET SDK that global.json pins, plus Perl for ExifTool.
# scripts/dev.sh test-linux builds and runs it, and passes the SDK version from global.json.
ARG DOTNET_SDK_VERSION
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_SDK_VERSION}
RUN apt-get update \
    && apt-get install -y --no-install-recommends perl \
    && rm -rf /var/lib/apt/lists/*
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1
WORKDIR /repo
