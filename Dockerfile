# Runs the console app in the browser: ttyd serves a web terminal and starts
# a fresh TradingPlatform process for every visitor.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY TradingPlatform_NL/TradingPlatform_NL.csproj TradingPlatform_NL/
RUN dotnet restore TradingPlatform_NL/TradingPlatform_NL.csproj
COPY TradingPlatform_NL/ TradingPlatform_NL/
RUN dotnet publish TradingPlatform_NL/TradingPlatform_NL.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0
RUN apt-get update \
 && apt-get install -y --no-install-recommends ttyd \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .

ENV TERM=xterm-256color \
    LANG=C.UTF-8 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    Smtp__Username="" \
    Smtp__Password="" \
    PORT=10000

EXPOSE 10000

# -W: let visitors type; -m: cap concurrent sessions; -t: xterm.js client options
CMD ttyd -W -p "$PORT" -m 25 \
    -t titleFixed="TradingPlatform" \
    -t fontSize=15 \
    -t 'fontFamily="Cascadia Mono, Menlo, Consolas, monospace"' \
    -t 'theme={"background":"#0d1117","foreground":"#c8ccd4","cyan":"#3fa7b5","brightCyan":"#5fe1f0","yellow":"#e5c07b","brightYellow":"#ffd76a","green":"#98c379","brightGreen":"#a3e88a","red":"#e06c75","brightRed":"#ff7b85"}' \
    -t disableLeaveAlert=true \
    dotnet TradingPlatform.dll
