FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["LeadsApi.sln", "./"]
COPY ["src/BeTre.Leads.Web/BeTre.Leads.Web.csproj", "src/BeTre.Leads.Web/"]
COPY ["src/BeTre.Leads.Application/BeTre.Leads.Application.csproj", "src/BeTre.Leads.Application/"]
COPY ["src/BeTre.Leads.Domain/BeTre.Leads.Domain.csproj", "src/BeTre.Leads.Domain/"]
COPY ["src/BeTre.Leads.Infrastructure/BeTre.Leads.Infrastructure.csproj", "src/BeTre.Leads.Infrastructure/"]
RUN dotnet restore "src/BeTre.Leads.Web/BeTre.Leads.Web.csproj"

COPY . .
WORKDIR "/src/src/BeTre.Leads.Web"
RUN dotnet publish "BeTre.Leads.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl chromium fonts-liberation fontconfig libfreetype6 \
    && rm -rf /var/lib/apt/lists/* \
    && groupadd --system --gid 1001 crm \
    && useradd --system --uid 1001 --gid crm --no-create-home --shell /usr/sbin/nologin crm \
    && mkdir -p /app/App_Data/attachments /app/logs \
    && chown -R crm:crm /app

COPY --from=build --chown=crm:crm /app/publish .

USER crm

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    BETRE_PDF_BROWSER_PATH=/usr/bin/chromium

EXPOSE 8080
ENTRYPOINT ["dotnet", "BeTre.Leads.Web.dll"]
