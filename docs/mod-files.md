# Mod 文件与获取方式

管理器从上游获取 [0.4.3-bugfix2](https://github.com/sdli1995/dlssg_for_sm86/releases/tag/0.4.3-bugfix2) 负载。二进制单独下载，上游和 NVIDIA 材料的权利归各自权利人。

## 当前布局

```text
mod/versions/0.4.3-bugfix2/
├─ version.dll
├─ dlssg_sm86.ini
├─ altnative/                   # 上游 alternatives/ 下的五个备用入口
│  ├─ winmm.dll
│  ├─ dbghelp.dll
│  ├─ dinput8.dll
│  ├─ dxgi.dll
│  └─ d3d12.dll
└─ dlssg_sm86/
   ├─ backend/sm86_backend.dll
   ├─ runtime/nvngx_dlssg.dll
   ├─ kernels/fg_kernels.dll
   ├─ xefg/xefg_kernels.dll
   ├─ sr/                       # 仅 Release 完整包包含
   │  ├─ nvngx_dlss.dll
   │  └─ sr_kernels.dll
   └─ rr/                       # 仅 Release 完整包包含
      ├─ nvngx_dlssd.dll
      └─ rr_kernels.dll
```

部署到游戏时只选择**一个**代理，加上 INI 和运行目录；不会复制全部备用入口。

## 获取

首次启动自动下载，之后可点「下载 / 更新 Mod 文件」。两种包均下载约 139 MiB 的 Release ZIP，校验后基础包只安装插帧与 XeSS，完整包另含超分和光线重建。逐文件源仍返回旧 DLL，已停用；可选 `release`、`release-proxy`、`sourceforge` 或 `auto`。

下载与游戏应用分开：先更新本地负载，再选择游戏并应用。已有 310.1 负载保留在 `mod/variants/310.1/`，可本地使用或恢复；0.4.0 已停止提供该构建，管理器不再下载它。

命令行可运行同一下载器：

```powershell
dotnet run --project src/DLSSGManager -c Debug -- --fetch --silent
```

离线导入时，从上游 Release 下载完整 ZIP，再拖入管理器的下载窗口。管理器会校验归档并将负载存入对应的版本目录。

程序优先使用自身旁边的 `mod/`；不可写时使用 `%APPDATA%\DLSSGManager\mod`。源码检出从仓库根目录的 `mod/` 读取。自定义位置可在 `library.json` 的 `ModSourcePath` 中指定。

`altnative/` 也支持用户自行导入的代理。导入文件不由管理器背书，必须自行确认与当前运行目录兼容。

## 校验与恢复

- 所有请求必须为白名单主机上的 HTTPS；重定向逐跳复检。系统代理路径沿用代理感知策略。
- 响应体积有上限，ZIP 解压不能逃出临时目录。
- 官方源、镜像与离线导入均按对应版本的清单校验负载，并验证 DLL 的 Authenticode 签名完整性。NVIDIA 的运行库要求通过 NVIDIA Corporation 签名校验。
- 0.4.3-bugfix2 的项目 DLL 使用已固定的 `85BA66762F851E49148D706915D09026281418E6`。保留 0.4.3 的 `CA221AE4669D95DBECD1A24055C772D66CB5A4AF` 和旧指纹 `D963A96D623B85F67B7B323BEB353CEE90225D40`。
- 校验通过后才发布本地负载。版本与构建分别记在 `.manager-version`、`.manager-build`。

游戏中的运行文件逐一记录路径和哈希。恢复只删除可证明归属的文件，并还原备份；未知文件与无法识别的替换文件保留。删除日志仅清理新版的 `dlssg_sm86/logs/`，不递归删除整个运行目录。
