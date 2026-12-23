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
- Server cũ chờ ván đang chơi xong, tối đa khoảng 5 phút, rồi mới tắt.
- Gói miễn phí của Render ngủ sau 15 phút vắng người. Trang web gọi server dậy ngay lúc tải game; chậm nhất khoảng 1 phút.
- Một file trên 25 MiB thì Cloudflare Pages không nhận; `prepare-deploy.sh` sẽ báo.
- File `.data` lớn dần theo hình và âm thanh, để ý khi thêm nhiều hình.

## Chạy thử trên máy

```bash
Tools/Web/build-web.sh
python3 -m http.server 8123 --directory Build/Web
```

Rồi chạy server (xem `Server/README.md`) và mở http://localhost:8123. Không có `config.js` thì trang tự trỏ vào `ws://localhost:5080/ws`.

## Trạng thái bàn giao (23/12/2026)

- Code nằm ở nhánh `web-deploy`, chưa gộp vào `main`. Gộp vào `main` là CI bắt đầu chạy.
- Máy build là MacBook của chủ project (`/Users/kandy2705/Documents/Game/bang-a`), không phải Mac mini. Không cài module Web hay runner trên Mac mini.
- Project dùng Unity 6000.3.11f1; `build-web.sh` chấp nhận mọi bản 6000.3.x có module Web Build Support.
- Đã chơi thử bản web trên máy bằng Unity 6000.6.0f1. **Chưa** build bằng 6000.3.x, chưa chạy CI, chưa build Docker, chưa thử điện thoại thật, chưa thử mic với người nói thật.
- Đã có secret `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`.

Còn lại, theo thứ tự:

1. Trên MacBook: `git fetch`, cất hoặc commit việc đang dở, rồi lấy nhánh `web-deploy`.
2. Cài module Web cho đúng Unity 6000.3.x đang dùng, chạy `Tools/Web/build-web.sh` và chơi thử (đóng Unity Editor đang mở project trước).
3. Cài self-hosted runner macOS (thư mục riêng, ngoài project).
4. Chủ project đồng ý rồi mới gộp vào `main`. Lần chạy CI đầu sẽ dừng ở bước kiểm tra vì chưa có server, không sao.
5. Render: New > Blueprint > repo bang-a; chép Deploy Hook vào secret `RENDER_DEPLOY_HOOK`.
6. Đặt variable `SERVER_HOST` và `PAGES_PROJECT`, rồi chạy tay workflow "Đưa game lên web".

Đừng tăng `BuildVersion` hay chạy "Dựng lại toàn bộ". MacBook tắt hoặc ngủ thì bản mới chờ tới khi máy bật (GitHub giữ tối đa 24 giờ); người chơi vẫn vào bản cũ bình thường.
