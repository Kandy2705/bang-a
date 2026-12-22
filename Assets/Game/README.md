# Bằng Á: chơi với bot (Unity)

Bố cục theo Solitaire Classic: code ở `Scripts`, hình/âm thanh/prefab/scene ở `Bundles`, kiểm thử ở `Tests`.

## Chạy thử
1. Mở project. Lần đầu, công cụ `Scripts/Editor/BangABuilder.cs` sẽ tự dựng mọi thứ (nhập TMP Essentials, cài hình, font, atlas, prefab, scene).
   Nếu không thấy nó chạy: menu **Bằng Á > Dựng lại toàn bộ (prefab, atlas, scene)**.
2. Mở `Bundles/Scenes/Gameplay.unity` (hoặc **Bằng Á > Mở scene Gameplay**) rồi bấm Play.
3. Phím: Enter bắt đầu, Space kêu Á, P/Esc tạm dừng. Trên điện thoại có nút Á.

## Thư mục
```
Assets/Game
├─ Scripts                      (Game.asmdef, namespace theo thư mục)
│  ├─ App/GameEntry.cs           điểm khởi động scene, nối các dịch vụ
│  ├─ Foundation
│  │  ├─ UI/  BaseUI, UIManager.ShowView, UIAssetsSO, Enums/EAssetUI, Common/(ChunkyButton, PressArea)
│  │  ├─ Audio/ SfxService, AudioConfigSO
│  │  └─ Tween/ Tweener (thay PrimeTween vì project chưa cài)
│  ├─ Features/Gameplay
│  │  ├─ Core/  Rules, Bots (luật thuần C#, Game.Core.asmdef, không dùng UnityEngine)
│  │  ├─ Data/  GameSettings (PlayerPrefs)
│  │  ├─ SOs/   GameplayConfigSO (màu, tên bot, mốc điểm)
│  │  ├─ Views/ BoardView, PlayerView, TimerView, BangFx/ShoutFx/FloatText
│  │  ├─ UI/<Tên>UI/  SetupUI (+ToggleRow), PlayUI, PauseUI, ResultUI (+RankItemView)
│  │  └─ GameplayController.cs (+ .Debug.cs cho kiểm thử)
│  └─ Editor/BangABuilder.cs     dựng prefab, atlas, SO, scene
├─ Bundles
│  ├─ Scenes/Gameplay.unity
│  ├─ Gameplay/Arts/Atlas/{Gameplay,Board,Characters}/*.png + atlas_gameplay, atlas_board, atlas_characters
│  ├─ Gameplay/Prefabs/ PlayerView, BoardView, TimerView, Fx/*
│  ├─ UI/Common/{Arts/Common, Prefabs/Elements/Button}
│  ├─ UI/<Tên>UI/{Arts/Atlas/<Tên>UI, Prefabs/<Tên>UI.prefab}
│  ├─ Config/{UI/UIAssets, Gameplay/GameplayConfig, Audio/AudioConfig}.asset
│  ├─ Audio/SFX/*.wav (8 tiếng Bang, 10 tiếng Á, sai, đúng, thắng, tích tắc)
│  ├─ Audio/Music/bgm_main_loop.wav (nhạc nền, tự vặn nhỏ khi đồng hồ bấm Á chạy)
│  └─ Fonts/Origin/Baloo2-ExtraBold.ttf (+ SDF tạo bởi builder)
└─ Tests/{EditMode (luật), PlayMode (chơi trọn một ván)}
```

Tên hình theo quy ước Solitaire: `btn_`, `ico_`, `cont_`, `bg_`, `fx_`, `char_`, `deco_`; hình co giãn 9 phần có đuôi `_9slice`.

## Sửa giao diện
- Prefab là file thật: mở và chỉnh trực tiếp trong Unity.
- Lưu ý: **Bằng Á > Dựng lại toàn bộ** sẽ ghi đè prefab theo code của builder. Khi đã chỉnh tay thì đừng chạy lại menu đó (hoặc sửa luôn trong builder).
- Thay hình tạm bằng hình thật: ghi đè file PNG cùng tên, prefab tự nhận.

## Nhân vật
15 nhân vật (Bi, Thỏ, Cáo, Vịt, Mèo, Gấu, Gấu Trúc, Heo, Ếch, Cún, Chuột, Cánh Cụt, Khỉ, Hổ, Na) nằm ở
`Bundles/Gameplay/Arts/Atlas/Characters`, mỗi con 2 hình: `char_<id>_normal.png` (ngồi) và `char_<id>_yell.png` (hét Á).
Tay là hình trắng `char_hand.png` tô theo màu từng nhân vật; tư thế cầm súng và giơ hai tay do PlayerView ráp từ các phần đó.
Danh sách nhân vật, màu áo, màu tay nằm trong `Config/Gameplay/GameplayConfig.asset` (sửa được trong Inspector).

## Vẽ lại hình và âm thanh
- Nhân vật: `Tools/CharGen` (Node + Playwright), vẽ theo đúng nét SVG của mockup:
  `cd Tools/CharGen && node render.mjs ../..`
- Hình UI, hiệu ứng, âm thanh, nhạc nền: `Tools/ArtGen` (.NET 8):
  `cd Tools/ArtGen && dotnet run -- ../..`

## Khác với Solitaire
Solitaire dùng VContainer, UniTask, PrimeTween, Addressables và gói riêng sun.ui. Project này chưa cài các gói đó
(cần sửa Packages/manifest.json), nên GameEntry nối dịch vụ bằng tay, UIManager tạo prefab từ UIAssets, Tweener thay PrimeTween.
Cấu trúc thư mục và tên lớp đã giữ giống để sau này chuyển sang dễ.
