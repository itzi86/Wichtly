FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Wichtly.Core/Wichtly.Core.csproj Wichtly.Core/
COPY Wichtly.Api/Wichtly.Api.csproj Wichtly.Api/
RUN dotnet restore Wichtly.Api/Wichtly.Api.csproj
COPY Wichtly.Core/ Wichtly.Core/
COPY Wichtly.Api/ Wichtly.Api/
RUN dotnet publish Wichtly.Api/Wichtly.Api.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "Wichtly.Api.dll"]
