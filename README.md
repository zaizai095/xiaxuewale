# 🐸 下雪蛙了 · XiaXueWaLe

> 一群奶蛙从天上掉下来，落在你的窗口、任务栏和屏幕边上。
> 用鼠标搓一搓，它们会团成球；三只叠在一起，就变出一只戴红围巾的奶蛙雪人。

Windows 桌面小玩意，纯 Win32 + GDI 手写渲染，**单文件、免安装、零依赖**（只会向作者的小后台报个到，见下方「联网说明」）。

![效果预览](docs/preview.jpg)

<p align="center"><i>左边两只戴红围巾的奶蛙雪人，右边一排由小到大的奶蛙球</i></p>

---

## 🎁 下载

| | |
|---|---|
| **Windows（免安装）** | 到 [Releases](../../releases/latest) 下载 `XiaXueWaLe-v1.0.0-win64.exe`（就是「下雪蛙了」），双击就能跑 |
| **体积** | 约 66 MB（.NET 8 自包含单文件，机器上不需要装 .NET） |
| **系统** | Windows 10 / 11，64 位 |

第一次打开时如果被 SmartScreen 拦下：**更多信息 → 仍要运行**。程序没有签名证书，但不联网、不写注册表启动项。

---

## ✨ 能玩什么

- **看奶蛙雨**：奶蛙一层层从屏幕顶飘下来，慢慢堆在窗口顶边、任务栏和屏幕底部，堆高了会往下滑
- **拖窗口**：窗口一挪，顶上那层奶蛙就哗啦啦滑掉
- **搓球**：鼠标在奶蛙堆上左右划，不用点，它们会滚成一只圆滚滚的奶蛙球
- **推球**：把一只球推去撞另一只
- **抱球**：左键按住球，可以拎着满屏跑
- **堆雪人**：三只球叠起来，会合体成一只戴红围巾的奶蛙雪人 ⛄
- **彩灯**：菜单里打开，一串小灯会晃悠着挂上去
- **托盘菜单**（右下角托盘里的奶蛙图标）：

  | 菜单项 | 说明 |
  |---|---|
  | 暂停奶蛙雨 / 继续奶蛙雨 | 停一下，桌面干净点 |
  | 奶蛙量 → 少 / 中 / 多 | 120 / 260 / 500 只 |
  | 彩灯 ✨ | 挂灯串 |
  | 清空奶蛙 | 一键清屏 |
  | 怎么玩 | 再弹一次玩法引导 |
  | 退出 | 关掉 |

设置会记在 `%APPDATA%\XiaXueWaLe\settings.txt`，下次打开还是你上次的样子。

---

## 🛠️ 自己编译

需要 [.NET 8 SDK](https://dotnet.microsoft.com/download)，然后在仓库根目录：

```powershell
cd windows
dotnet publish WinterIsComing.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ..\out
```

产物是 `out\XiaXueWaLe.exe`（就是发布出去的那个 `下雪蛙了.exe`，改个名而已）。

源码结构：

```
windows/
  Program.cs          # 全部逻辑：窗口、粒子、物理、碰撞、绘制、托盘菜单（Win32 直调 + GDI）
  Sprites.cs          # 生成出来的贴图数据（预乘 alpha 的位图数组，64 万字符，别手改）
  WinterIsComing.csproj
tools/
  gen2.ps1            # 从原图生成贴图：抠白底 + 反白边 + 预乘 alpha → 写出 Sprites.cs
  make_icon.py        # 从白底 PNG 生成多尺寸 app.ico（16/24/32/48/64/128/256）
  GenSprites.ps1      # 初版贴图脚本（历史）
  patch*.ps1          # 历史改码脚本
assets/
  app.ico             # 程序图标（已通过 csproj 的 ApplicationIcon 编进 exe）
  icon-source.png     # 图标原始素材（白底）
```

### 换自己的贴图

`tools/gen2.ps1` 负责把白底 PNG/JPG 处理成贴图，主要做四件事：

1. 贴边的一圈像素直接削掉，把背景残留的白边吃掉；
2. 把内侧颜色往外扩 6px，避免缩放采样时又混进白色；
3. 宽松的背景判定（`max>238 & sat<=18` 等），连柔和投影一起判成背景；
4. 只保留最大的连通块，去掉投影碎片和水印。

图片路径和输出文件名在脚本顶部改，改完跑一遍 `gen2.ps1`，再重新编译即可。

---

## 📡 联网说明

程序**不做别的事，只连作者自己的小后台**：

- 打开时报一次「打开了」，之后每 5 分钟报一次心跳（时长统计用）
- 报的内容只有：一个随机生成的设备号、版本号、系统版本、屏幕分辨率。没有用户名、没有账号、不上传任何文件
- 启动时查一次线上版本，有新版本会弹窗问你要不要下载（作者勾了「强制更新」才会强制退出）
- 弹窗是程序自己画的小卡片，跟界面同一套深色配色，不是系统 MessageBox；卡片打开时雪花会自动定住

![更新提示](docs/update-dialog.png)
- 网络不通、后台挂了，全部静默忽略，不影响下奶蛙

想换成自己的后台：在 `%APPDATA%\XiaXueWaLe\settings.txt` 里加一行 `server=http://你的地址` 就行（接口见 `windows/Net.cs`）。

---

## 🙏 致谢

本项目是 [**yike-shi / WINTER_IS_COMING**](https://github.com/yike-shi/WINTER_IS_COMING) 的 Windows 端二改：

- 原始创意、雪花粒子系统、堆雪/滚球/堆雪人的手感全部来自原作者 [Shi Yike](https://github.com/yike-shi)；
- 在此基础上做了：全部贴图换成奶蛙（雪花、胖蛙、奶蛙球、雪人四组）、任意尺寸双线性绘制、整只雪人贴图、界面与菜单中文化、配置目录改名 `XiaXueWaLe`。

如果喜欢这个玩法，请也给原仓库点个 star ⭐

## 📄 License

[MIT](LICENSE) · 原始版权归 Shi Yike 所有，二改部分同样以 MIT 发布。
