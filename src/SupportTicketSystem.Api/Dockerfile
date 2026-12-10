FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/SupportTicketSystem.Api/SupportTicketSystem.Api.csproj", "src/SupportTicketSystem.Api/"]
COPY ["src/SupportTicketSystem.Core/SupportTicketSystem.Core.csproj", "src/SupportTicketSystem.Core/"]
RUN dotnet restore "src/SupportTicketSystem.Api/SupportTicketSystem.Api.csproj"
COPY . .
WORKDIR "/src/src/SupportTicketSystem.Api"
RUN dotnet build "SupportTicketSystem.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SupportTicketSystem.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SupportTicketSystem.Api.dll"]
