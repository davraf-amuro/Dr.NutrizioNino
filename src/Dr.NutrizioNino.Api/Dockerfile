#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER app
WORKDIR /app
EXPOSE 8080
EXPOSE 8081
EXPOSE 8082

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Prima solo i file che servono al restore (SDK, proprietà comuni, csproj): resta in cache finché non cambiano
COPY ["global.json", "Directory.Build.props", "./"]
COPY ["src/Dr.NutrizioNino.Models/Dr.NutrizioNino.Models.csproj", "src/Dr.NutrizioNino.Models/"]
COPY ["src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj", "src/Dr.NutrizioNino.Api/"]
RUN dotnet restore "./src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj"
COPY . .
WORKDIR "/src/src/Dr.NutrizioNino.Api"
RUN dotnet build "./Dr.NutrizioNino.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Dr.NutrizioNino.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Dr.NutrizioNino.Api.dll"]