# Bằng Á · bản web chơi với bot

Mở `index.html` bằng trình duyệt (Chrome, Safari, Edge, Firefox) là chơi được, không cần cài gì.
Trên điện thoại: chép cả thư mục `web/` lên máy hoặc chạy một server tĩnh rồi mở bằng điện thoại cùng wifi
(ví dụ `npx http-server web` rồi vào `http://<IP máy>:8080`).

## Điều khiển
- Bắn: click (hoặc chạm) vào một người khi bạn đang cầm súng. 5 giây không bắn thì tự bắn ngẫu nhiên.
- Á: phím Space, hoặc nút Á góc dưới phải trên điện thoại.
- Tạm dừng: P, Esc hoặc nút ⏸.

## Cấu trúc
| File | Làm gì |
| --- | --- |
| `js/rules.js` | Luật chơi thuần (không đụng màn hình, âm thanh hay đồng hồ). Chạy được cả trên Node để server online dùng lại. |
| `js/bots.js` | Cách bot chơi: bắn ai, bấm Á lúc nào, độ nhạy Chậm / Vừa / Nhanh. |
| `js/stage.js` | Hiển thị: sàn, nhân vật hình tròn, súng, BANG!, Á, hào quang, +1/−1, đồng hồ (lấy từ mockup hiệu ứng). |
| `js/sound.js` | Âm thanh tạm bằng WebAudio. |
| `js/app.js` | Nối các phần: màn hình chọn bot, vòng chơi, tạm dừng, màn hình kết thúc. |
| `tests/rules.test.js` | Kiểm tra luật: `node web/tests/rules.test.js` |

Muốn chỉnh độ nhạy bot thì sửa bảng `LEVELS` trong `js/bots.js`. Muốn đổi luật thì sửa `js/rules.js`.
Thêm `?speed=2` vào cuối địa chỉ để ván chạy nhanh gấp đôi khi thử.
