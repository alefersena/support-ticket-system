FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/SupportTicketSystem.Worker/SupportTicketSystem.Worker.csproj", "src/SupportTicketSystem.Worker/"]
COPY ["src/SupportTicketSystem.Core/SupportTicketSystem.Core.csproj", "src/SupportTicketSystem.Core/"]
RUN dotnet restore "src/SupportTicketSystem.Worker/SupportTicketSystem.Worker.csproj"
COPY . .
WORKDIR "/src/src/SupportTicketSystem.Worker"
RUN dotnet build "SupportTicketSystem.Worker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SupportTicketSystem.Worker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SupportTicketSystem.Worker.dll"]
