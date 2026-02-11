FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

# Option B: CI publishes outputs into publish/preview before building the image.
COPY publish/preview/web/ /app/web/
COPY publish/preview/migrations/ /app/migrations/

# Use CMD so docker-compose can override it for the migrations container.
CMD ["dotnet", "/app/web/Kokenz.Web.dll"]
