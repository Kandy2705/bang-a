# Prompt: ráp bộ asset UI v2 vào game Unity "Bằng Á"

> Dán toàn bộ file này cho AI/lập trình viên làm tiếp. Kèm theo: ảnh mẫu UI gốc, thư mục `preview/` (6 ảnh ghép thử từ chính bộ asset này) và `manifest.json` (danh sách mọi file, viền 9 phần, công dụng).

## 0. Bối cảnh và việc cần làm

Project Unity: `bang-a` (thư mục `Assets/Game`). Code ở `Scripts`, hình/prefab/scene ở `Bundles`. Tên hình theo quy ước: `btn_`, `ico_`, `cont_`, `bg_`, `fx_`, `char_`, `logo_`; hình co giãn 9 phần có đuôi `_9slice`.

Một bộ asset mới (132 PNG) đã được thêm vào `Assets/Game/Bundles/...`. **Không file nào ghi đè file cũ**: tên đều mới. Việc của bạn:

1. Cài đặt import cho các PNG mới (mục 2).
2. Dựng lại giao diện 6 màn theo ảnh mẫu và ảnh `preview/screen_1..6.png` (mục 4 đến 9), dùng các asset mới.
3. Đổi bộ nhân vật sang bộ mới có 3 tư thế + avatar (mục 3).
4. Giữ nguyên luật chơi và luồng màn hình hiện có (`GameplayController`, `OnlineUI`, `PlayUI`, `PauseUI`, `ResultUI`). Chỉ thay phần nhìn.
5. Lưu ý: menu **Bằng Á > Dựng lại toàn bộ** (`Scripts/Editor/BangABuilder.cs`) sẽ ghi đè prefab. Hoặc sửa prefab bằng tay và không chạy menu đó nữa, hoặc sửa luôn trong builder để nó dựng theo bố cục mới. Chọn một cách và giữ nhất quán.
6. Hình cũ (`char_*_normal/yell`, `btn_panel_9slice`, `cont_pill_9slice`, `btn_aa`, `btn_pause`, `ico_crown`, `fx_confetti`…) **chỉ xóa sau khi** không còn prefab/script nào tham chiếu.

## 1. Phong cách chung (design tokens)

| Mục | Giá trị |
| --- | --- |
| Font | `Fonts/Origin/Baloo2-ExtraBold.ttf` (TMP SDF đã có). Tạo thêm Material preset: **Outline** (màu `#3A2530`, độ dày 0.25) và **Shadow nhẹ** (underlay `#000` alpha 0.25, offset Y -1) |
| Viền nét | `#3A2530` (nâu tím đậm), mọi hình đều có viền dày |
| Vàng (nút chính) | `#FFE066 → #FFB81C`, gờ `#E08600`. Chữ trên nút vàng: `#5A2D0C`, không viền |
| Tím (nút phụ) | `#9D8FFF → #6C5CE7`, gờ `#4A3CB8`. Chữ trắng, viền `#2A1A40` |
| Đỏ (nút thoát) | `#FF7A7A → #EA4848`. Chữ trắng, viền `#2A1A40` |
| Panel kem | `#FFF8EA`, viền `#F6D79A` |
| Panel tím than (pause) | `#3A3470`, viền `#8F86EA` |
| Thanh tối (HUD) | `#2C2552` alpha 0.88, viền `#7D72D6` |
| Xanh đúng / đỏ sai | `#3CC35A` / `#EA4848` (chữ +1/-1 có viền trắng dày) |
| Lớp phủ sau popup | `cont_dim.png` màu `#1A1530`, alpha 0.55 |
| Độ phân giải tham chiếu | Canvas Scaler: Scale With Screen Size, 1920×1080, Match 0.5. Mọi tọa độ dưới đây tính theo khung 1920×1080 |

Nút "chunky": khi nhấn, dịch phần mặt xuống 6px và co 0.96 (ChunkyButton đã có hiệu ứng này, chỉ cần gán sprite mới). Mọi nút có icon: icon nằm bên trái, cao ~50% nút, chữ căn giữa phần còn lại, padding trái/phải ≥ 40px để chữ không chạm viền.

## 2. Cài đặt import

- Tất cả PNG: Texture Type **Sprite (2D and UI)**, Sprite Mode Single, Mesh Type **Full Rect** (bắt buộc với hình 9 phần), Filter Bilinear, Compression: Normal Quality (nền `Textures/` có thể dùng High Quality), Generate Mip Maps: tắt.
- Pixels Per Unit: 100 (mặc định). Kích thước vẽ: đặt bằng tay theo bảng từng màn.
- Hình 9 phần: mở Sprite Editor đặt Border (px) theo bảng dưới; Image dùng **Image Type = Sliced**, Pixels Per Unit Multiplier = 1 (cho phép 0.8–1.2 nếu muốn góc nhỏ/lớn hơn).

| File | Border L R T B |
| --- | --- |
| `btn_yellow/purple/red/green_9slice` | 48 48 40 52 |
| `cont_panel_cream_9slice` | 64 64 64 72 |
| `cont_panel_navy_9slice`, `cont_panel_lavender_9slice` | 60 60 60 68 |
| `cont_pill_dark_9slice` | 40 40 38 38 |
| `cont_tag_dark_9slice` | 28 28 26 26 |
| `cont_name_tag_9slice` | 22 22 20 20 |
| `cont_slot_9slice`, `cont_slot_selected_9slice`, `cont_slot_locked_9slice`, `cont_slot_taken_9slice`, `cont_input_9slice`, `cont_scoreboard_9slice` | 32 32 32 32 |
| `cont_list_row_9slice` | 24 24 24 24 |
| `cont_score_row_me_9slice` | 18 18 18 18 |
| `cont_subtitle_cream_9slice` | 28 28 28 28 |

(Border trong Unity tính theo thứ tự L, B, R, T; nhập đúng từng cạnh.)

- Ảnh nền ở các thư mục `Arts/Textures/` (1920×1080, `fx_sunburst` 1024²): **không** đưa vào Sprite Atlas. Các thư mục `Arts/Atlas/<Tên>` thì gom vào atlas của màn đó như cách builder đang làm (`atlas_gameplay`, `atlas_board`…); tạo thêm atlas `atlas_characters` cho `Gameplay/Arts/Atlas/Characters` (Max Size 4096, padding 4) và `atlas_online`, `atlas_result` nếu chưa có.
- Hình trắng để tô màu (`fx_confetti_rect/curl/dot`): giữ trắng, đổi `Image.color` khi sinh.

## 3. Bộ nhân vật mới

Thư mục: `Assets/Game/Bundles/Gameplay/Arts/Atlas/Characters/`

Mỗi nhân vật 4 file:

| File | Kích thước | Dùng khi |
| --- | --- | --- |
| `char_<id>_sit.png` | 512×512 | Bình thường: ngồi, hai tay để hai bên |
| `char_<id>_gun.png` | 512×512 | Đang là người bắn: tay phải chĩa súng đồ chơi sang phải (đã vẽ sẵn súng trong tay) |
| `char_<id>_shout.png` | 512×512 | Bấm "Á": giơ hai tay, mắt nhắm >_<, miệng há to |
| `char_<id>_avatar.png` | 192×192 | Đầu nhân vật: ô chọn nhân vật, danh sách phòng, bảng điểm, popup kết quả |

Các tư thế có cùng khung và cùng điểm đặt (chân ở khoảng y = 92% từ trên xuống, tâm ngang ở giữa), nên chỉ cần **đổi sprite**, không cần chỉnh vị trí. Pivot đề xuất: (0.5, 0.08) để đứng đúng trên vòng dưới chân.

Thứ tự `<id>` phải khớp `GameplayConfig.Characters` và `NetMsg.CharacterNames`:

| # | id | Tên hiện tại | Màu áo (`CharacterData.Shirt`) |
| --- | --- | --- | --- |
| 0 | boy | Bi | `#4F9DFF` |
| 1 | bunny | Thỏ | `#FF9FC0` |
| 2 | fox | Cáo | `#F5893A` |
| 3 | duck | Vịt | `#FFC928` |
| 4 | cat | Mèo | `#FFD36B` |
| 5 | bear | Gấu | `#8A5A3A` |
| 6 | panda | Gấu Trúc | `#5BC9A0` |
| 7 | pig | Heo | `#FF8FA6` |
| 8 | frog | Ếch | `#5CBF4A` |
| 9 | dog | Cún | `#E8913A` |
| 10 | mouse | Chuột | `#9D95B8` |
| 11 | penguin | Cánh Cụt | `#4A8FF0` |
| 12 | monkey | Khỉ | `#9C6340` |
| 13 | tiger | Hổ | `#FF8A1F` |
| 14 | girl | Na | `#FF86B4` |

Việc cần làm trong code:
- `CharacterData`: thêm `Sprite Gun` và `Sprite Avatar`; gán `Normal = _sit`, `Yell = _shout`, `Gun = _gun`, `Avatar = _avatar` (sửa trong builder hoặc trong `GameplayConfig.asset`).
- `PlayerView`: tư thế đã vẽ sẵn tay và súng, nên **ẩn** `_handL`, `_handR`, `_gunArm`, `_gun`, `_gunHand`. Thay bằng một `Image _body` đổi sprite: người bắn → `Gun`; vừa bấm Á → `Yell` (giữ 0.6 s rồi về); còn lại → `Normal`. Khi nhân vật đang cầm súng mà bấm Á thì dùng `Yell`.
- Hoạt ảnh: nhún nhẹ (scale Y 1 → 0.97, 1.2 s, lặp) khi ngồi; khi đổi sang `shout` thì bật scale 0.9 → 1.08 → 1 trong 0.2 s; khi bắn, giật súng: lùi -8px theo X trong 0.08 s rồi về.
- Kích thước trên sàn: 260–320 px tùy số người (8 người: 260; 3 người: 320).

## 4. Màn hình chính (`OnlineUI`, phần connect) — ảnh `preview/screen_1.png`

| Phần tử | Asset | Vị trí / kích thước (khung 1920×1080) | Ghi chú |
| --- | --- | --- | --- |
| Nền | `UI/OnlineUI/Arts/Textures/bg_home.png` | Toàn màn, Aspect: Envelope Parent | |
| Logo | `UI/OnlineUI/Arts/Atlas/OnlineUI/logo_bang_a.png` (1000×400) | Neo trên-trái, tâm (640, 190), rộng 900 | Lắc nhẹ ±2° 2 s lặp |
| Nút cài đặt | `Common/btn_round_purple.png` + `Common/ico_gear.png` | Neo trên-phải, tâm (-210, -100), 110×110; icon 64 | |
| Nút trợ giúp | `btn_round_purple` + `ico_question` | Tâm (-80, -100), 110×110 | |
| Nhóm nhân vật trang trí | `char_bear_sit`, `char_bunny_shout`, `char_fox_gun`, `char_cat_shout`, `char_penguin_sit` | Neo dưới-trái; fox rộng 560 ở giữa nhóm, các con khác 380–480, xếp chồng nhẹ như ảnh mẫu | Nhún lệch nhịp nhau |
| Trang trí | `Gameplay/fx_exclaim.png`, `fx_sparkle_star.png` | Quanh nhóm nhân vật | Nhấp nháy |
| Nút **Tạo phòng** | `Common/btn_yellow_9slice` + `ico_crown_gold` | Neo phải, 440×160, tâm (-260, +60) | Chữ 64px `#5A2D0C` |
| Nút **Vào phòng** | `Common/btn_purple_9slice` + `ico_door_enter` | 440×160, ngay dưới, cách 40 | Mở popup nhập mã |
| Ô nhập tên, mã phòng | `OnlineUI/cont_input_9slice` | Đặt trong popup `cont_panel_cream_9slice` (không có trong ảnh mẫu) | Placeholder chữ `#A69BE0` |

Popup "Vào phòng": panel kem 760×520 ở giữa, `cont_dim` phía sau, ô nhập tên và ô nhập mã (`cont_input_9slice`, 600×100), nút vàng "Vào phòng" và `btn_close` góc trên-phải. Ô nhập tên cũng có thể đặt ngay trên màn chính, phía trên hai nút.

## 5. Phòng chờ (`OnlineUI`, phần lobby) — `preview/screen_2.png`

| Phần tử | Asset | Vị trí / kích thước | Trạng thái |
| --- | --- | --- | --- |
| Nền | `OnlineUI/Arts/Textures/bg_lobby.png` | Toàn màn | |
| Nút quay lại (**Rời phòng**) | `btn_round_purple` + `ico_arrow_back` | Trên-trái, tâm (100, -90), 120 | |
| Thanh mã phòng | `cont_pill_dark_9slice` 640×110 + `ico_crown_gold` (chỉ chủ phòng thấy) + chữ "Phòng: A7K2" 64px trắng + `ico_copy` (nút sao chép) | Trên-giữa, y = -95 | Bấm copy: icon bật scale, toast "Đã chép mã" |
| Thanh số người | `cont_pill_dark_9slice` 260×100 + `ico_players` + "3 / 8" | Trên-phải | |
| Khung chọn nhân vật | `cont_panel_lavender_9slice` 1300×560 | Tâm (-190, +70) so với giữa | |
| Nhãn "Chọn nhân vật" | `cont_tag_dark_9slice` 340×76, chữ 40 trắng | Mép trên khung, căn giữa | |
| Ô nhân vật (`CharacterItem`) | `OnlineUI/cont_slot_9slice` 136×160 + `char_<id>_avatar` 128 | Lưới 8 cột × 2 hàng, khoảng cách 14 | 15 nhân vật + 1 ô `cont_slot_locked_9slice` + `ico_lock_slot` |
| Ô đang chọn | `cont_slot_selected_9slice` + `Common/ico_check_badge` 58 ở góc dưới-phải | | Bật scale 1.08 khi chọn |
| Ô người khác đã lấy | Phủ `cont_slot_taken_9slice` (tối 55%) lên ô | | Không bấm được |
| Danh sách người chơi | `cont_panel_lavender_9slice` 400×(80+110×n) | Phải, dưới thanh 3/8 | |
| Một dòng (`LobbyPlayerItem`) | `cont_list_row_9slice` 340×94 + `Common/cont_avatar_frame` 80 + avatar 84 + tên 46px `#3D3577` + `ico_crown_gold` 56 cho chủ phòng | | |
| Nút **Bắt đầu** | `btn_yellow_9slice` 420×150 + `ico_play` | Dưới-giữa | Chỉ chủ phòng; mờ 50% khi < 3 người |

Các tùy chọn của chủ phòng (`_hostPanel`: số bot, độ khó, điểm thắng) dùng `btn_purple_9slice` nhỏ (chip 160×80) và đặt trong một panel lavender nhỏ hoặc popup cài đặt mở từ nút bánh răng.

## 6. Trong game (`PlayUI` + `BoardView` + `PlayerView`) — `preview/screen_3.png`

| Phần tử | Asset | Vị trí / kích thước | Ghi chú |
| --- | --- | --- | --- |
| Sàn | `Gameplay/Arts/Textures/bg_play_room.png` | Toàn màn | Thay các lớp `bg_carpet*` cũ. Thảm tròn đã vẽ sẵn ở giữa (elip 1440×800 tâm màn) |
| Vòng ghế | Các nhân vật xếp đều trên elip bán kính ~560×300 quanh tâm (960, 560) | | Giữ logic `BoardView` hiện có, chỉ đổi bán kính |
| Vòng dưới chân | `Gameplay/fx_ring_seat` (thường), `fx_ring_me` (chính mình), `fx_ring_gold` (người cầm súng), `fx_ring_green` (bấm đúng), `fx_ring_red` (sai) | 300×150, đặt dưới chân (y -110 so với tâm nhân vật) | Đổi sprite theo trạng thái; ring xanh/đỏ nhấp nháy alpha 0.6 ↔ 1 |
| Hào quang | `fx_aura_green` / `fx_aura_red` | 300 rộng, sau lưng nhân vật | Hiện cùng ring xanh/đỏ, fade 0.15 s |
| Chữ Á | `fx_aa_green` (đúng) / `fx_aa_red` (sai) | 170, trên đầu (y +190) | Bật lên: scale 0 → 1.2 → 1 trong 0.25 s, bay lên 30px, mờ dần sau 0.8 s |
| BANG! | `fx_bang_text` 640×400 | Hiện ở 340 rộng cạnh súng người bắn, hướng về mục tiêu | Scale 0.3 → 1.15 → 1 (0.2 s), xoay ngẫu nhiên ±8°, mờ sau 0.6 s; kèm `fx_motion_lines` |
| Dấu !! | `fx_exclaim` | Cạnh người bị bắn | Rung nhẹ |
| Tên + điểm dưới nhân vật | `Common/cont_name_tag_9slice` (cao 44) + TMP 30 trắng | Ngay dưới vòng chân | Mình: chữ `#FF8FAB` |
| Mục tiêu đang ngắm | Giữ `ring_target` cũ hoặc dùng `fx_ring_red` alpha 0.5 | | |
| Đồng hồ | `cont_pill_dark_9slice` 300×100 + `Common/ico_stopwatch` 66 + TMP "2.0s" 60 trắng | Trên-trái (40, -30) | Giữ thêm `timer_ring` cũ ở giữa vòng nếu muốn |
| Nút tạm dừng | `Common/btn_round_dark` 110 + `ico_pause` 56 | Trên-phải | Chỉ chủ phòng |
| Bảng điểm | `PlayUI/cont_scoreboard_9slice` 300×(40+62×n) | Trái, giữa theo chiều dọc | Dòng: avatar 54 trong `cont_avatar_frame` 50, tên 34, điểm 34 căn phải. Người dẫn đầu: nền `cont_score_row_me_9slice`, chữ `#FFD23F`, `ico_crown_gold` 36 thay avatar frame |
| Nút Á | `PlayUI/btn_shout_aa` 260 | Dưới-phải (-160, 180) | Nhấn: scale 0.92, nảy về. Trên PC vẫn hiện (gợi ý phím Space nhỏ ở dưới) |
| +1 / -1 bay lên | TMP 72, `#3CC35A` / `#EA4848`, viền trắng 0.3 | Trên đầu | Giữ `FloatTextView` |

## 7. Popup kết quả lượt — `preview/screen_4.png`

Hiện 1.5 s (giữ luật hiện tại), tự tắt. Đây là popup mới, có thể đặt trong `PlayUI` thay cho toast.

| Phần tử | Asset | Vị trí / kích thước |
| --- | --- | --- |
| Lớp tối | `Common/cont_dim` alpha 0.55 | Toàn màn |
| Panel | `Common/cont_panel_cream_9slice` | 1200×780, giữa màn |
| Ruy băng tiêu đề | `PlayUI/cont_ribbon_gold` (900×200) | Tâm ở mép trên panel (y +380), rộng 900. Chữ "Kết quả lượt này" 64 `#5A2D0C`, uốn cong nhẹ (TMP + script uốn, hoặc xoay từng ký tự) |
| Cột người dính | `char_<id>_sit` 300 (người bắn có thể dùng `_gun`) + `cont_name_tag_9slice` 160×60 + điểm thay đổi 100px (+N xanh / -1 đỏ, viền trắng 14) | Tối đa 3 cột, cách 360; 4+ người: thu nhỏ 0.75 |
| Vạch ngăn | `PlayUI/cont_divider_dashed` | 12×400 giữa các cột |
| Trang trí | `fx_sparkle_star` 60, hai bên | Nhấp nháy |
| Nút OK | `btn_yellow_9slice` 400×140 | Mép dưới panel. Bấm để đóng sớm |
| Không ai dính | Thay các cột bằng chữ "Không ai dính!" 90px trắng viền + `char_<shooter>_sit` | |

Vào: panel scale 0.7 → 1.05 → 1 (0.25 s, ease-out back), ruy băng rơi xuống từ trên 40px.

## 8. Màn thắng (`ResultUI`) — `preview/screen_5.png`

| Phần tử | Asset | Vị trí / kích thước | Hoạt ảnh |
| --- | --- | --- | --- |
| Nền | `ResultUI/Arts/Textures/bg_win.png` | Toàn màn | |
| Tia sáng | `ResultUI/Arts/Textures/fx_sunburst.png` | 1900, tâm (960, 560) | Xoay 8°/s |
| Vương miện | `ResultUI/fx_crown_big` | 170, tâm (960, 110) từ trên | Nảy nhẹ |
| Nguyệt quế | `fx_laurel_left` / `fx_laurel_right` 170 | Hai bên tiêu đề | |
| Tiêu đề | TMP "Fox đã thắng!" 140, gradient `#FFE680 → #FFAE1A`, viền `#3A2530` 0.3 | y 290 từ trên | Bật scale |
| Người thắng | `char_<id>_gun` 560 (hoặc `_shout`) | Giữa | Nhún mạnh hơn bình thường |
| Phụ đề | `ResultUI/cont_subtitle_cream_9slice` 600×84 + "Chạm 15 điểm trước!" 46 `#5A2D0C` | Dưới nhân vật | Số điểm lấy từ setting |
| Nút **Chơi lại** | `btn_yellow_9slice` 400×140 + `ico_replay` | Dưới, lệch trái | → Phòng chờ (giữ phòng) |
| Nút **Về phòng chờ** / Về menu | `btn_purple_9slice` 440×140 + `ico_home` | Dưới, lệch phải | |
| Pháo giấy | `fx_confetti_rect/curl/dot` tô 5 màu `#FF6B8A #5AB4FF #7FE38A #FFD23F #B18CFF` | Rơi từ trên, xoay | Giữ `_confettiPrefab` |
| Bảng xếp hạng | Giữ `RankItem`: nền `cont_list_row_9slice`, avatar trong `cont_avatar_frame` | Có thể để panel lavender nhỏ bên phải hoặc mở bằng nút | Ảnh mẫu không có, GDD yêu cầu có |

## 9. Popup tạm dừng (`PauseUI`) — `preview/screen_6.png`

| Phần tử | Asset | Vị trí / kích thước |
| --- | --- | --- |
| Lớp tối | `cont_dim` 0.55 trên màn chơi | Toàn màn |
| Panel | `Common/cont_panel_navy_9slice` | 680×820, giữa |
| Nút đóng | `Common/btn_close` 110 | Góc trên-phải panel, lệch ra ngoài 1/3 |
| Tiêu đề | `ico_pause` 84 + "Tạm dừng" 76 trắng | Đầu panel |
| **Tiếp tục** | `btn_yellow_9slice` 520×150 + `ico_play` | Hàng 1 |
| **Về phòng chờ** | `btn_purple_9slice` + `ico_home` | Hàng 2 |
| **Thoát phòng** | `btn_red_9slice` + `ico_exit` | Hàng 3 |

Khoảng cách giữa các nút 40. Vào/ra: scale 0.8 ↔ 1 + fade 0.2 s.

## 10. Danh sách asset theo thư mục

```
Assets/Game/Bundles/
├─ UI/Common/Arts/Common/
│   btn_yellow_9slice, btn_purple_9slice, btn_red_9slice, btn_green_9slice,
│   btn_round_purple, btn_round_yellow, btn_round_dark, btn_close,
│   cont_panel_cream_9slice, cont_panel_navy_9slice, cont_panel_lavender_9slice,
│   cont_pill_dark_9slice, cont_tag_dark_9slice, cont_name_tag_9slice,
│   cont_avatar_frame, cont_dim,
│   ico_gear, ico_question, ico_arrow_back, ico_copy, ico_players, ico_lock,
│   ico_check_badge, ico_play, ico_home, ico_exit, ico_door_enter, ico_replay,
│   ico_pause, ico_close, ico_stopwatch, ico_crown_gold, ico_sparkle
├─ UI/OnlineUI/Arts/Atlas/OnlineUI/
│   logo_bang_a, cont_slot_9slice, cont_slot_selected_9slice, cont_slot_locked_9slice,
│   cont_slot_taken_9slice, cont_list_row_9slice, cont_input_9slice, ico_lock_slot
├─ UI/OnlineUI/Arts/Textures/        bg_home, bg_lobby
├─ UI/PlayUI/Arts/Atlas/PlayUI/
│   btn_shout_aa, cont_scoreboard_9slice, cont_score_row_me_9slice,
│   cont_ribbon_gold, cont_divider_dashed
├─ UI/ResultUI/Arts/Atlas/ResultUI/
│   fx_crown_big, fx_laurel_left, fx_laurel_right, cont_subtitle_cream_9slice,
│   fx_confetti_rect, fx_confetti_curl, fx_confetti_dot
├─ UI/ResultUI/Arts/Textures/        bg_win, fx_sunburst
├─ Gameplay/Arts/Atlas/Characters/   char_<id>_sit|gun|shout|avatar  (15 × 4)
├─ Gameplay/Arts/Atlas/Gameplay/
│   fx_bang_text, fx_aa_green, fx_aa_red, fx_aura_green, fx_aura_red,
│   fx_ring_seat, fx_ring_me, fx_ring_gold, fx_ring_green, fx_ring_red,
│   fx_exclaim, fx_sparkle_star, fx_motion_lines, gun_blaster
└─ Gameplay/Arts/Textures/           bg_play_room
```

Công dụng và viền của từng file có trong `manifest.json`.

## 11. Tiêu chí xong

- [ ] 6 màn khi chạy khớp bố cục và màu với ảnh mẫu và `preview/screen_1..6.png` ở 1920×1080, không vỡ khi đổi sang 1280×720 và màn dọc điện thoại 1080×1920 (màn dọc: xếp nút thành cột, vòng ghế co theo chiều ngang).
- [ ] Không còn hình nào bị kéo méo: mọi panel/nút co giãn đều là Sliced với border đúng bảng mục 2.
- [ ] Nhân vật đổi đúng tư thế: ngồi ↔ cầm súng ↔ hét Á; chuyển súng sang người vừa bị bắn.
- [ ] Ring/aura xanh/đỏ, chữ Á, BANG!, +1/-1 hiện đúng thời điểm như hiện tại.
- [ ] Popup kết quả lượt hiện 1.5 s rồi tự tắt; popup tạm dừng chỉ chủ phòng mở được.
- [ ] Test EditMode và PlayMode hiện có vẫn qua.
- [ ] Hình cũ chỉ xóa khi không còn tham chiếu (tìm bằng "Find References In Scene" / tìm GUID trong prefab).
