FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5050

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore "src/Citrine.API/Citrine.API.csproj"
WORKDIR "/src/src/Citrine.API"
RUN dotnet build "Citrine.API.csproj" -c Release -o /app/build
RUN dotnet publish "Citrine.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Citrine.API.dll"]
