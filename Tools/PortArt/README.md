# 喵守灯塔 · 港口矢量原稿

项目直接使用 `Assets/HamsterHoard/Art/Port` 与 `Art/HeartIcon.png` 下的成品。Unity 打开工程或打包无需运行绘图工具。

本版以 SVG 路径和基础几何图形绘制，使用 resvg 栅格化。角色、海景、字标和棋子不依赖外部图片、字体或联网生成服务。

## 改稿与导出

在本目录运行 `npm ci` 安装锁定的绘图依赖。运行 `npm run preview` 将可编辑 SVG 和 PNG 写入项目根目录下的 `Builds/HarborArt`，不会更改游戏。确认后运行 `npm run export` 同步 PNG 到 Unity，保留现有切片和资源引用。

| 原稿 | 内容 |
| --- | --- |
| pen.js | 共用色板、线条、基本形状与变换 |
| captain.js、title.js、cover.js | 八种表情、独立中文字标、封面与应用图标 |
| coast.js、pool.js | 海天、灯塔、瞭望台、港池、木框与航道箭头 |
| pieces.js、shoal.js | 五组棋子共二十枚、四种海怪 |
| marks.js | 九张补给插图、菜单与预告小图、爱心 |

图集坐标取自 Unity 的同名 `.png.meta`。保留切片名称和 ID。新增图标时同步检查 `Config/HoardVisuals.asset` 的绑定，补给与海怪分别按 `Perk` 和 `Neighbor` 的顺序排列。
