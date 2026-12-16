
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ServiceB.csproj", "./"]
RUN dotnet restore "ServiceB.csproj"

COPY . .
RUN dotnet publish "ServiceB.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app


ENV ASPNETCORE_HTTP_PORTS=8081
COPY --from=build /app/publish .
EXPOSE 8081

ENTRYPOINT ["dotnet", "ServiceB.dll"]
