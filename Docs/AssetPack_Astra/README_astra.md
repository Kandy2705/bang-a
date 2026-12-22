# Bằng Á · Bộ hình cho Unity

**157 ảnh PNG** trong `Assets/Game/Bundles/`, mỗi ảnh có một tệp `.meta` đi cùng. Gói gồm 75 ảnh nhân vật, 4 phông nền và 78 ảnh giao diện, biểu tượng và hiệu ứng. Trong đó có 17 ảnh 9-slice.

Mở [Preview.png](Preview.png) để đối chiếu sáu màn hình ở 3840 × 2560 px. Đọc từng hàng từ trái qua phải sẽ thấy trang chủ, phòng chờ, lượt chơi, kết quả lượt, chiến thắng và tạm dừng. Bản ghép dùng khung rộng theo mẫu. Bốn nền gốc trong thư mục Assets giữ tỉ lệ 16∶9 và kích thước 1920 × 1080 px.

## Nhập vào Unity

1. Giải nén rồi chép thư mục `Assets/Game/Bundles/` vào đúng đường dẫn trong dự án. Giữ các tệp `.png.meta` cạnh từng ảnh. Kiểm tra trước khi gộp nếu dự án đã có tài nguyên trùng tên.
2. Cấu hình đã ghi trong metadata là **Sprite (2D and UI)**, **Single**, **Full Rect**, 100 pixels/unit, sRGB, lọc Bilinear, Clamp, không mipmap, không nén và kích thước tối đa 2048 px. Tên Bundles chỉ là đường dẫn thư mục. Bạn có thể gán nhóm Addressables hoặc AssetBundle theo dự án.
3. Với ảnh có đuôi `_9slice`, chọn **Image → Type → Sliced** và bật **Fill Center**. Các số trong bảng là pixel ảnh gốc, theo thứ tự **trái / phải / trên / dưới**. Trường `spriteBorder` của Unity dùng **trái / dưới / phải / trên**. Các tệp metadata đã chuyển đúng thứ tự này.
4. Với nút dài, gán ảnh `normal` cho Image, chọn **Transition → Sprite Swap** rồi gán ảnh `pressed` cho Pressed Sprite. Dùng TextMeshPro với font hỗ trợ tiếng Việt cho nhãn, tên, điểm, mã phòng và thời gian. Chữ minh hoạ trong preview nằm ở lớp riêng. Logo, nút Á, chữ hiệu ứng và các số cộng trừ đã có sẵn trong ảnh tương ứng.
5. Bật **Preserve Aspect** cho nhân vật, logo và icon. Nền có thể dùng **Aspect Ratio Fitter → Envelope Parent** và cắt phần dư theo màn hình. Với `slot_focus.png`, đặt ảnh nhân vật ở giữa hai lớp khung và `slot_tick.png` để dấu tích luôn nằm phía trước.

## Điểm neo và thứ tự vẽ

| Nhóm | Pivot theo pixel từ góc trái dưới | Pivot chuẩn hoá |
|---|---:|---:|
| idle, shooter, aa | 256 / 8 | 0.5 / 0.015625 |
| win | 512 / 16 | 0.5 / 0.015625 |
| avatar | 128 / 128 | 0.5 / 0.5 |
| UI, nền và hiệu ứng | Tâm ảnh | 0.5 / 0.5 |

- Giữ cùng vị trí Transform khi đổi tư thế. Các khung nhân vật có khoảng trong suốt để giữ điểm chân cố định, kể cả khi có tai dài, đuôi hoặc súng. Có thể lật ngang hình người bắn khi đổi hướng.
- Lần lượt đặt nền, vầng sáng `fx_glow_*`, vòng `fx_ring_*`, nhân vật, chữ và tia nhấn. Dùng tím cho trạng thái thường, vàng cho người bắn, xanh lá khi đúng và đỏ khi sai. Vầng sáng tròn có alpha cao ở tâm và giảm dần về mép.
- Ở màn thắng, đặt `rays.png` sau nhân vật và xoay quanh tâm. Lật ngang `laurel.png` để tạo cặp nguyệt quế. Có thể dùng cả cụm pháo giấy hoặc phát từng mảnh bằng Particle System.
- Các hình được vẽ lại theo ảnh tham khảo. Tư thế thắng được tách và đưa về khung 1024 px từ bản vẽ nhiều tư thế. Ảnh, kích thước, alpha, pivot, viền và mã định danh đã được kiểm tra trên tệp. Bản ghép mô phỏng giao diện bên ngoài Unity. Chưa chạy thử trong Unity Editor.

## Nhân vật

Mỗi hàng nằm dưới `Assets/Game/Bundles/Characters/`. Cột đầu là tên thư mục. Tên `Kid` dành cho bé tóc mái. Các ảnh dưới đây không dùng 9-slice.

| Thư mục | Ngồi | Cầm súng | Hét | Chân dung | Thắng |
|---|---|---|---|---|---|
| **Fox** | [idle.png](Assets/Game/Bundles/Characters/Fox/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Fox/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Fox/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Fox/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Fox/win.png) · 1024×1024 |
| **Meo** | [idle.png](Assets/Game/Bundles/Characters/Meo/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Meo/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Meo/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Meo/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Meo/win.png) · 1024×1024 |
| **Pingu** | [idle.png](Assets/Game/Bundles/Characters/Pingu/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Pingu/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Pingu/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Pingu/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Pingu/win.png) · 1024×1024 |
| **Doggo** | [idle.png](Assets/Game/Bundles/Characters/Doggo/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Doggo/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Doggo/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Doggo/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Doggo/win.png) · 1024×1024 |
| **Bear** | [idle.png](Assets/Game/Bundles/Characters/Bear/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Bear/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Bear/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Bear/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Bear/win.png) · 1024×1024 |
| **Bunny** | [idle.png](Assets/Game/Bundles/Characters/Bunny/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Bunny/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Bunny/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Bunny/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Bunny/win.png) · 1024×1024 |
| **Panda** | [idle.png](Assets/Game/Bundles/Characters/Panda/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Panda/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Panda/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Panda/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Panda/win.png) · 1024×1024 |
| **Pig** | [idle.png](Assets/Game/Bundles/Characters/Pig/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Pig/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Pig/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Pig/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Pig/win.png) · 1024×1024 |
| **Frog** | [idle.png](Assets/Game/Bundles/Characters/Frog/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Frog/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Frog/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Frog/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Frog/win.png) · 1024×1024 |
| **Mouse** | [idle.png](Assets/Game/Bundles/Characters/Mouse/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Mouse/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Mouse/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Mouse/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Mouse/win.png) · 1024×1024 |
| **Duck** | [idle.png](Assets/Game/Bundles/Characters/Duck/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Duck/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Duck/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Duck/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Duck/win.png) · 1024×1024 |
| **Monkey** | [idle.png](Assets/Game/Bundles/Characters/Monkey/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Monkey/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Monkey/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Monkey/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Monkey/win.png) · 1024×1024 |
| **Tiger** | [idle.png](Assets/Game/Bundles/Characters/Tiger/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Tiger/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Tiger/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Tiger/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Tiger/win.png) · 1024×1024 |
| **Koala** | [idle.png](Assets/Game/Bundles/Characters/Koala/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Koala/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Koala/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Koala/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Koala/win.png) · 1024×1024 |
| **Kid** | [idle.png](Assets/Game/Bundles/Characters/Kid/idle.png) · 512×512 | [shooter.png](Assets/Game/Bundles/Characters/Kid/shooter.png) · 512×512 | [aa.png](Assets/Game/Bundles/Characters/Kid/aa.png) · 512×512 | [avatar.png](Assets/Game/Bundles/Characters/Kid/avatar.png) · 256×256 | [win.png](Assets/Game/Bundles/Characters/Kid/win.png) · 1024×1024 |

## Giao diện, nền và hiệu ứng

Mỗi tiêu đề bên dưới là đường dẫn tính từ `Assets/Game/Bundles/`. Dấu gạch ngang ở cột viền cho biết ảnh dùng kiểu Simple.

### `UI/Common/Arts/`

| Ảnh | Công dụng | Rộng × cao (px) | Trái / phải / trên / dưới (px) |
|---|---|---:|---:|
| [btn_aa_normal.png](Assets/Game/Bundles/UI/Common/Arts/btn_aa_normal.png) | Nút Á có chữ · thường | 320 × 320 | — |
| [btn_aa_pressed.png](Assets/Game/Bundles/UI/Common/Arts/btn_aa_pressed.png) | Nút Á có chữ · nhấn | 320 × 320 | — |
| [btn_back.png](Assets/Game/Bundles/UI/Common/Arts/btn_back.png) | Quay lại | 144 × 144 | — |
| [btn_close.png](Assets/Game/Bundles/UI/Common/Arts/btn_close.png) | Đóng | 144 × 144 | — |
| [btn_help.png](Assets/Game/Bundles/UI/Common/Arts/btn_help.png) | Trợ giúp | 144 × 144 | — |
| [btn_pause.png](Assets/Game/Bundles/UI/Common/Arts/btn_pause.png) | Tạm dừng | 144 × 144 | — |
| [btn_purple_normal_9slice.png](Assets/Game/Bundles/UI/Common/Arts/btn_purple_normal_9slice.png) | Nút tím trống · thường | 448 × 156 | 68 / 68 / 64 / 80 |
| [btn_purple_pressed_9slice.png](Assets/Game/Bundles/UI/Common/Arts/btn_purple_pressed_9slice.png) | Nút tím trống · nhấn | 448 × 156 | 68 / 68 / 76 / 78 |
| [btn_red_normal_9slice.png](Assets/Game/Bundles/UI/Common/Arts/btn_red_normal_9slice.png) | Nút đỏ trống · thường | 448 × 156 | 68 / 68 / 64 / 80 |
| [btn_red_pressed_9slice.png](Assets/Game/Bundles/UI/Common/Arts/btn_red_pressed_9slice.png) | Nút đỏ trống · nhấn | 448 × 156 | 68 / 68 / 76 / 78 |
| [btn_round_yellow_normal.png](Assets/Game/Bundles/UI/Common/Arts/btn_round_yellow_normal.png) | Nút tròn vàng trống · thường | 320 × 320 | — |
| [btn_round_yellow_pressed.png](Assets/Game/Bundles/UI/Common/Arts/btn_round_yellow_pressed.png) | Nút tròn vàng trống · nhấn | 320 × 320 | — |
| [btn_settings.png](Assets/Game/Bundles/UI/Common/Arts/btn_settings.png) | Cài đặt | 144 × 144 | — |
| [btn_yellow_normal_9slice.png](Assets/Game/Bundles/UI/Common/Arts/btn_yellow_normal_9slice.png) | Nút vàng trống · thường | 448 × 156 | 68 / 68 / 64 / 80 |
| [btn_yellow_pressed_9slice.png](Assets/Game/Bundles/UI/Common/Arts/btn_yellow_pressed_9slice.png) | Nút vàng trống · nhấn | 448 × 156 | 68 / 68 / 76 / 78 |
| [cont_cream_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_cream_9slice.png) | Panel kem | 384 × 304 | 72 / 72 / 72 / 88 |
| [cont_goal_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_goal_9slice.png) | Thanh mục tiêu điểm | 412 × 92 | 36 / 36 / 36 / 36 |
| [cont_name_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_name_9slice.png) | Nhãn tên | 220 × 68 | 36 / 36 / 32 / 32 |
| [cont_navy_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_navy_9slice.png) | Panel tạm dừng tím than | 356 × 280 | 64 / 64 / 64 / 64 |
| [cont_players_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_players_9slice.png) | Số người trong phòng | 272 × 112 | 60 / 60 / 54 / 54 |
| [cont_room_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_room_9slice.png) | Mã phòng | 632 × 112 | 60 / 60 / 54 / 54 |
| [cont_scoreboard_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_scoreboard_9slice.png) | Bảng điểm dọc | 320 × 448 | 40 / 40 / 40 / 40 |
| [cont_tag_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_tag_9slice.png) | Nhãn tiêu đề | 356 × 80 | 42 / 42 / 38 / 38 |
| [cont_timer_9slice.png](Assets/Game/Bundles/UI/Common/Arts/cont_timer_9slice.png) | Đồng hồ đếm ngược | 320 × 112 | 60 / 60 / 54 / 54 |
| [ico_back.png](Assets/Game/Bundles/UI/Common/Arts/ico_back.png) | Icon · Quay lại | 144 × 124 | — |
| [ico_check.png](Assets/Game/Bundles/UI/Common/Arts/ico_check.png) | Icon · Dấu tích | 132 × 108 | — |
| [ico_clock.png](Assets/Game/Bundles/UI/Common/Arts/ico_clock.png) | Icon · Đồng hồ | 112 × 128 | — |
| [ico_close.png](Assets/Game/Bundles/UI/Common/Arts/ico_close.png) | Icon · Đóng | 120 × 120 | — |
| [ico_copy.png](Assets/Game/Bundles/UI/Common/Arts/ico_copy.png) | Icon · Sao chép | 128 × 132 | — |
| [ico_crown.png](Assets/Game/Bundles/UI/Common/Arts/ico_crown.png) | Icon · Vương miện | 132 × 104 | — |
| [ico_exit.png](Assets/Game/Bundles/UI/Common/Arts/ico_exit.png) | Icon · Thoát phòng | 128 × 124 | — |
| [ico_help.png](Assets/Game/Bundles/UI/Common/Arts/ico_help.png) | Icon · Trợ giúp | 88 × 124 | — |
| [ico_home.png](Assets/Game/Bundles/UI/Common/Arts/ico_home.png) | Icon · Về phòng chờ | 128 × 124 | — |
| [ico_join.png](Assets/Game/Bundles/UI/Common/Arts/ico_join.png) | Icon · Vào phòng | 128 × 124 | — |
| [ico_lock.png](Assets/Game/Bundles/UI/Common/Arts/ico_lock.png) | Icon · Ổ khoá | 108 × 132 | — |
| [ico_pause.png](Assets/Game/Bundles/UI/Common/Arts/ico_pause.png) | Icon · Tạm dừng | 88 × 108 | — |
| [ico_play.png](Assets/Game/Bundles/UI/Common/Arts/ico_play.png) | Icon · Bắt đầu hoặc tiếp tục | 108 × 120 | — |
| [ico_players.png](Assets/Game/Bundles/UI/Common/Arts/ico_players.png) | Icon · Người chơi | 128 × 108 | — |
| [ico_retry.png](Assets/Game/Bundles/UI/Common/Arts/ico_retry.png) | Icon · Chơi lại | 120 × 124 | — |
| [ico_settings.png](Assets/Game/Bundles/UI/Common/Arts/ico_settings.png) | Icon · Cài đặt | 128 × 128 | — |

### `UI/Home/Arts/`

| Ảnh | Công dụng | Rộng × cao (px) | Trái / phải / trên / dưới (px) |
|---|---|---:|---:|
| [bg_home.png](Assets/Game/Bundles/UI/Home/Arts/bg_home.png) | Phố nắng | 1920 × 1080 | — |
| [logo.png](Assets/Game/Bundles/UI/Home/Arts/logo.png) | Logo Bằng Á và súng đồ chơi | 1200 × 396 | — |
| [mascot_fox.png](Assets/Game/Bundles/UI/Home/Arts/mascot_fox.png) | Fox giơ súng chéo lên bên phải | 856 × 1024 | — |

### `UI/Lobby/Arts/`

| Ảnh | Công dụng | Rộng × cao (px) | Trái / phải / trên / dưới (px) |
|---|---|---:|---:|
| [bg_lobby.png](Assets/Game/Bundles/UI/Lobby/Arts/bg_lobby.png) | Phòng chờ | 1920 × 1080 | — |
| [cont_picker_9slice.png](Assets/Game/Bundles/UI/Lobby/Arts/cont_picker_9slice.png) | Panel chọn nhân vật | 404 × 264 | 60 / 60 / 60 / 68 |
| [slot_focus.png](Assets/Game/Bundles/UI/Lobby/Arts/slot_focus.png) | Ô đang chọn, chưa có dấu tích | 200 × 200 | — |
| [slot_locked.png](Assets/Game/Bundles/UI/Lobby/Arts/slot_locked.png) | Ô khoá kèm ổ khoá | 200 × 200 | — |
| [slot_normal.png](Assets/Game/Bundles/UI/Lobby/Arts/slot_normal.png) | Ô thường | 200 × 200 | — |
| [slot_selected.png](Assets/Game/Bundles/UI/Lobby/Arts/slot_selected.png) | Ô đã chọn kèm dấu tích | 200 × 200 | — |
| [slot_tick.png](Assets/Game/Bundles/UI/Lobby/Arts/slot_tick.png) | Dấu tích rời để đặt trên nhân vật | 88 × 88 | — |

### `UI/Result/Arts/`

| Ảnh | Công dụng | Rộng × cao (px) | Trái / phải / trên / dưới (px) |
|---|---|---:|---:|
| [divider.png](Assets/Game/Bundles/UI/Result/Arts/divider.png) | Vạch ngăn cột | 8 × 240 | — |
| [panel_9slice.png](Assets/Game/Bundles/UI/Result/Arts/panel_9slice.png) | Nền bảng kết quả | 640 × 380 | 72 / 72 / 72 / 88 |
| [ribbon.png](Assets/Game/Bundles/UI/Result/Arts/ribbon.png) | Ruy băng vàng trống | 956 × 216 | — |

### `UI/Win/Arts/`

| Ảnh | Công dụng | Rộng × cao (px) | Trái / phải / trên / dưới (px) |
|---|---|---:|---:|
| [bg_win.png](Assets/Game/Bundles/UI/Win/Arts/bg_win.png) | Khán đài và nền vàng | 1920 × 1080 | — |
| [laurel.png](Assets/Game/Bundles/UI/Win/Arts/laurel.png) | Nhánh trái, lật ngang cho bên phải | 268 × 400 | — |
| [rays.png](Assets/Game/Bundles/UI/Win/Arts/rays.png) | Lớp tia sáng có thể xoay | 1536 × 1536 | — |

### `Gameplay/Arts/`

| Ảnh | Công dụng | Rộng × cao (px) | Trái / phải / trên / dưới (px) |
|---|---|---:|---:|
| [bg_gameplay.png](Assets/Game/Bundles/Gameplay/Arts/bg_gameplay.png) | Sàn tím nhìn từ trên xuống | 1920 × 1080 | — |
| [fx_aa_green.png](Assets/Game/Bundles/Gameplay/Arts/fx_aa_green.png) | Á xanh kèm tia nhấn | 408 × 220 | — |
| [fx_aa_red.png](Assets/Game/Bundles/Gameplay/Arts/fx_aa_red.png) | Á đỏ kèm tia nhấn | 408 × 220 | — |
| [fx_bang.png](Assets/Game/Bundles/Gameplay/Arts/fx_bang.png) | BANG! kiểu truyện tranh | 568 × 340 | — |
| [fx_confetti.png](Assets/Game/Bundles/Gameplay/Arts/fx_confetti.png) | Cụm pháo giấy | 1496 × 680 | — |
| [fx_confetti_blue.png](Assets/Game/Bundles/Gameplay/Arts/fx_confetti_blue.png) | Mảnh pháo giấy xanh dương | 76 × 88 | — |
| [fx_confetti_gold.png](Assets/Game/Bundles/Gameplay/Arts/fx_confetti_gold.png) | Mảnh pháo giấy vàng | 76 × 88 | — |
| [fx_confetti_green.png](Assets/Game/Bundles/Gameplay/Arts/fx_confetti_green.png) | Mảnh pháo giấy xanh lá | 76 × 88 | — |
| [fx_confetti_purple.png](Assets/Game/Bundles/Gameplay/Arts/fx_confetti_purple.png) | Mảnh pháo giấy tím | 76 × 88 | — |
| [fx_confetti_red.png](Assets/Game/Bundles/Gameplay/Arts/fx_confetti_red.png) | Mảnh pháo giấy đỏ | 76 × 88 | — |
| [fx_glow_green.png](Assets/Game/Bundles/Gameplay/Arts/fx_glow_green.png) | Vầng sáng tròn · đúng | 512 × 512 | — |
| [fx_glow_purple.png](Assets/Game/Bundles/Gameplay/Arts/fx_glow_purple.png) | Vầng sáng tròn · thường | 512 × 512 | — |
| [fx_glow_red.png](Assets/Game/Bundles/Gameplay/Arts/fx_glow_red.png) | Vầng sáng tròn · sai | 512 × 512 | — |
| [fx_glow_yellow.png](Assets/Game/Bundles/Gameplay/Arts/fx_glow_yellow.png) | Vầng sáng tròn · người bắn | 512 × 512 | — |
| [fx_marks_green.png](Assets/Game/Bundles/Gameplay/Arts/fx_marks_green.png) | Tia nhấn · đúng | 152 × 132 | — |
| [fx_marks_red.png](Assets/Game/Bundles/Gameplay/Arts/fx_marks_red.png) | Tia nhấn · sai | 152 × 132 | — |
| [fx_marks_yellow.png](Assets/Game/Bundles/Gameplay/Arts/fx_marks_yellow.png) | Tia nhấn · người bắn | 152 × 132 | — |
| [fx_minus_1.png](Assets/Game/Bundles/Gameplay/Arts/fx_minus_1.png) | −1 đỏ | 180 × 164 | — |
| [fx_muzzle.png](Assets/Game/Bundles/Gameplay/Arts/fx_muzzle.png) | Tia ở nòng súng | 168 × 140 | — |
| [fx_plus_1.png](Assets/Game/Bundles/Gameplay/Arts/fx_plus_1.png) | +1 xanh | 208 × 160 | — |
| [fx_plus_2.png](Assets/Game/Bundles/Gameplay/Arts/fx_plus_2.png) | +2 xanh | 240 × 160 | — |
| [fx_ring_green.png](Assets/Game/Bundles/Gameplay/Arts/fx_ring_green.png) | Vòng dưới chân · đúng | 512 × 248 | — |
| [fx_ring_purple.png](Assets/Game/Bundles/Gameplay/Arts/fx_ring_purple.png) | Vòng dưới chân · thường | 512 × 248 | — |
| [fx_ring_red.png](Assets/Game/Bundles/Gameplay/Arts/fx_ring_red.png) | Vòng dưới chân · sai | 512 × 248 | — |
| [fx_ring_yellow.png](Assets/Game/Bundles/Gameplay/Arts/fx_ring_yellow.png) | Vòng dưới chân · người bắn | 512 × 248 | — |
| [fx_sparkle.png](Assets/Game/Bundles/Gameplay/Arts/fx_sparkle.png) | Sao lấp lánh | 136 × 136 | — |


<details>
<summary>Phụ lục · Câu lệnh tạo hình</summary>

Các minh họa được tạo bằng công cụ tạo ảnh tích hợp, dựa trên ảnh mẫu sáu màn hình. Nút, icon, panel và hiệu ứng được dựng bằng đường nét và chuyển sắc để kiểm soát kích thước, kênh alpha và mép cắt. Mẫu chung bên dưới thay `@` bằng mô tả tương ứng cho từng nhân vật. Phần tiếng Anh giữ nội dung lệnh đầu vào để tiện dựng lại.

#### Mẫu bốn tư thế

```text
Use the attached six-panel game concept as visual reference ONLY, study the mascot drawings in top left and middle left, replicate that exact rendering. Deliver ONE square 2048x2048 transparent 2x2 production sprite sheet of FOUR separate full body poses of ONE and THE SAME mascot. Character: @. Match the sample's hand drawn chibi 2D style precisely: chunky uneven dark chocolate brown ink outlines, warm soft brush painted shading, small cream highlights, blushing pink cheeks, large rounded head 2/3 of height, tiny plump body, small dark expressive eyes, very simple mouth. No added costume. Slightly overhead 3/4 game view. 
TOP LEFT: sitting happily idle, front paws resting, hind feet projecting forward, sweet smile at camera.
TOP RIGHT: sitting, turning to viewer's RIGHT holding out a bright BLUE toy water pistol matching the sample with a gold yellow trigger, blue barrel and orange and yellow rim, aiming right, both paws on the toy. Keep face visible.
BOTTOM LEFT: seated with BOTH arms fully raised out beside the head, eyes tightly shut in > < shape, mouth wide open yelling with pink tongue like title cat. No gun.
BOTTOM RIGHT: winning pose like lower left screen, full body, standing, wide joyous open smile, waving one hand high and holding up the same BLUE toy water pistol diagonally to the upper left with other hand. No crown.
Center one complete pose in each quadrant, uniform size, wide clear gaps across horizontal and vertical center lines and outside edges. Isolated figures, real transparent background. Absolutely no ground shadows, no text, no UI, no frames, no marks beyond characters, no halos or white outlines. Do NOT render the reference screens.
```

**Fox**

Fox, the identical orange fox from the title screen and win panel. Signature black wayfarer sunglasses with grey shine, white cheeks blending to muzzle, cream belly, warm orange bushy tail with a white tip, dark chocolate paws, triangle ears with dark tips. In shouting pose only slide glasses onto forehead above the squeezed eyes. In victory face the left and aim the toy up at left with other paw waving, precisely like the bottom left screen.

**Meo**

Meo, exactly the ivory white kitten on the right of the fox on the title screen, round cheeks, triangular ears pink inside, pink paw beans, tiny pink nose, small smiling cat mouth, curling white tail, peach shaded white fur, no accessories.

**Pingu**

Pingu, the exact plump navy-blue penguin on the right of title screen. Blue flippers, large creamy white heart-shaped face patch which flows into the white belly. Tiny dark blue feather tuft, very small amber yellow beak and little yellow feet. No other markings, no accessories. Shouting with open beak and raised flippers.

**Doggo**

Doggo, the exact little light ginger honey shiba inu pup sitting at right in the middle left gameplay screen, with creamy white underside, paired white oval eyebrows, cream cheeks and muzzle, dark tiny nose, prick ears with pink inside and a curled cream tipped tail. No accessories.

**Bear**

Bear, the EXACT chubby little cinnamon brown bear at left of the title screen. Small round ears with dark brown centers, darker brown tufts at top of his head, small round tan muzzle with triangular black nose and cute simple mouth, tan brown belly, stubby legs. No accessories.

**Bunny**

Bunny, the exact soft pastel pink rabbit next to the fox on the title page. Two rounded long ears with pink insides, leaning slightly sideways, light blush pink fur, ivory belly, small cotton tail, tiny nose. No accessories.

**Panda**

Panda, adorable ivory and charcoal chibi baby giant panda with dark charcoal round ears, two black eye patches with little catchlights in the eyes, ivory head and belly, dark paws.

**Pig**

Pig, peach pink chibi baby piglet with little folded darker pink ears, tiny rose oval snout with two dots, tiny curly pig tail, darker pink feet, pale tummy.

**Frog**

Frog, lime green chibi tree frog with two round eye bumps on top of its head, a soft cream oval belly, wide little smile, tiny softly webbed limbs.

**Mouse**

Mouse, pastel cool periwinkle-gray baby mouse with two large round ears with rosy pink centers, tiny pink nose, two little whiskers, creamy tummy and a fine curling pink tail.

**Duck**

Duck, chubby buttery yellow little baby duckling, cute curled feather tuft, little wings, orange webbed feet and small tangerine duck bill, pale yellow tummy.

**Monkey**

Monkey, tiny cocoa brown chibi monkey with round ear discs, warm cream face patch, a single dark hair curl on forehead, tan tummy, long curved thin monkey tail.

**Tiger**

Tiger, round chibi tiger cub with bright orange fur, symmetrical chocolate brown stripes, rounded ears, cream cheeks, little pink nose, pale belly and a striped tail.

**Koala**

Koala, chubby silver blue-gray koala cub with oversized fluffy round ears with pale cream centers, black oval koala nose, white bib, little dark paw tips.

**Kid**

a cute chibi Vietnamese human kid with big round head and very short limbs like these mascots, peach skin, short dark chocolate bowl haircut with chunky blunt bangs, rosy cheeks, sunny yellow T-shirt with a small white star, blue shorts and red sneakers. Fully clothed. Both little hands visible.

#### Nhóm avatar 1

```text
Use the attached six-screen game UI as STYLE reference. Make a single landscape 3:2 grid of exactly SIX SEPARATE face-only transparent chibi head sprites, arranged 3 columns x 2 rows. Read left to right, then next row, characters in EXACT order: 
1. Fox, the identical orange fox from the title screen and win panel
2. Meo, exactly the ivory white kitten on the right of the fox on the title screen, round cheeks, triangular ears pink inside, pink paw beans, tiny pink nose, small smiling cat mouth, curling white tail, peach shaded white fur, no accessories
3. Pingu, the exact plump navy-blue penguin on the right of title screen
4. Doggo, the exact little light ginger honey shiba inu pup sitting at right in the middle left gameplay screen, with creamy white underside, paired white oval eyebrows, cream cheeks and muzzle, dark tiny nose, prick ears with pink inside and a curled cream tipped tail
5. Bear, the EXACT chubby little cinnamon brown bear at left of the title screen
6. Bunny, the exact soft pastel pink rabbit next to the fox on the title page. 
Show just their cute oversized round heads, with ears, small happy smile, looking straight forward as the little player avatar icons in middle left scoreboard of reference. NO neck, NO body, NO clothing or arms, NO captions or text, no borders or props, no white stroke, NO badges or circles behind them; all heads floating isolated on transparent canvas. Same size, evenly spaced regular grid, leave a clear gap between adjacent faces and border. Replicate the loose dark chocolate thick ink outlines, tiny smiling mouths and simple expressive eyes, soft peach blush, little light gleams and gently brushed cel shadows of this game's baby characters from top left panel, strictly flat 2D artwork.
```

#### Nhóm avatar 2

```text
Use the attached six-screen game UI as STYLE reference. Make a single landscape 3:2 grid of exactly SIX SEPARATE face-only transparent chibi head sprites, arranged 3 columns x 2 rows. Read left to right, then next row, characters in EXACT order: 
1. Panda, adorable ivory and charcoal chibi baby giant panda with dark charcoal round ears, two black eye patches with little catchlights in the eyes, ivory head and belly, dark paws
2. Pig, peach pink chibi baby piglet with little folded darker pink ears, tiny rose oval snout with two dots, tiny curly pig tail, darker pink feet, pale tummy
3. Frog, lime green chibi tree frog with two round eye bumps on top of its head, a soft cream oval belly, wide little smile, tiny softly webbed limbs
4. Mouse, pastel cool periwinkle-gray baby mouse with two large round ears with rosy pink centers, tiny pink nose, two little whiskers, creamy tummy and a fine curling pink tail
5. Duck, chubby buttery yellow little baby duckling, cute curled feather tuft, little wings, orange webbed feet and small tangerine duck bill, pale yellow tummy
6. Monkey, tiny cocoa brown chibi monkey with round ear discs, warm cream face patch, a single dark hair curl on forehead, tan tummy, long curved thin monkey tail. 
Show just their cute oversized round heads, with ears, small happy smile, looking straight forward as the little player avatar icons in middle left scoreboard of reference. NO neck, NO body, NO clothing or arms, NO captions or text, no borders or props, no white stroke, NO badges or circles behind them; all heads floating isolated on transparent canvas. Same size, evenly spaced regular grid, leave a clear gap between adjacent faces and border. Replicate the loose dark chocolate thick ink outlines, tiny smiling mouths and simple expressive eyes, soft peach blush, little light gleams and gently brushed cel shadows of this game's baby characters from top left panel, strictly flat 2D artwork.
```

#### Nhóm avatar 3

```text
Use the attached six-screen game UI as STYLE reference. Make a single wide 3:1 strip of 3 SEPARATE face-only transparent chibi head sprites, arranged in ONE row of 3. Read left to right, characters in EXACT order: 
1. Tiger, round chibi tiger cub with bright orange fur, symmetrical chocolate brown stripes, rounded ears, cream cheeks, little pink nose, pale belly and a striped tail
2. Koala, chubby silver blue-gray koala cub with oversized fluffy round ears with pale cream centers, black oval koala nose, white bib, little dark paw tips
3. a cute chibi Vietnamese human kid with big round head and very short limbs like these mascots, peach skin, short dark chocolate bowl haircut with chunky blunt bangs, rosy cheeks, sunny yellow T-shirt with a small white star, blue shorts and red sneakers. 
Show just their cute oversized round heads, with ears, small happy smile, looking straight forward as the little player avatar icons in middle left scoreboard of reference. NO neck, NO body, NO clothing or arms, NO captions or text, no borders or props, no white stroke, NO badges or circles behind them; all heads floating isolated on transparent canvas. Same size, evenly spaced regular grid, leave a clear gap between adjacent faces and border. Replicate the loose dark chocolate thick ink outlines, tiny smiling mouths and simple expressive eyes, soft peach blush, little light gleams and gently brushed cel shadows of this game's baby characters from top left panel, strictly flat 2D artwork.
```

#### Avatar Fox

```text
Avatar portrait for the fox in this attached 2x2 character sheet. Extract and complete just the single head of the smiling orange fox wearing BLACK SUNGLASSES from the upper left pose. Keep dark brown ears tips, cute cheek tufts, orange fur, cream muzzle, tongue and cool shiny black sunglasses EXACTLY as drawn. Show one isolated round cartoon head facing front. No body, paws or neck. No background, no frame, no text or stickers. Single centered avatar in a square transparent canvas. Match the original face really closely, same 2D rendering and brown contour.
```

#### Fox ở màn chính

```text
One single standalone full body game mascot sprite of the exact orange fox in the attached model sheet. This time a specific pose for the title screen. Combine face of top left and gun of top right. Standing upright, leaning back happily, looking upwards toward viewer's RIGHT with smiling open mouth & pink tongue, cool BLACK sunglasses on eyes. His paw on viewer's LEFT is bent in a fist near his chest like an excited cheer. Paw on viewer's RIGHT holds the same blue toy water pistol high diagonally upward to viewer's RIGHT at a 43 degree angle by his temple, orange rim and gold handle, clear of his head. Feet together. Keep the tail behind body. Preserve his original design, proportions, rounded muzzle, natural orange fur, cream belly and dark paws, black sunglasses, hand-drawn brown outlines and 2D brush shading, identical to this sheet. No props other than his water pistol, no UI, no text, no ground shadow, no outlines beyond the actual drawing. One isolated fox centered on transparent background, no clipping, NO multiple poses.
```

#### Phố

```text
Repaint the backdrop of TOP LEFT panel of the attached reference as a standalone full-bleed game background illustration. 16:9 landscape 1920x1080. Bright cheerful sky blue city on sunny day. Upper half clear luminous blue gradient sky, puffy clouds left and right, low pastel peach storefronts with balconies, soft blue distant skyline and lush rounded green leafy trees and potted plants at edges, mellow sunlit warm street pavement at very bottom. Keep middle open and ready for overlay. Soft, slightly defocused painterly chibi cartoon 2D art exactly as reference, rich stylized light with gentle purple shadows. Exclude all characters, people, letters, logos, signs, buttons, UI and foreground elements from sample. Just the environment, extend the view naturally behind everything. No frame.
```

#### Phòng chờ

```text
Repaint the background only behind TOP RIGHT panel as a full bleed beautiful 16:9 horizontal 1920x1080 illustration for a cozy chibi party game. A warm sunlit playroom, slightly overhead view of pale honey-colored wooden floor, lavender walls, glowing window and pastel curtains at back, low wooden bookshelves full of books and toys, plush pillows, soft golden glowing lamp, large leafy indoor plants on left and right at edges. A few toy blocks near edges. Open uncluttered center floor, all furnishings pushed toward perimeter. Match exact sample's soft focused 2D painterly cartoon brush strokes, peach sunlight, soft purple shadows, warm atmosphere. Absolutely no characters or UI, no text, no logos, no borders, no screen divisions. Only the background, fully illustrated.
```

#### Sàn chơi

```text
Reconstruct ONLY the background hidden behind the MIDDLE LEFT gameplay screen from this reference. One full bleed 16:9 landscape 1920x1080 painted chibi 2D cartoon game backdrop. Very high overhead tabletop camera looking DOWN at a lavender-purple play room FLOOR, evening lighting. Large muted violet circular rug at center seen as a wide oval in perspective, almost blends into purple floor, with delicate concentric stitched rim, faint subtle star pattern. Rug center x51% y56%, spans about 65% of frame width and 75% of height. Match sample precisely. Soft star patterns and soft violet light on floor. Keep 85% of scene EMPTY. Just along extreme edges and corners, foreshortened wooden low shelving and books, little toys, game controller, leafy potted houseplants, cushions and amber pools of cozy light. Soft hand painted shadows, indigo vignetting at edges and warm highlights. NO characters, lettering, rings for players, glows, UI, numbers, dividers, or text. No horizon, no walls. Just the empty environment ready for gameplay.
```

#### Nền chiến thắng

```text
Use attached reference, reproduce ONLY the empty background behind the BOTTOM LEFT victory screen. One full bleed 16:9 landscape 1920x1080. Brilliant golden yellow cream light at the center of the sky, pastel sunny yellow broad radial sunburst rays, peach and golden orange edges, soft purple buildings barely visible far sides, rows of simple backlit muted purple silhouettes of little cheering audience members near lower quarter of frame with raised paws, little bushes at bottom corners. Silhouettes only, no faces. Middle foreground completely free for winning character later. Exact same 2D hand painted chibi game environment art and dreamy warm light. NO visible hero character, no confetti or decorations, no text, no UI, no crowns, buttons, frames or laurel. Just the full background.
```

#### Logo gốc

```text
Extract and faithfully redraw ONLY the complete Bằng Á title graphic at the top of the top left panel of the attached game UI in high resolution. Wide horizontal 3:1 composition with TRANSPARENT background around it, tightly cropped. It must match title drawing exactly, including little blue and gold toy water gun on the right, warm yellow orange candy letter gradients, heavy dark chocolate outline, thick brown extrusion and narrow clean white sticker cut line. Vietnamese lettering must exactly read “Bằng Á” (capital B, lower ằ which is a with breve and grave, lower n, lower g, space, uppercase Á with acute). Preserve correct localized text. NO new elements, no sparkles, no mascot, no background, no extra text, no panel or frame. Center it large and uncropped.
```

#### Dấu tiếng Việt trên logo

```text
Precise Vietnamese spelling edit to this logo. KEEP the entire cute gold lettering and blue toy water pistol, white sticker border and transparent background. There is a missing accent. Currently the second letter ă has a smile shaped breve on it but NO GRAVE MARK. Add one gold short slanting stroke like a backslash, a grave tone mark "`" OVER the little cup-shaped breve above letter a, to turn ă into ằ, TWO DIACRITICS vertically stacked. The final text MUST be exactly "Bằng Á". The second letter ằ must show two accent marks - a curved breve below, a slanted grave mark above tilted from top left toward bottom right. Leave extra transparent space above the logo so both marks fit. Do not change the last capital Á with acute accent. Keep all letters and the gun entirely visible. NO other text, graphics or effects.
```

</details>

