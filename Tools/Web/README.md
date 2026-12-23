# Đưa Bằng Á lên web

Push code lên `main` là GitHub tự làm (`.github/workflows/web.yml`):

1. Máy Mac có Unity build bản web, không dựng lại prefab hay scene.
2. Server chỉ được thay khi luật chơi, gói tin hoặc code server đổi. Đổi hình, âm thanh thì server chạy tiếp, không ai bị văng.
3. Bản web lên Cloudflare Pages. Ai mở trang sau đó là vào bản mới; tab đang mở sẵn thì tự tải bản mới khi về màn chính.

Chạy tay: GitHub > Actions > "Đưa game lên web" > Run workflow.

## Cài lần đầu

| Ở đâu | Làm gì |
|---|---|
| Unity Hub trên Mac build | Installs > 6000.3.x > Add modules > Web Build Support |
| GitHub > Settings > Actions > Runners | New self-hosted runner > macOS, làm theo hướng dẫn, rồi `./svc.sh install` và `./svc.sh start` |
| Render | New > Blueprint > chọn repo này (đọc `render.yaml`) |
| GitHub > Settings > Secrets and variables > Actions | các mục dưới đây |

| Loại | Tên | Lấy ở đâu |
|---|---|---|
| Secret | `RENDER_DEPLOY_HOOK` | Render > bang-a-server > Settings > Deploy Hook |
| Secret | `CLOUDFLARE_API_TOKEN` | Cloudflare > My Profile > API Tokens, quyền Account / Cloudflare Pages / Edit |
| Secret | `CLOUDFLARE_ACCOUNT_ID` | Cloudflare > Workers & Pages > Account ID |
| Variable | `SERVER_HOST` | tên miền Render cấp, không có `https://` |
| Variable | `PAGES_PROJECT` | tên trang, vd. `bang-a` |

## Cần nhớ

- Đổi gói tin trong `NetMsg.cs` thì tăng `NetConst.Protocol`: trang cũ thấy lệch số sẽ tự tải lại.
- Khi server có bản mới, gói miễn phí của Render chỉ cho server cũ khoảng 30 giây để tắt, nên ván đang chơi có thể bị ngắt.
- Gói miễn phí của Render ngủ sau 15 phút vắng người. Trang web gọi server dậy ngay lúc tải game; chậm nhất khoảng 1 phút.
- Một file trên 25 MiB thì Cloudflare Pages không nhận; `prepare-deploy.sh` sẽ báo.
- File `.data` lớn dần theo hình và âm thanh, để ý khi thêm nhiều hình.

## Chạy thử trên máy

```bash
Tools/Web/build-web.sh
python3 -m http.server 8123 --directory Build/Web
```

Rồi chạy server (xem `Server/README.md`) và mở http://localhost:8123. Không có `config.js` thì trang tự trỏ vào `ws://localhost:5080/ws`.

## Đang chạy ở đâu

- Máy build: MacBook của chủ project, runner ở `~/actions-runner-bang-a`, tự bật khi đăng nhập. Máy tắt hoặc ngủ thì bản mới chờ tới khi máy bật (GitHub giữ tối đa 24 giờ); người chơi vẫn vào bản cũ.
- Server: `bang-a-server.onrender.com`.
- Đừng tăng `BuildVersion` hay chạy "Dựng lại toàn bộ": sẽ mất những chỗ chỉnh tay trong prefab và scene.
