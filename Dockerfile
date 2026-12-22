FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/FIAP.Hackaton.ONG.IdentityAPI.Domain/FIAP.Hackaton.ONG.IdentityAPI.Domain.csproj src/FIAP.Hackaton.ONG.IdentityAPI.Domain/
COPY src/FIAP.Hackaton.ONG.IdentityAPI.Application/FIAP.Hackaton.ONG.IdentityAPI.Application.csproj src/FIAP.Hackaton.ONG.IdentityAPI.Application/
COPY src/FIAP.Hackaton.ONG.IdentityAPI.Infrastructure/FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.csproj src/FIAP.Hackaton.ONG.IdentityAPI.Infrastructure/
COPY src/FIAP.Hackaton.ONG.IdentityAPI.Api/FIAP.Hackaton.ONG.IdentityAPI.Api.csproj src/FIAP.Hackaton.ONG.IdentityAPI.Api/
RUN dotnet restore src/FIAP.Hackaton.ONG.IdentityAPI.Api/FIAP.Hackaton.ONG.IdentityAPI.Api.csproj

COPY src/ src/
RUN dotnet publish src/FIAP.Hackaton.ONG.IdentityAPI.Api/FIAP.Hackaton.ONG.IdentityAPI.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0
ENTRYPOINT ["dotnet", "FIAP.Hackaton.ONG.IdentityAPI.Api.dll"]
