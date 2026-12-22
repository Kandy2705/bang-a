# Prompt: ráp bộ asset mới vào game Unity "Bằng Á"

> Dán toàn bộ file này cho AI/lập trình viên làm tiếp. Kèm theo: ảnh mẫu UI gốc và `Docs/AssetPack_Astra/Preview_astra.png` (6 màn ghép từ chính bộ asset này). Bảng đổi tên file gốc → vị trí trong project nằm ở `Docs/AssetPack_Astra/mapping.tsv`.

## 0. Bối cảnh và việc cần làm

Project Unity: `bang-a` (code ở `Assets/Game/Scripts`, hình/prefab/scene ở `Assets/Game/Bundles`). Quy ước tên: `btn_`, `ico_`, `cont_`, `bg_`, `fx_`, `char_`, `logo_`; hình co giãn 9 phần có đuôi `_9slice`.

Đã thêm 157 PNG mới (mỗi file kèm `.meta` đã cài sẵn: Sprite, Full Rect, không mipmap, border 9 phần, pivot nhân vật ở chân). **Không file cũ nào bị ghi đè.** Việc của bạn:

1. Dựng lại giao diện 6 màn theo ảnh mẫu và `Preview_astra.png` (mục 3 đến 8), dùng asset mới.
2. Đổi bộ nhân vật sang bộ mới có 5 tư thế (mục 2).
3. Giữ nguyên luật chơi và luồng màn hình hiện có (`GameplayController`, `OnlineUI`, `PlayUI`, `PauseUI`, `ResultUI`). Chỉ thay phần nhìn.
4. Menu **Bằng Á > Dựng lại toàn bộ** (`Scripts/Editor/BangABuilder.cs`) ghi đè prefab. Hoặc sửa prefab bằng tay và không chạy menu đó nữa, hoặc sửa luôn builder để dựng theo bố cục mới. Chọn một cách, giữ nhất quán.
5. Hình cũ (`char_*_normal/yell`, `btn_panel_9slice`, `cont_pill_9slice`, `btn_aa`, `btn_pause` trong PlayUI, `ico_crown` trong Gameplay, `fx_confetti` trong ResultUI, `bg_carpet*`…) **chỉ xóa sau khi** không còn prefab/script nào tham chiếu.

## 1. Phong cách chung và cài đặt

| Mục | Giá trị |
| --- | --- |
| Font | `Fonts/Origin/Baloo2-ExtraBold.ttf` (TMP SDF đã có). Thêm Material preset có Outline `#3A2530` dày 0.25 cho chữ trắng trên nền tối |
| Chữ trên nút vàng | `#5A2D0C`, không viền. Trên nút tím/đỏ: trắng |
| Lớp phủ sau popup | Image màu `#1A1530`, alpha 0.55 (không cần hình) |
| Canvas Scaler | Scale With Screen Size 1920×1080, Match 0.5. Tọa độ dưới đây tính theo khung này |
| Nút dài | Image Type **Sliced**, Button **Transition = Sprite Swap**: `*_normal_9slice` thường, `*_pressed_9slice` khi nhấn. Icon bên trái cao ~50% nút, chữ căn giữa phần còn lại, padding ≥ 40px |
| Nút tròn (`btn_back/close/help/pause/settings`) | Đã có icon trong hình, dùng Simple + Preserve Aspect |
| Ảnh nền (`Arts/Textures/`) | Không đưa vào Sprite Atlas; Aspect Ratio Fitter → Envelope Parent |
| Atlas | Gom các thư mục `Arts/Atlas/<Tên>` vào atlas của màn như builder đang làm. Nhân vật: tạo `atlas_characters` (Max 4096) cho idle/shooter/aa/avatar; để `char_*_win` (1024²) ngoài atlas hoặc atlas riêng |

Border 9 phần đã nằm trong `.meta` (thứ tự Unity L,B,R,T). Tham khảo nhanh (L/R/T/B): nút `68/68/64/80`, `cont_cream_9slice` và `cont_panel_result_9slice` `72/72/72/88`, `cont_navy_9slice` `64`, `cont_room/players/timer_9slice` `60/60/54/54`, `cont_tag_9slice` `42/42/38/38`, `cont_name_9slice` `36/36/32/32`, `cont_goal_9slice` `36`, `cont_scoreboard_9slice` `40`, `cont_picker_9slice` `60/60/60/68`.

## 2. Bộ nhân vật

Thư mục `Assets/Game/Bundles/Gameplay/Arts/Atlas/Characters/`, mỗi nhân vật 5 file:

| File | Kích thước | Pivot | Dùng khi |
| --- | --- | --- | --- |
| `char_<id>_idle.png` | 512² | (0.5, 0.0156) chân | Ngồi bình thường |
| `char_<id>_shooter.png` | 512² | chân | Đang cầm súng (súng vẽ sẵn, chĩa sang phải; lật ngang khi mục tiêu ở bên trái) |
| `char_<id>_aa.png` | 512² | chân | Bấm "Á": giơ hai tay, mắt >_< |
| `char_<id>_avatar.png` | 256² | giữa | Ô chọn nhân vật, danh sách phòng, bảng điểm |
| `char_<id>_win.png` | 1024² | chân | Màn thắng |

Các tư thế cùng khung và cùng điểm chân: chỉ cần **đổi sprite**, giữ nguyên Transform.

**15 id có trong bộ:** `fox, cat (Meo), penguin (Pingu), dog (Doggo), bear, bunny, panda, pig, frog, mouse, duck, monkey, tiger, koala, boy (bé tóc mái)`.

So với bộ trong code hiện tại (`NetMsg.CharacterNames` / `GameplayConfig.Characters`: Bi, Thỏ, Cáo, Vịt, Mèo, Gấu, Gấu Trúc, Heo, Ếch, Cún, Chuột, Cánh Cụt, Khỉ, Hổ, Na): **không có "Na" (bé gái), thay bằng Koala**. Sửa danh sách tên ở cả `NetMsg.CharacterNames` và `GameplayConfig` cho cùng thứ tự (server đặt tên bot theo thứ tự này), ví dụ thay "Na" bằng "Koala" với id `koala`.

Việc trong code:
- `CharacterData`: đổi/ thêm trường `Idle`, `Shooter`, `Aa`, `Avatar`, `Win` (hoặc giữ `Normal = idle`, `Yell = aa` và thêm `Shooter`, `Avatar`, `Win`).
- `PlayerView`: tư thế đã có tay và súng nên **ẩn** `_handL`, `_handR`, `_gunArm`, `_gun`, `_gunHand`. Một `Image _body` đổi sprite: người bắn → `Shooter`; vừa bấm Á → `Aa` (giữ 0.6 s rồi về); còn lại → `Idle`.
- Hoạt ảnh: nhún nhẹ (scale Y 1 → 0.97, 1.2 s lặp); đổi sang `aa` thì bật scale 0.9 → 1.08 → 1 (0.2 s); khi bắn giật lùi -8px (0.08 s) và hiện `fx_muzzle` ở đầu nòng.
- Kích thước trên sàn: 240–300 px tùy số người.

## 3. Màn hình chính (`OnlineUI`, phần connect)

| Phần tử | Asset | Vị trí / kích thước |
| --- | --- | --- |
| Nền | `UI/OnlineUI/Arts/Textures/bg_home.png` | Toàn màn |
| Logo | `UI/OnlineUI/Arts/Atlas/OnlineUI/logo_bang_a.png` (1200×396) | Trên-trái, rộng ~900, tâm (620, 170) |
| Cài đặt, Trợ giúp | `Common/btn_settings`, `Common/btn_help` (144²) | Trên-phải, 110 px, cách nhau 20 |
| Nhân vật trang trí | `OnlineUI/char_fox_mascot` (fox giơ súng) ở giữa nhóm + `char_bear_aa`, `char_bunny_aa`, `char_cat_aa`, `char_penguin_aa` | Neo dưới-trái, fox cao ~620, các con khác 380–460, xếp chồng như mẫu |
| Trang trí | `Gameplay/fx_marks_yellow`, `fx_sparkle` | Quanh nhóm, nhấp nháy |
| **Tạo phòng** | `btn_yellow_normal/pressed_9slice` + `ico_crown` | Neo phải, 440×150 |
| **Vào phòng** | `btn_purple_normal/pressed_9slice` + `ico_join` | Ngay dưới, cách 30 |
| Ô nhập tên / mã phòng | `Common/cont_cream_9slice` làm nền TMP_InputField (bộ này không có ô nhập riêng) | Trong popup "Vào phòng": panel `cont_cream_9slice` 760×520, `btn_close` góc trên-phải |

## 4. Phòng chờ (`OnlineUI`, phần lobby)

| Phần tử | Asset | Vị trí / kích thước | Trạng thái |
| --- | --- | --- | --- |
| Nền | `OnlineUI/Arts/Textures/bg_lobby.png` | Toàn màn | |
| **Rời phòng** | `Common/btn_back` | Trên-trái, 110 | |
| Mã phòng | `cont_room_9slice` 632×112 + `ico_crown` (chủ phòng) + TMP "Phòng: A7K2" 60 trắng + `ico_copy` là nút | Trên-giữa | Bấm copy: icon bật, toast "Đã chép mã" |
| Số người | `cont_players_9slice` 272×112 + `ico_players` + "3 / 8" | Trên-phải | |
| Khung chọn | `OnlineUI/cont_picker_9slice` ~1300×560 | Giữa-trái | |
| Nhãn "Chọn nhân vật" | `Common/cont_tag_9slice` 356×80 | Mép trên khung | |
| Ô nhân vật | `cont_slot_normal` (200²) hiển thị 140 + `char_<id>_avatar` 120 | Lưới 8 × 2 | 15 nhân vật + 1 ô `cont_slot_locked` |
| Ô đang chọn | `cont_slot_focus` dưới avatar, `ico_slot_tick` trên avatar (hoặc dùng `cont_slot_selected` có sẵn dấu tích nếu ô không đổi avatar) | | Bật scale 1.08 |
| Ô người khác đã lấy | `cont_slot_normal` + avatar, giảm alpha 0.45 và tô xám | | Không bấm được |
| Danh sách người chơi | `cont_picker_9slice` nhỏ ~400 rộng hoặc `cont_cream_9slice` | Phải | Mỗi dòng: avatar 80 + tên 44 `#3D3577` + `ico_crown` cho chủ phòng; vạch ngăn mảnh giữa các dòng |
| **Bắt đầu** | `btn_yellow_*_9slice` 420×150 + `ico_play` | Dưới-giữa | Chỉ chủ phòng; alpha 0.5 khi < 3 người |

Các tùy chọn của chủ phòng (`_hostPanel`): chip nhỏ dùng `btn_purple_*_9slice` 160×80, đặt trong popup mở từ `btn_settings`.

## 5. Trong game (`PlayUI` + `BoardView` + `PlayerView`)

| Phần tử | Asset | Vị trí / kích thước | Ghi chú |
| --- | --- | --- | --- |
| Sàn | `Gameplay/Arts/Textures/bg_gameplay.png` | Toàn màn | Thay `bg_carpet*` cũ. Nhân vật xếp đều trên elip ~560×300 quanh tâm màn |
| Vầng sáng sau lưng | `fx_glow_purple` (thường), `fx_glow_yellow` (người bắn), `fx_glow_green` (đúng), `fx_glow_red` (sai) | 300, sau nhân vật | Fade 0.15 s khi đổi |
| Vòng dưới chân | `fx_ring_purple` / `fx_ring_yellow` / `fx_ring_green` / `fx_ring_red` (512×248) | Rộng 280, dưới chân | Xanh/đỏ nhấp nháy alpha 0.6 ↔ 1. Chính mình: `fx_ring_purple` tô màu `#5AB4FF` |
| Tia nhấn | `fx_marks_yellow/green/red` | Cạnh đầu nhân vật, cùng màu trạng thái | Rung nhẹ |
| Chữ Á | `fx_aa_green` / `fx_aa_red` (408×220) | Rộng 200, trên đầu | Scale 0 → 1.2 → 1 (0.25 s), bay lên 30px, mờ sau 0.8 s |
| BANG! | `fx_bang` (568×340) | Rộng 320, cạnh súng người bắn | Scale 0.3 → 1.15 → 1 (0.2 s), xoay ±8°, mờ sau 0.6 s |
| Tia nòng súng | `fx_muzzle` | Đầu nòng | 0.12 s |
| +1 / +2 / -1 | `fx_plus_1`, `fx_plus_2`, `fx_minus_1` | Trên đầu | Thay chữ TMP của `FloatTextView`; +N lớn hơn 2 dùng TMP màu `#3CC35A` |
| Tên + điểm dưới nhân vật | `Common/cont_name_9slice` (cao 52) + TMP 30 trắng | Dưới vòng chân | |
| Đồng hồ | `Common/cont_timer_9slice` 320×112 + `ico_clock` + TMP "2.0s" 56 trắng | Trên-trái | |
| Tạm dừng | `Common/btn_pause` 110 | Trên-phải | Chỉ chủ phòng |
| Bảng điểm | `Common/cont_scoreboard_9slice` 300×(40+60×n) | Trái, giữa dọc | Dòng: avatar 50, tên 32, điểm 32 căn phải; người dẫn đầu: `ico_crown` thay avatar, chữ `#FFD23F` |
| Nút Á | `PlayUI/btn_aa_normal` / `btn_aa_pressed` (320²) | Rộng 260, dưới-phải | Sprite Swap khi nhấn; Space vẫn hoạt động |

## 6. Popup kết quả lượt (trong `PlayUI`)

Hiện 1.5 s rồi tự tắt (giữ luật hiện tại).

| Phần tử | Asset | Vị trí / kích thước |
| --- | --- | --- |
| Lớp tối | Image `#1A1530` alpha 0.55 | Toàn màn |
| Panel | `PlayUI/cont_panel_result_9slice` | 1200×720, giữa |
| Ruy băng | `PlayUI/cont_ribbon` (956×216) | Mép trên panel, rộng 900. TMP "Kết quả lượt này" 60 trắng viền nâu, uốn cong nhẹ |
| Cột người dính | `char_<id>_aa` (người sai) / `char_<id>_shooter` (người bắn) 260 + `cont_name_9slice` + `fx_plus_2`/`fx_plus_1`/`fx_minus_1` | Tối đa 3 cột cách 360; 4+ người thu nhỏ 0.75 |
| Vạch ngăn | `PlayUI/cont_divider` (8×240) | Giữa các cột |
| Trang trí | `fx_sparkle`, `fx_confetti_*` vài mảnh | Hai bên |
| Nút OK | `btn_yellow_*_9slice` 400×140 | Mép dưới panel, đóng sớm |
| Không ai dính | Thay các cột bằng TMP "Không ai dính!" 90 + `char_<shooter>_idle` | |

Vào: panel scale 0.7 → 1.05 → 1 (0.25 s, ease-out back), ruy băng rơi từ trên 40px.

## 7. Màn thắng (`ResultUI`)

| Phần tử | Asset | Vị trí / kích thước | Hoạt ảnh |
| --- | --- | --- | --- |
| Nền | `ResultUI/Arts/Textures/bg_win.png` | Toàn màn | |
| Tia sáng | `ResultUI/Arts/Textures/fx_rays.png` | 1600, sau nhân vật | Xoay 8°/s |
| Vương miện | `Common/ico_crown` phóng to 170 | Trên tiêu đề | Nảy nhẹ |
| Nguyệt quế | `ResultUI/fx_laurel` trái, bản lật ngang (scale X -1) bên phải | Hai bên tiêu đề, cao 220 | |
| Tiêu đề | TMP "Fox đã thắng!" 130, gradient `#FFE680 → #FFAE1A`, viền `#3A2530` | Trên | Bật scale |
| Người thắng | `char_<id>_win` (1024²) | Cao ~560, giữa | Nhún |
| Phụ đề | `Common/cont_goal_9slice` + "Chạm 15 điểm trước!" 44 `#5A2D0C` | Dưới nhân vật | Số điểm lấy từ setting |
| **Chơi lại** | `btn_yellow_*_9slice` 400×140 + `ico_retry` | Dưới, lệch trái | → Phòng chờ |
| **Về phòng chờ** | `btn_purple_*_9slice` 440×140 + `ico_home` | Dưới, lệch phải | |
| Pháo giấy | `ResultUI/fx_confetti_blue/gold/green/purple/red` (từng mảnh) hoặc `fx_confetti_burst` (cả cụm) | Rơi từ trên | Giữ `_confettiPrefab`, random sprite |
| Bảng xếp hạng | Giữ `RankItem`, nền `cont_name_9slice`/`cont_cream_9slice` + avatar | Panel nhỏ bên phải hoặc mở bằng nút | GDD yêu cầu có |

## 8. Popup tạm dừng (`PauseUI`)

| Phần tử | Asset | Vị trí / kích thước |
| --- | --- | --- |
| Lớp tối | `#1A1530` alpha 0.55 | Toàn màn |
| Panel | `Common/cont_navy_9slice` | 680×780, giữa |
| Đóng | `Common/btn_close` 110 | Góc trên-phải panel |
| Tiêu đề | `ico_pause` + TMP "Tạm dừng" 72 trắng | Đầu panel |
| **Tiếp tục** | `btn_yellow_*_9slice` 520×150 + `ico_play` | Hàng 1 |
| **Về phòng chờ** | `btn_purple_*_9slice` + `ico_home` | Hàng 2 |
| **Thoát phòng** | `btn_red_*_9slice` + `ico_exit` | Hàng 3 |

Cách nhau 36. Vào/ra: scale 0.8 ↔ 1 + fade 0.2 s.

## 9. Danh sách asset theo thư mục

```
Assets/Game/Bundles/
├─ UI/Common/Arts/Common/
│   btn_yellow|purple|red_normal_9slice, btn_yellow|purple|red_pressed_9slice,
│   btn_round_yellow_normal|pressed, btn_back, btn_close, btn_help, btn_pause, btn_settings,
│   cont_cream_9slice, cont_navy_9slice, cont_goal_9slice, cont_name_9slice, cont_players_9slice,
│   cont_room_9slice, cont_scoreboard_9slice, cont_tag_9slice, cont_timer_9slice,
│   ico_back, ico_check_bold, ico_clock, ico_close, ico_copy, ico_crown, ico_exit, ico_help,
│   ico_home, ico_join, ico_lock, ico_pause, ico_play, ico_players, ico_retry, ico_settings
├─ UI/OnlineUI/Arts/Atlas/OnlineUI/
│   logo_bang_a, char_fox_mascot, cont_picker_9slice,
│   cont_slot_normal, cont_slot_focus, cont_slot_selected, cont_slot_locked, ico_slot_tick
├─ UI/OnlineUI/Arts/Textures/      bg_home, bg_lobby
├─ UI/PlayUI/Arts/Atlas/PlayUI/    btn_aa_normal, btn_aa_pressed, cont_panel_result_9slice, cont_ribbon, cont_divider
├─ UI/ResultUI/Arts/Atlas/ResultUI/ fx_laurel, fx_confetti_burst, fx_confetti_blue|gold|green|purple|red
├─ UI/ResultUI/Arts/Textures/      bg_win, fx_rays
├─ Gameplay/Arts/Atlas/Characters/ char_<id>_idle|shooter|aa|avatar|win  (15 × 5)
├─ Gameplay/Arts/Atlas/Gameplay/
│   fx_aa_green, fx_aa_red, fx_bang, fx_muzzle, fx_sparkle,
│   fx_glow_green|purple|red|yellow, fx_ring_green|purple|red|yellow,
│   fx_marks_green|red|yellow, fx_plus_1, fx_plus_2, fx_minus_1
└─ Gameplay/Arts/Textures/         bg_gameplay
```

`ico_check` gốc của bộ này được đổi thành `ico_check_bold` vì project đã có `ico_check`; `fx_confetti` cả cụm đổi thành `fx_confetti_burst` vì ResultUI đã có `fx_confetti`.

## 10. Tiêu chí xong

- [ ] 6 màn khi chạy khớp bố cục và màu với ảnh mẫu và `Preview_astra.png` ở 1920×1080; không vỡ ở 1280×720 và màn dọc 1080×1920 (dọc: nút xếp cột, vòng ghế co theo chiều ngang).
- [ ] Không hình nào bị kéo méo: panel/nút co giãn đều là Sliced; nhân vật, logo, icon bật Preserve Aspect.
- [ ] Nhân vật đổi đúng tư thế idle ↔ shooter ↔ aa; súng chuyển sang người vừa bị bắn; màn thắng dùng `win`.
- [ ] Vòng/vầng sáng xanh/đỏ/vàng, chữ Á, BANG!, +1/-1 hiện đúng thời điểm như hiện tại.
- [ ] Popup kết quả lượt hiện 1.5 s rồi tự tắt; tạm dừng chỉ chủ phòng mở được.
- [ ] Danh sách tên nhân vật ở `NetMsg` và `GameplayConfig` khớp bộ mới (Koala thay Na).
- [ ] Test EditMode và PlayMode hiện có vẫn qua.
- [ ] Hình cũ chỉ xóa khi không còn tham chiếu.
