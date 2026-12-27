# 沧泉杖和绯宴孔雀

只覆盖图鉴 03、60 两把武器。游戏内的槽位从零开始，对应 2、59。
在仓库根目录运行。先把环境变量 `EFFEKSEER` 指向 Effekseer 1.80.8 的可执行文件。
构建沿用 Tools/Crest 的骨架和 Tools/SecondLight 的网格写入器，需要 Python、NumPy、SciPy。素模检查还会调用 Node.js 读取孔雀骨架轮廓。

```sh
python3 Tools/Still/forge.py --mode bare
python3 Tools/Still/forge.py --mode body
python3 Tools/Still/forge.py --mode full
python3 Tools/Crest/reopen.py Output/Still-full/Impact.efkpack
python3 Tools/Crest/reopen.py Output/Still-full/Crest.efkpack
```

在 `Output/Still-full/Impact` 或 `Output/Still-full/Crest` 中打开相应的 `.efkefc`。移动工程时保留同目录的 Model、Material 及孔雀角色的 Texture 子目录。
bare 输出动作剪影，body 去掉外围柔光，full 为完整合成。重新生成会覆盖对应的输出目录。

- `strokes.py` 控制各层的网格、节奏、顶点颜色和透明度。每帧以游戏像素为单位采样，局部横轴朝前。
- `material.py` 同时生成可编辑节点图和运行时着色代码。主攻击与命中层不采样图片。四张旧角色部件只用于孔雀本体。
- `Impact.cs` 驱动杖尖和水柱。判定仍取自 SpringPath。孔雀由 `CrestFriend.cs` 读取原有的扫掠端点和指令位置。普攻只表现中央刺击，侧向判定仍可命中。右键首击的下落位置限制在判定半径内。命中层由实际 NPC 受击事件触发。
- `foley.py` 生成两把武器的六个短音效。孔雀第二刺使用专用的 Drivepin，避免改动其他武器的 Lance。

确认效果后执行下列命令。若重新生成了整组原始 Impact 或 Crest 资源，也在最后执行这一步。单独生成的两个 efkpack 只含本次项目，禁止直接覆盖原包。

```sh
python3 Tools/Still/forge.py --mode full --install
python3 Tools/Still/foley.py
```

图鉴录制使用 `Aftertides-Studio` 的 `w3,w60` 和 detail 模式。保留正式录制的 w60.json 以更新 viewer/tracks。同一目录的转向、多仆从或素模测试会覆盖录制结果，应使用独立目录。按正常速度和 0.25 倍速查看全段，复查实际接触帧、回收动作和下一次出手。
