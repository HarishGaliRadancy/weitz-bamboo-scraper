# -------- Stage 1: Build the .NET app --------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /app

# -------- Stage 2: Runtime with Chrome + .NET --------
FROM debian:bullseye-slim

# Install .NET 8 runtime
RUN apt-get update && \
    apt-get install -y wget apt-transport-https && \
    wget https://packages.microsoft.com/config/debian/11/packages-microsoft-prod.deb -O packages-microsoft-prod.deb && \
    dpkg -i packages-microsoft-prod.deb && \
    apt-get update && \
    apt-get install -y dotnet-runtime-8.0

# Install Chrome dependencies
RUN apt-get update && apt-get install -y \
    libglib2.0-0 libnss3 libgconf-2-4 libxi6 libxcomposite1 libxdamage1 libxtst6 \
    libxrandr2 libasound2 libatk1.0-0 libgtk-3-0 libx11-xcb1 libxss1 libcurl4 \
    libvulkan1 fonts-liberation xdg-utils wget unzip gnupg curl && \
    rm -rf /var/lib/apt/lists/*

# Install Chrome browser
RUN curl -sSL https://dl.google.com/linux/linux_signing_key.pub | apt-key add - && \
    sh -c 'echo "deb [arch=amd64] http://dl.google.com/linux/chrome/deb/ stable main" >> /etc/apt/sources.list.d/google-chrome.list' && \
    apt-get update && \
    apt-get install -y google-chrome-stable && \
    rm -rf /var/lib/apt/lists/*

# Set working directory
WORKDIR /app

# Copy the published app from the build stage
COPY --from=build /app .

# Default command
ENTRYPOINT ["dotnet", "WeitzBambooScraper.dll"]
