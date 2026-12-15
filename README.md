# BIM-AI Studio · Revit 2024

Open-source Revit 2024 modeling plugin with an optional external agent channel.

这是从 [v3.1.0 正式版](https://github.com/zsl95903-ui/BIM-AI-Studio/releases/tag/revit2024-v3.1.0) 拆出的 2024 开发仓库。保留原生 WPF 对话、族库、图纸附件和批量任务。工具实现、事务与 Revit 主线程调度在这里维护。2027 应用继续由 [BIM-AI-Studio-App](https://github.com/zsl95903-ui/BIM-AI-Studio-App) 维护。

## 选择构建

Windows、Revit 2024、.NET SDK 与 .NET Framework 4.8 开发环境。用 PowerShell 在本仓库根目录运行。

```powershell
./build.ps1
./artifacts/standalone/package/Install.ps1
```

独立版无需 Node.js 或通道仓库，不启动外部监听。打开附加模块 → BIM Studio · 2024 → 内嵌建模。本地快捷操作不需要模型密钥，自然语言模型需自行配置。附件摘要和上下文可能发送至所选服务。

需要外部协作时改用以下构建，额外需要 Node.js 22 或更新版本。

```powershell
git clone https://github.com/zsl95903-ui/Industry-Agent-Channel.git ../Industry-Agent-Channel
./build.ps1 -ChannelRoot ../Industry-Agent-Channel
./artifacts/connected/package/Install.ps1
```

两个版本使用相同插件 ID，选择一个安装。关闭 Revit 后运行安装脚本。外部协作 → 复制 MCP 配置，任务写入需在内嵌建模中接收并确认。接入外部 Agent 不要求额外配置内嵌模型。

[工作流与测试边界](WORKFLOW.md) · [本机 Chinese 族库](CHINESE-LIBRARY.md) · [通道协议](https://github.com/zsl95903-ui/Industry-Agent-Channel/tree/main/adapters/revit2024) · [许可](LICENSE)

优先用项目副本测试。提交问题时提供版本、最小复现和脱敏回执，勿上传密钥、客户文件或个人路径。
