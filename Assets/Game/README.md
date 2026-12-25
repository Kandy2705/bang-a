# Bằng Á: chơi với bot (Unity)

Bố cục theo Solitaire Classic: code ở `Scripts`, hình/âm thanh/prefab/scene ở `Bundles`, kiểm thử ở `Tests`.

## Chạy thử
1. Mở project. Lần đầu, công cụ `Scripts/Editor/BangABuilder.cs` sẽ tự dựng mọi thứ (nhập TMP Essentials, cài hình, font, atlas, prefab, scene).
   Nếu không thấy nó chạy: menu **Bằng Á > Dựng lại toàn bộ (prefab, atlas, scene)**.
2. Mở `Bundles/Scenes/Gameplay.unity` (hoặc **Bằng Á > Mở scene Gameplay**) rồi bấm Play.
3. Phím: Enter bắt đầu, Space kêu Á (Bằng Á), mở khiên (Bom), kéo dây đúng nhịp (Kéo co), A/D (hoặc ←/→, </>) chuyền bom sang trái/phải, P/Esc tạm dừng. Điện thoại có nút Á và hai nút chuyền bom trên màn hình (`Features/MiniGames/Controls.cs`; xem trong Unity thì đổi khung Game sang Simulator).

## Thư mục
```
Assets/Game
├─ Scripts                      (Game.asmdef, namespace theo thư mục)
│  ├─ App/GameEntry.cs           điểm khởi động scene, nối các dịch vụ
│  ├─ Foundation
│  │  ├─ UI/  BaseUI, UIManager.ShowView, UIAssetsSO, Enums/EAssetUI, Common/(ChunkyButton, PressArea)
│  │  ├─ Audio/ SfxService, AudioConfigSO
│  │  ├─ Assets/ ResourcePath (ô kéo thả chỉ lưu đường dẫn), AssetRelease (trả RAM)
│  │  └─ Tween/ Tweener (thay PrimeTween vì project chưa cài)
│  ├─ Features/MiniGames        khung chung: MiniGameSO, MiniGameCatalogSO, MiniGame, MiniGameLoader
│  ├─ Features/Party            chơi theo màn: luật chơi, giới thiệu màn, kết quả màn, bị loại, người thắng
│  ├─ Features/BangA, BombPass, TugOfWar   mỗi trò một thư mục
│  ├─ Features/Gameplay
│  │  ├─ Core/  Rules, Bots (luật thuần C#, Game.Core.asmdef, không dùng UnityEngine)
│  │  ├─ Data/  GameSettings (PlayerPrefs)
│  │  ├─ SOs/   GameplayConfigSO (màu, tên bot, mốc điểm)
│  │  ├─ Views/ BoardView, PlayerView, TimerView, BangFx/ShoutFx/FloatText
│  │  ├─ UI/<Tên>UI/  SetupUI (+ToggleRow), PlayUI, PauseUI
│  │  └─ GameplayController.cs (+ .Online.cs): phòng chơi, không biết luật trò nào
│  └─ Editor/BangABuilder.cs     dựng prefab, atlas, SO, scene
├─ Bundles
│  ├─ Scenes/Gameplay.unity
│  ├─ Gameplay/Arts/Atlas/{Gameplay,Board,Characters}/*.png + atlas_gameplay, atlas_board, atlas_characters
│  ├─ Gameplay/Resources/Characters/<id>.asset (hình cả người từng con, chỉ nạp con đang ngồi trong ván)
│  ├─ MiniGames/<Trò>/Resources/MiniGames/ prefab màn chơi, chỉ nạp khi chơi
│  ├─ Gameplay/Prefabs/ PlayerView, BoardView, TimerView, Fx/*
│  ├─ UI/Common/{Arts/Common, Prefabs/Elements/Button}
│  ├─ UI/<Tên>UI/{Arts, Prefabs, Resources/UI}: OnlineUI (màn chính, phòng chờ, hộp thông báo), SetupUI (luật chơi), RoundUI (giới thiệu, kết quả màn, bị loại), ReactionUI (người xem thả cảm xúc),
│  │     PlayUI, PauseUI, ResultUI (người thắng). Resources/UI là các màn chỉ nạp lúc mở
│  ├─ Config/MiniGames/ MiniGameCatalog + mỗi trò một file
│  ├─ Config/{UI/UIAssets, Gameplay/GameplayConfig, Audio/AudioConfig}.asset
│  ├─ Audio/SFX/*.wav (8 tiếng Bang, 10 tiếng Á, sai, đúng, thắng, tích tắc)
│  ├─ Audio/Music/bgm_main_loop.wav (nhạc nền, tự vặn nhỏ khi đồng hồ bấm Á chạy)
│  └─ Fonts/Origin/Baloo2-ExtraBold.ttf (+ SDF tạo bởi builder)
└─ Tests/{EditMode (luật), PlayMode (chơi trọn một ván)}
```

Tên hình theo quy ước Solitaire: `btn_`, `ico_`, `cont_`, `bg_`, `fx_`, `char_`, `deco_`; hình co giãn 9 phần có đuôi `_9slice`.

## Thêm một trò mới
1. Prefab màn chơi để ở `Bundles/MiniGames/<Trò>/Resources/MiniGames/`, gốc prefab gắn một lớp con của `MiniGame` (xem `BombPassGame`).
   Hình, tiếng riêng của trò chỉ gán trong prefab này. Gán ở scene, `AudioConfig` hay `GameplayConfig` là chúng sẽ nằm trong RAM suốt.
2. Chuột phải > Create > Game > Mini Game > Trò chơi, để ở `Bundles/Config/MiniGames`: điền số, tên, số người, trang Cách chơi, kéo prefab vào ô Màn chơi, hình vào ô Icon.
3. Kéo file đó vào `MiniGameCatalog`. Màn Luật chơi tự có thêm thẻ trò này.
4. Server: thêm số, tên, số người ít nhất và nhiều nhất vào `PartyGames` (`Gameplay/Core/Party.cs`), luật và trọng tài ở `Gameplay/Core`,
   nhánh vào màn trong `Server/BangA.Server/Room.Party.cs`. Số người trong `MiniGameSO` phải khớp (có test kiểm tra).
5. Trò phải biết loại đúng một người mỗi màn. Màn giới thiệu, kết quả, bị loại và người thắng dùng chung, lấy tên và hình từ `MiniGameSO`.
6. `Ctx.Me` là -1 khi người chơi đã bị loại và đang xem: đừng cho bấm.

Màn chơi được tạo khi vào màn và bị huỷ khi hết màn hoặc rời phòng, nên không giữ gì trong đó cho màn sau.

## Sửa giao diện
- Prefab là file thật: mở và chỉnh trực tiếp trong Unity.
- Lưu ý: **Bằng Á > Dựng lại toàn bộ** sẽ ghi đè prefab theo code của builder (trừ các màn trong `UI`, chỉ sửa tay; `OnlineUI` ghép từ các prefab trong `UI/OnlineUI/Prefabs`, muốn chỉnh thì mở đúng prefab ở đó). Khi đã chỉnh tay thì đừng chạy lại menu đó (hoặc sửa luôn trong builder).
- Thay hình tạm bằng hình thật: ghi đè file PNG cùng tên, prefab tự nhận.

## Nhân vật
15 nhân vật. Ảnh đầu `char_<id>_avatar.png` ở `Bundles/Gameplay/Arts/Atlas/Characters` (luôn nạp sẵn).
Hình cả người ở `Bundles/Gameplay/Arts/Textures/Characters`, để rời từng file để nạp riêng từng con: `_idle` (ngồi), `_aa` (giơ tay),
`_shooter` và `_aim_*` (cầm súng, chỉ Bằng Á dùng). Hình thắng cầm súng `_win` ở `Bundles/MiniGames/BangA/Arts/Textures/Win`, hiện chưa dùng (màn thắng dùng `_aa`) nên không nằm trong bản build.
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
