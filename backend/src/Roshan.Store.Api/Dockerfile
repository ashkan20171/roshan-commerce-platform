FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/src/Roshan.Store.Api/Roshan.Store.Api.csproj ./Roshan.Store.Api/
RUN dotnet restore ./Roshan.Store.Api/Roshan.Store.Api.csproj
COPY backend/src/Roshan.Store.Api/ ./Roshan.Store.Api/
WORKDIR /src/Roshan.Store.Api
RUN dotnet publish Roshan.Store.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Roshan.Store.Api.dll"]
