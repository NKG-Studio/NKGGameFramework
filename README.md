![NKGGameFramework 架构概念图：通用 C# 核心通过适配层连接不同游戏引擎，图标示意扩展方向，不代表已提供完整适配](docs/assets/concept.webp)

# NKGGameFramework

用 C# 编写不依赖特定引擎的游戏逻辑。核心提供 ECS、事件、状态机、技能与 Buff、行为树和 GOAP，支持在浏览器里查看运行状态、回放快照。

## 安装与使用

安装 .NET 10 SDK 和 Git，在仓库根目录拉取子模块，启动基础示例：

```sh
git submodule update --init --recursive
dotnet run --project samples/NKGGameFramework.Sampler
```

要看调试面板，保持示例运行，安装 Node.js 22.12 或更高版本，在仓库根目录另开终端：

```sh
cd src/NKGGameFramework.Hosting.Web
npm install
npm run dev
```

打开终端显示的地址（默认 `http://127.0.0.1:5173`）。试用技能系统时，把第一个终端的启动命令换成 `dotnet run --project samples/NKGGameFramework.SkillSystemSampler`，第二个终端改用 `npm run dev:skill`。

接入自己的项目时，引用 [NKGGameFramework 主项目](src/NKGGameFramework/NKGGameFramework.csproj)，由宿主驱动 `RuntimeContext.Update`。Unity 和 Godot 项目提供接入契约，资源加载、场景切换等具体操作由宿主实现。
