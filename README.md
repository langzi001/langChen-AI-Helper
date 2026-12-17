# AI-Helper

桌面快捷工具面板（百宝箱），C#/.NET WinForms 重构版。

原版为 PowerShell 脚本（`AI-Helper.ps1`），本项目是其 C# 重构，目标：可编译成单文件 `.exe`、可上传 GitHub、架构可扩展。

## 功能

- **工具板块**：符号替换、JSON 格式化、中英文标点互换、时间戳转换、去除转义、去重。
- **AI 配置**：多 AI 服务配置（DeepSeek / new-api 中转站），API Key AES-256 加密存储。
- **AI 分析**：聊天记录 → DeepSeek 生成「群聊日报」→ 本地渲染长图 → 自动复制剪贴板 + 留痕。
- **生活板块**：工作钟（上下班倒计时/距周五/距发薪日/今日已赚）、桌宠。
- **桌宠**：8 只猫（对齐 Clack Clack 阵容）+ 换宠对峙动画 + 键鼠同步（敲键盘浮键名 / 握鼠标跟随）。
- **微信收集**：对接 Moect / wx4 自动导出群聊 + AI 分析。发布包内置绿色 Python 运行时，**解压即用，无需自装 Python**。

## 技术栈

- C# / .NET 8（net8.0-windows）
- WinForms
- System.Text.Json

## 目录结构

```
src/AIHelper/
├── Program.cs              # 入口
├── MainForm.cs             # 主窗体（板块导航）
├── Pages/                  # 各页面（工具/AI配置/工作钟/桌宠/微信收集）
├── Services/               # 业务逻辑（配置加密/AI分析/工具/工作钟/渲染/微信桥接）
├── Pet/                    # 桌宠（窗体/渲染/换宠动画/键鼠钩子）
└── Common/                 # 主题/路径
```

## 构建

```bash
# 调试运行
dotnet run --project src/AIHelper

# 发布单文件自包含 exe（win-x64）
dotnet publish src/AIHelper -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

一键发布（含内置 Python + wx4 内核）：

```powershell
# 1) 组装嵌入式 Python（仅首次需要）
.\build\embed-python.ps1

# 2) 发布：单文件 exe + python/ + wx4/，并打 zip
.\build\publish.ps1
```

## 配置

配置目录随项目（`config/`），**不随仓库提交**。首次运行程序会自动创建 `config/` 目录。

使用方式：把仓库里的 `config.example/` 复制一份改名为 `config/`，再按需填写：

- `config/ai_config.dat` —— AI 配置（key 加密；可直接复制 `config.example/ai_config.example.json` 并改名，填写 API Key 后由程序首次保存时自动加密为 `.dat`）
- `config/clock_config.json` —— 工作钟配置（复制 `clock_config.example.json` 改名即可）
- `config/pet_config.json` —— 桌宠配置（复制 `pet_config.example.json` 改名即可）
- `config/pet_img/` —— 宠物透明 PNG 素材（缺省时桌宠回退为程序内矢量绘制）

> ⚠️ `config/` 含加密密钥与个人 API Key，已在 `.gitignore` 排除，切勿提交。

## 桌宠素材

桌宠使用透明 PNG（8 只猫 × 3 表情），命名规范 `{prefix}_{suffix}.png`：

| 类型 | prefix |
|---|---|
| 黑猫 | black |
| 暹罗猫 | siamese |
| 黄粽子 | orange_tabby |
| 旺财 | wangcai |
| 奶牛猫 | cow |
| 布偶猫 | ragdoll |
| 豹猫 | bengal |
| 狸花猫 | tabby |

表情后缀：`normal` / `angry` / `scared`。

> 注意：Clack Clack 是闭源商业软件，其猫素材受版权保护，不可直接取用。本项目的 `PetRenderer` 在素材缺失时会回退为**程序内矢量绘制**的猫（含敲键盘/握鼠标动画），后续可自行替换为自有版权素材。

## 外部依赖（微信收集）

微信收集依赖 `D:\zht\AI\Moect` 下的 Python 逆向内核（`wx4_bridge.py` / `wx4/` / `wx4_keys.json`）。

- **发布形态**：发布包 = `AI-Helper.exe` + `python/`（内置绿色 Python 43MB）+ `wx4/` + `wx4_bridge.py`。用户解压即用，无需安装 Python。
- **构建流程**：`embed-python.ps1` 从开发机 Python 环境精简复制出最小运行时（psutil + pycryptodomex），`publish.ps1` 将其与 wx4 内核一起打进发布目录。
- 这些组件（Python 运行时、wx4 内核）不进 git，由构建脚本在发布时生成。

## License

MIT
