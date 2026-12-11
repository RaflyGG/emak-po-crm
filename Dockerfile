# STAGE 1: PABRIK (Compile kode pakai .NET 9 SDK)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy .csproj dulu supaya cache NuGet cepat pas rebuild
COPY EmakCrm.Api/EmakCrm.Api.csproj EmakCrm.Api/
RUN dotnet restore EmakCrm.Api/EmakCrm.Api.csproj

# Copy seluruh source code lalu compile versi Release
COPY EmakCrm.Api/ EmakCrm.Api/
RUN dotnet publish EmakCrm.Api/EmakCrm.Api.csproj -c Release -o /app/publish

# STAGE 2: KOTAK RINGAN (Jalankan hasil compile pakai ASP.NET 9 Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "EmakCrm.Api.dll"]