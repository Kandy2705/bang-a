# Server Bằng Á (chơi online)

Server nhỏ viết bằng .NET 8, nói chuyện với Unity qua WebSocket (cổng 5080).
Luật và bot dùng **chính file Core của bản bot** (`Assets/Game/Scripts/Features/Gameplay/Core`),
gói tin dùng chung ở `Assets/Game/Scripts/Features/Online/Shared/NetMsg.cs`.
Không dùng package hay dịch vụ ngoài nào.

## Chạy trên Mac (không cần cài gì)

```bash
cd "Server/mac"
codesign -s - --force BangA.Server   # lần đầu: ký ad-hoc để macOS cho chạy
./BangA.Server                       # hoặc ./BangA.Server --port 6000
```

Cửa sổ Terminal sẽ in ra địa chỉ, ví dụ `Người cùng mạng nhập địa chỉ: 192.168.1.5:5080`.
Nếu macOS hỏi cho phép kết nối mạng đến, bấm Cho phép.
Bản `mac/BangA.Server` dành cho Mac chip Apple (M1 trở lên).

## Chạy từ mã nguồn (máy có .NET 8 SDK)

```bash
cd Server/BangA.Server
dotnet run -- --port 5080
```

## Chơi

1. Một máy chạy server.
2. Mở Unity (scene `Assets/Game/Bundles/Scenes/Gameplay.unity`), bấm Play, bấm **Chơi online**.
3. Ô **Máy chủ**: máy chạy server gõ `localhost`; máy khác cùng Wi-Fi gõ IP mà server in ra.
4. Một người bấm **Tạo phòng mới**, đọc mã 4 ký tự cho bạn bè; mọi người gõ mã rồi **Vào phòng**.
5. Phòng chờ: mỗi người chọn nhân vật (không trùng). Chủ phòng chọn "Đủ người bằng bot" (3–8),
   độ nhạy bot, điểm thắng, rồi bấm **Bắt đầu!**. Thiếu người thì bot ngồi vào cho đủ.

Muốn thử một mình: build game ra một bản (File > Build And Run) và mở thêm cửa sổ Unity Play,
hai bên cùng vào một phòng.

## Server làm trọng tài thế nào

- Server chọn người bắn đầu, nhận lệnh bắn (hết 5 giây thì tự bắn ngẫu nhiên), mở cửa sổ Á.
- Máy khách đo thời gian bấm Á từ lúc nhận BANG nên không bị thiệt vì mạng chậm;
  server chỉ bù trễ tối đa 600 ms và nhận tiếng Á tới trễ tối đa 250 ms sau khi hết cửa sổ.
- Hai người chỉ được bắn qua bắn lại tối đa 2 phát liền (`MaxPairShots` trong `Rules.cs`, 0 là không giới hạn);
  phát tiếp theo phải bắn người khác, server bỏ qua lệnh bắn sai luật này. Bắn người thứ ba thì đếm lại từ đầu.
- Server gọi `Rules.Resolve` để tính điểm rồi gửi cho mọi người; máy khách lấy điểm này làm chuẩn.
- Người rớt mạng giữa ván: bot chơi thay ghế đó. Hết người thật thì phòng tự đóng.
- Hết ván, chủ phòng bấm Chơi lại: cả phòng về phòng chờ, bot và ghế rớt mạng được dọn.

## Bom chuyền tay

Chủ phòng chọn trò ở nút bánh răng trong phòng chờ (`settings.game`: 0 Bằng Á, 1 Bom chuyền tay).
Server giữ giờ nổ và không gửi cho máy khách, chỉ báo khi bom đổi mặt. Luật ở `Core/BombRules.cs`,
trọng tài ở `Core/BombReferee.cs`, phần nối với phòng ở `BangA.Server/Room.Bomb.cs`.

## Gói tin (JSON, trường `t` là loại)

| Từ máy khách | Ý nghĩa |
|---|---|
| `create` name, character, settings | tạo phòng |
| `join` code, name, character | vào phòng bằng mã |
| `pick` character | đổi nhân vật |
| `settings` settings | chủ phòng đổi luật |
| `start` / `again` / `leave` | chủ phòng bắt đầu, về phòng chờ, rời phòng |
| `shoot` target | người cầm súng bắn |
| `throw` target | Bom chuyền tay: người cầm bom ném cho ghế này |
| `voice` voice, on | mã của mình trong kênh nói (Vivox) và mic đang mở hay tắt |
| `aa` ms | bấm Á, ms tính từ lúc nhận BANG |

| Từ server | Ý nghĩa |
|---|---|
| `room` code, voice (tên kênh nói), you, host, state, players, settings | trạng thái phòng (gửi riêng từng người) |
| `begin` players, settings, shooter | ván bắt đầu |
| `turn` turn, shooter, scores | lượt mới |
| `bang` shooter, target, windowMs | đã bắn, mở cửa sổ Á |
| `press` seat, ms | ai đó bấm Á được tính |
| `result` turn, scores, winner | kết quả lượt |
| `bround` turn, seat, ms | Bom chuyền tay: vòng mới, bom tới tay ghế này sau ms |
| `throw` shooter, target, ms | Bom chuyền tay: ai ném cho ai, bay bao lâu |
| `bstage` stage | Bom chuyền tay: bom đổi mặt (0 bình thường, 1 lo, 2 sắp nổ) |
| `boom` seat, winner | Bom chuyền tay: bom nổ, ghế bị loại; winner khác -1 là hết ván |
| `error` msg | lỗi (sai mã phòng, nhân vật đã có người...) |
