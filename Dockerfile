FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 3000
ENV ASPNETCORE_URLS=http://+:3000

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Directory.Packages.props", "./"]
COPY ["src/MoveCar.Api/MoveCar.Api.csproj", "src/MoveCar.Api/"]
COPY ["src/MoveCar.ServiceDefaults/MoveCar.ServiceDefaults.csproj", "src/MoveCar.ServiceDefaults/"]
RUN dotnet restore "src/MoveCar.Api/MoveCar.Api.csproj"
COPY . .
WORKDIR "/src/src/MoveCar.Api"
RUN dotnet build "MoveCar.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MoveCar.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MoveCar.Api.dll"]
