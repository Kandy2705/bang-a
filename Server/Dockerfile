# Đóng gói server để chạy trên mạng. Build từ thư mục gốc của repo:
#   docker build -f Server/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/BangA.Server Server/BangA.Server
COPY Assets/Game/Scripts/Features/Gameplay/Core Assets/Game/Scripts/Features/Gameplay/Core
COPY Assets/Game/Scripts/Features/Online/Shared Assets/Game/Scripts/Features/Online/Shared
RUN dotnet publish Server/BangA.Server -c Release -o /app -p:ServerTfm=net10.0 -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV DOTNET_gcServer=0
USER $APP_UID
ENTRYPOINT ["dotnet", "BangA.Server.dll"]
