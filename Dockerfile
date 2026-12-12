FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar primero los proyectos permite reutilizar la restauración de NuGet.
COPY TAIH_Imagenologia.Domain/TAIH_Imagenologia.Domain.csproj TAIH_Imagenologia.Domain/
COPY TAIH_Imagenologia.Application/TAIH_Imagenologia.Application.csproj TAIH_Imagenologia.Application/
COPY TAIH_Imagenologia.Infraestructura/TAIH_Imagenologia.Infraestructura.csproj TAIH_Imagenologia.Infraestructura/
COPY TAIH_Imagenologia.Api/TAIH_Imagenologia.Api.csproj TAIH_Imagenologia.Api/
COPY external/TAIH_Seguridad/src/TAIH.Seguridad.SecurityLibrary/TAIH.Seguridad.SecurityLibrary.csproj external/TAIH_Seguridad/src/TAIH.Seguridad.SecurityLibrary/
RUN dotnet restore TAIH_Imagenologia.Api/TAIH_Imagenologia.Api.csproj

COPY . .
RUN dotnet publish TAIH_Imagenologia.Api/TAIH_Imagenologia.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN mkdir -p /app/keys && chown "$APP_UID" /app/keys
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DataProtection__KeysPath=/app/keys
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "TAIH_Imagenologia.Api.dll"]
