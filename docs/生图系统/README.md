# 生图系统 · 需求文档

在 AI 助手面板中新增「AI 生图」能力：输入提示词 → 调用云端生图 API → 预览 → 保存。

## 选型结论

日常出图默认走国内、低成本、OpenAI 兼容接口：

| 默认 | 模型 | 价格 |
|---|---|---|
| 首选 | 硅基流动 `Kwai-Kolors/Kolors` | **免费** |
| 备选 | 智谱 `cogview-4` | **¥0.06/张** |

两者均为 OpenAI 兼容 `/images/generations`，复用现有 AI 配置（baseUrl + 加密 key + model）体系。OpenAI `gpt-image-2.x` 作为可选高质量档（按 token 计费，较贵，走中转）。

> 注：OpenAI `dall-e-3`、`gpt-image-1` 已于 2026 年下线，不再使用。

## 文档索引

| 文档 | 内容 |
|---|---|
| [对接文档.md](./对接文档.md) | API 端点、鉴权、请求/响应字段、模型 ID、价格、错误码、接入 checklist |
| [开发文档.md](./开发文档.md) | 架构复用、改动清单、`ImageService`/`ImageGenPage` 代码骨架、异步规范、导航接入、MVP 分期、测试与打包 |

## 核心设计

- **复用**：`DeepSeekService` 服务骨架、`ConfigService` 加密多配置、`AIConfigPage` 控件工厂、`MainForm` 导航、`Theme` 配色。
- **新增**：`Services/ImageService.cs`、`Pages/ImageGenPage.cs`；`AiConfigItem` 加 `imageModel` 字段。
- **纯 HTTP**：无 GPU/Python/本地模型依赖，不破坏单文件 exe。
- **异步不阻塞 UI**：生图 5–30s，全程 `async/await` + 进度提示。

## 状态

- [x] 选型与 API 调研（2026-12-23）
- [x] 对接文档 / 开发文档
- [ ] MVP 编码实现（待启动）

> 价格与模型 ID 核验于 2026-12-23，变动频繁，接入前以官方实时文档为准。