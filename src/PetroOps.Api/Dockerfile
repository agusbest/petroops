FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/PetroOps.Api/PetroOps.Api.csproj src/PetroOps.Api/
RUN dotnet restore src/PetroOps.Api/PetroOps.Api.csproj
COPY src/PetroOps.Api/ src/PetroOps.Api/
RUN dotnet publish src/PetroOps.Api/PetroOps.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "PetroOps.Api.dll"]
