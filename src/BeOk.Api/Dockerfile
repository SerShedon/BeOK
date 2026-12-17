FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY src/BeOk.Api/BeOk.Api.csproj src/BeOk.Api/
RUN dotnet restore src/BeOk.Api/BeOk.Api.csproj
COPY src/BeOk.Api/ src/BeOk.Api/
RUN dotnet publish src/BeOk.Api/BeOk.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "BeOk.Api.dll"]
