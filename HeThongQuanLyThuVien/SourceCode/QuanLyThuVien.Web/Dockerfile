# Build context: thư mục HeThongQuanLyThuVien (xem docker-compose.yml)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj trước để tận dụng cache của lớp restore.
COPY Directory.Build.props ./
COPY SourceCode/QuanLyThuVien.Domain/QuanLyThuVien.Domain.csproj SourceCode/QuanLyThuVien.Domain/
COPY SourceCode/QuanLyThuVien.Application/QuanLyThuVien.Application.csproj SourceCode/QuanLyThuVien.Application/
COPY SourceCode/QuanLyThuVien.Web/QuanLyThuVien.Web.csproj SourceCode/QuanLyThuVien.Web/
RUN dotnet restore SourceCode/QuanLyThuVien.Web/QuanLyThuVien.Web.csproj

COPY SourceCode/QuanLyThuVien.Domain/ SourceCode/QuanLyThuVien.Domain/
COPY SourceCode/QuanLyThuVien.Application/ SourceCode/QuanLyThuVien.Application/
COPY SourceCode/QuanLyThuVien.Web/ SourceCode/QuanLyThuVien.Web/

RUN dotnet publish SourceCode/QuanLyThuVien.Web/QuanLyThuVien.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "QuanLyThuVien.Web.dll"]
