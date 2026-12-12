# Windows 试玩

运行 `Builds/Windows/HamsterHoard.exe`，保留同目录下的文件和子目录。横屏截图在 `Builds/Preview`，其中四种敌人同场的截图来自专用测试波次。

## 操作

| 按键或手势 | 效果 |
| --- | --- |
| 拖动相邻格 | 交换零食或移动装置。横向或纵向三个同级同类可合成，四合、五合会返还步数 |
| 鼠标悬停 | 横屏下查看装置等级、当前属性和用途 |
| 点击曲奇投掷器 | 切换左右朝向，战斗中也能转向 |
| 点击合成后的宝箱 | 在备战时领取步数 |
| F | 战斗中切换正常和双倍速度 |
| Esc | 暂停、继续或关闭当前弹窗 |
| F11 | Windows 独立版切换全屏和窗口 |

## Unity 回归

在编辑器里打开已保存的 `Assets/HamsterHoard/Scenes/HamsterHoard.unity`，退出播放模式。在工程根目录用 PowerShell 写入测试名，编辑器会进入播放模式。测试结束后读取结果文件，首行应为 `OK`。运行同一项前先清除它上一次的结果文件。测试期间保持 Game 视图可见。

```powershell
$mode = 'desktop-run'
$result = "Temp/HoardPlaytest.$mode.result"
if (Test-Path -LiteralPath $result) { Remove-Item -LiteralPath $result }
Set-Content -LiteralPath Temp/HoardPlaytest.request -Value $mode -Encoding ascii
```

| 测试名 | 覆盖内容 |
| --- | --- |
| desktop-menu、menu | 新建、战斗中保存与恢复、音量、退出确认 |
| desktop-run | 教学、拖拽、开战、强化、路障、失守和重开 |
| desktop-guests | 四种敌人同场、倍速、暂停、取消重开 |
| desktop-codex | 主菜单与局内图鉴、切页和滑动 |
| desktop-perks | 发牌、选择锁定、消散和下一天的加成 |
| merge | 三合、四合、五合的动画和音效 |
| narrow | 1080×2362 布局及前两天切换 |
| endless | 用简化的前八天验证无尽模式衔接，检查后续 60 波的生成规则和仓鼠表情 |

## 后续实测

长局数值平衡仍需真人试玩。建议分开记录首次合成所需时间、第一波漏怪数、首次失守天数和玩家能否发现曲奇转向。再检查不同 DPI、多显示器、超宽屏、窗口缩放和休眠恢复。当前测试未覆盖 Steam 客户端、手柄或 Steam Deck。
