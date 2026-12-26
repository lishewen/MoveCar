# MoveCar - 多用户智能挪车通知系统

基于 ASP.NET Core 11.0 + Aspire 构建的多用户智能挪车通知系统。扫码即可通知车主挪车，支持 PushPlus（微信）和 Bark（iOS）双通道推送，保护车主隐私。

## 特性

- **扫码通知** — 扫描挪车二维码，即时推送通知给车主
- **双通道推送** — PushPlus（微信推送）+ Bark（iOS 推送），确保通知到达
- **多用户支持** — 通过环境变量后缀配置多个车主，各自独立
- **位置分享** — 扫码者可分享位置，车主确认后也可分享位置（高德/苹果地图）
- **断点续传** — 30 分钟会话有效期，刷新页面不丢失状态
- **频率限制** — 60 秒内同一用户只能发送一次通知
- **隐私保护** — 不暴露车主手机号，扫码者只能通过系统联系
- **一键部署** — Docker Compose 一键启动，NAS 和云服务器均可使用

## 技术栈

| 组件 | 技术 |
|------|------|
| 运行时 | .NET 11.0 (STS) |
| 框架 | ASP.NET Core 11.0 |
| 编排 | Aspire 17.0 (AppHost + ServiceDefaults) |
| 缓存 | Redis 8 (StackExchange.Redis + Aspire 集成) |
| 可观测性 | OpenTelemetry (Traces + Metrics + Logs) |
| 弹性 | HTTP Resilience (重试/熔断/超时) |
| 服务发现 | Aspire Service Discovery |
| 容器 | Docker + Docker Compose |

## 项目结构

```
MoveCar/
├── MoveCar.sln                           # 解决方案文件
├── Directory.Packages.props              # CPM 集中管理 NuGet 版本
├── Dockerfile                            # 多阶段构建（仅打包 Api）
├── docker-compose.yml                    # 生产部署配置
├── .env.example                          # 环境变量示例
├── .gitignore
│
├── src/
│   ├── MoveCar.AppHost/                  # Aspire 编排入口
│   │   ├── MoveCar.AppHost.csproj
│   │   ├── Program.cs                    # 定义 Redis + API 服务编排
│   │   └── appsettings.json
│   │
│   ├── MoveCar.ServiceDefaults/          # 共享服务配置
│   │   ├── MoveCar.ServiceDefaults.csproj
│   │   └── Extensions.cs                 # AddServiceDefaults 扩展方法
│   │
│   └── MoveCar.Api/                      # 核心 API 项目
│       ├── MoveCar.Api.csproj
│       ├── Program.cs                    # 入口 + DI 配置
│       ├── appsettings.json
│       ├── Models/
│       │   ├── NotifyRequest.cs          # 通知请求模型
│       │   ├── SessionStatus.cs          # 会话状态模型
│       │   ├── UserLocation.cs           # 位置模型
│       │   └── UserConfig.cs             # 用户配置模型
│       ├── Services/
│       │   ├── IRedisService.cs          # Redis 操作接口
│       │   ├── RedisService.cs           # Redis 实现
│       │   ├── IUserConfigService.cs     # 用户配置接口
│       │   ├── UserConfigService.cs      # 环境变量多用户配置
│       │   ├── INotificationService.cs   # 通知服务接口
│       │   ├── PushPlusNotificationService.cs  # PushPlus 微信推送
│       │   ├── BarkNotificationService.cs      # Bark iOS 推送
│       │   └── CoordinateConvertService.cs     # WGS84→GCJ02 坐标转换
│       ├── Controllers/
│       │   ├── PageController.cs         # 页面路由 (/, /qr, /owner-confirm)
│       │   ├── ApiController.cs          # API 路由 (/api/*)
│       │   └── HtmlTemplates.cs          # 内嵌 HTML 模板
│       └── Middleware/
│           └── ExceptionHandlerMiddleware.cs  # 全局异常处理
```

## 快速开始

### 前置条件

- [.NET 11.0 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- Aspire CLI（无需手动安装：首次构建 AppHost 时，.NET SDK 自带的 dnx 会自动获取，约 400 MB，装在用户目录的 .aspire 下）
- Docker & Docker Compose（生产部署）
- 容器运行时（开发时 Aspire 自动管理）

### 开发环境

```bash
# 克隆仓库
git clone https://github.com/nbbk/MoveCar-Docker.git
cd MoveCar

# 启动 Aspire 编排（自动拉起 Redis + API）
dotnet run --project src/MoveCar.AppHost
```

Aspire Dashboard 会自动打开，显示 Redis 和 API 服务的状态、日志、Traces。

### 生产部署（Docker Compose）

```bash
# 复制环境变量文件
cp .env.example .env

# 编辑配置
vim .env
# 必填: EXTERNAL_URL=https://car.yourdomain.com
# 可选: PUSHPLUS_TOKEN=xxx, BARK_URL=xxx, PHONE_NUMBER=xxx

# 一键启动
docker compose up -d
```

服务运行在 `13000` 端口，配合反向代理（Nginx / Lucky / Cloudflare Tunnel）绑定 HTTPS 域名即可。

## 环境变量

### 基础配置

| 变量名 | 必填 | 说明 |
|--------|------|------|
| `EXTERNAL_URL` | 是 | 外网访问域名，必须带 `https://`，末尾不带斜杠 |
| `PORT` | 否 | API 监听端口，默认 `3000`（Docker 内部） |
| `REDIS_URL` | 否 | Redis 连接字符串，默认 `redis://localhost:6379` |
| `HTTP_PROXY` / `HTTPS_PROXY` | 否 | 代理地址，Bark 推送走代理 |

### 默认车主配置

| 变量名 | 说明 |
|--------|------|
| `CAR_TITLE` | 车主称呼或车牌号，如 `京A88888` |
| `PUSHPLUS_TOKEN` | [PushPlus](http://www.pushplus.plus/) 推送 Token |
| `BARK_URL` | [Bark](https://github.com/Finb/Bark) 推送链接，如 `https://api.day.app/yourkey` |
| `PHONE_NUMBER` | 车主手机号（显示为拨打按钮，非必填） |

### 多用户配置

在变量名后加 `_大写用户名` 后缀即可配置额外用户。访问链接加 `?u=用户名` 区分。

```bash
# 用户 zhangsan（访问 /?u=zhangsan）
CAR_TITLE_ZHANGSAN=张三(京A88888)
PUSHPLUS_TOKEN_ZHANGSAN=your_token
BARK_URL_ZHANGSAN=https://api.day.app/yourkey
PHONE_NUMBER_ZHANGSAN=13800138000

# 用户 lisi（访问 /?u=lisi）
CAR_TITLE_LISI=李四(沪B66666)
PUSHPLUS_TOKEN_LISI=your_token
```

## API 接口

### 页面路由

| 路由 | 方法 | 说明 |
|------|------|------|
| `/?u={userKey}` | GET | 挪车通知页面（扫码者看到的） |
| `/qr?u={userKey}` | GET | 二维码生成页面（打印挪车牌） |
| `/owner-confirm?u={userKey}` | GET | 车主确认处理页面 |

### API 路由

| 路由 | 方法 | 说明 |
|------|------|------|
| `/api/notify?u={userKey}` | POST | 发送挪车通知 |
| `/api/check-status?u={userKey}&s={sessionId}` | GET | 查询会话状态 |
| `/api/get-location?u={userKey}` | GET | 获取扫码者位置 |
| `/api/owner-confirm?u={userKey}` | POST | 车主确认处理 |
| `/api/health` | GET | 健康检查（Redis 连接状态） |

### POST /api/notify 请求体

```json
{
  "message": "麻烦挪下车",
  "location": {
    "lat": 23.477,
    "lng": 111.279
  },
  "sessionId": "1715xxxxxxxx_randomstr"
}
```

### POST /api/owner-confirm 请求体

```json
{
  "location": {
    "lat": 23.477,
    "lng": 111.279
  }
}
```

## Redis 数据结构

| Key | TTL | 说明 |
|-----|-----|------|
| `movecar:loc:{userKey}` | 1 小时 | 扫码者位置 + 地图链接 |
| `movecar:status:{userKey}` | 30 分钟 | 会话状态 `{status, sessionId}` |
| `movecar:owner_loc:{userKey}` | 10 分钟 | 车主分享的位置 + 地图链接 |
| `movecar:lock:{userKey}` | 60 秒 | 频率限制锁 |

## Aspire 架构说明

### AppHost（编排入口）

开发时的入口项目，负责：
- 自动拉起 Redis 容器
- 构建并启动 API 项目（按项目路径注册），并注入 Redis 连接信息
- 提供 Aspire Dashboard（服务状态、日志、Traces、Metrics）

```csharp
var builder = DistributedApplication.CreateBuilder(args);
var redis = builder.AddRedis("redis");
builder.AddDotnetProject("movecar-api", "../MoveCar.Api/MoveCar.Api.csproj")
       .WithReference(redis);
builder.Build().Run();
```

### ServiceDefaults（共享配置）

所有 API 项目共享的基础设施配置：
- **OpenTelemetry** — Traces + Metrics + Logs 导出
- **Service Discovery** — 服务间自动发现
- **HTTP Resilience** — 重试、熔断、超时
- **Health Checks** — 健康检查端点

### 生产部署

生产环境不依赖 Aspire AppHost，直接通过 Docker Compose 运行 API + Redis。Aspire 相关的 NuGet 包在运行时不会产生额外开销。

## 坐标转换

系统使用 WGS84 → GCJ02（火星坐标系）转换算法，将浏览器获取的 GPS 坐标转换为中国地图服务（高德、苹果中国）使用的坐标系，确保位置标注准确。

## Bark 推送代理配置

Bark 服务器 (`api.day.app`) 位于海外，国内部分运营商可能拦截。解决方案：

```yaml
environment:
  - HTTP_PROXY=http://192.168.1.X:7890
  - HTTPS_PROXY=http://192.168.1.X:7890
```

## License

MIT
