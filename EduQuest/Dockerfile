# ---------- build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props NuGet.config global.json EduQuest.sln ./
COPY src/ src/
COPY tests/ tests/
RUN dotnet restore src/EduQuest.Api/EduQuest.Api.csproj
RUN dotnet publish src/EduQuest.Api/EduQuest.Api.csproj -c Release -o /app/publish --no-restore

# ---------- runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/data && chown -R app:app /app/data
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    ConnectionStrings__Default="Data Source=/app/data/eduquest.db"
EXPOSE 8080
VOLUME ["/app/data"]
ENTRYPOINT ["dotnet", "EduQuest.Api.dll"]
