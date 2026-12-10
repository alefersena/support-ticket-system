FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/SupportTicketSystem.Web/SupportTicketSystem.Web.csproj", "src/SupportTicketSystem.Web/"]
COPY ["src/SupportTicketSystem.Core/SupportTicketSystem.Core.csproj", "src/SupportTicketSystem.Core/"]
RUN dotnet restore "src/SupportTicketSystem.Web/SupportTicketSystem.Web.csproj"
COPY . .
WORKDIR "/src/src/SupportTicketSystem.Web"
RUN dotnet build "SupportTicketSystem.Web.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SupportTicketSystem.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SupportTicketSystem.Web.dll"]
