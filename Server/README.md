# Server Bằng Á (chơi online)

Server nhỏ viết bằng .NET 8, nói chuyện với Unity qua WebSocket (cổng 5080).
Luật và bot dùng **chính file Core của bản bot** (`Assets/Game/Scripts/Features/Gameplay/Core`),
gói tin dùng chung ở `Assets/Game/Scripts/Features/Online/Shared/NetMsg.cs`.
Không dùng package hay dịch vụ ngoài nào.

## Chạy trên Mac (cần .NET 10)

```bash
cd "Server/mac"
./SunVillage.Server                  # hoặc ./SunVillage.Server --port 6000
```

Cửa sổ Terminal sẽ in ra địa chỉ, ví dụ `Người cùng mạng nhập địa chỉ: 192.168.1.5:5080`.
Nếu macOS hỏi cho phép kết nối mạng đến, bấm Cho phép.
Bản `mac/SunVillage.Server` dành cho Mac chip Apple (M1 trở lên). Bấm Tạo phòng hay Vào phòng thì Unity tự bật file này.
`mac/BangA.Server` là bản cũ của game Bằng Á, không chạy với Sun Village.

Sửa code server hoặc `Core`, `NetMsg.cs` xong thì đóng gói lại:

```bash
dotnet publish Server/BangA.Server -c Release -r osx-arm64 --self-contained false -p:ServerTfm=net10.0 \
  -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:DebugType=none -o /tmp/sv
cp /tmp/sv/BangA.Server Server/mac/SunVillage.Server
```

## Chạy từ mã nguồn (máy có .NET 8 SDK)

```bash
cd Server/BangA.Server
dotnet run -- --port 5080
```

## Chơi

1. Một máy chạy server.
2. Mở Unity (scene `Assets/Game/Bundles/Scenes/Gameplay.unity`), bấm Play.
3. Unity luôn nối tới server trên chính máy đó. Muốn nối sang máy khác cùng Wi-Fi thì sửa `ServerAddress` trong `GameSettings.cs` thành IP máy chạy server.
4. Một người bấm **Tạo phòng**, đọc mã 4 ký tự cho bạn bè; mọi người bấm **Vào phòng** rồi gõ mã.
5. Phòng chờ: mỗi người chọn nhân vật (không trùng). Chủ phòng chọn trò và số người (2–8),
   rồi bấm **Bắt đầu!**. Thiếu người thì bot ngồi vào cho đủ.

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
- Hết ván, chủ phòng bấm Chơi lại là chơi ván mới luôn (`start`), bấm Về phòng chờ thì cả phòng về (`again`).
  Lúc nào bắt đầu ván mới, bot và ghế rớt mạng cũng được dọn.

## Chơi theo màn

Một ván có nhiều màn, mỗi màn chơi một trò và loại đúng một người, tới khi còn một người thắng (số màn = số người trừ một).
Phòng chọn các trò và số người (`settings.games` mỗi trò một bit, `fillTo`). Bot luôn ở mức nhanh. Luật ở `Core/Party.cs`, phần nối với phòng ở `BangA.Server/Room.Party.cs`.

- Trò của mỗi màn bốc ngẫu nhiên trong các trò được chọn và hợp số người còn lại. Số người tối thiểu, tối đa của từng trò
  ở bảng `PartyGames`. Người vơi dần mà không trò đã chọn nào còn hợp
  (chỉ chọn Bằng Á, còn 3 người) thì lấy trò khác cho hợp (`PartyRules.Playable`).
- Bằng Á: có người đủ 5 điểm thì người thấp điểm nhất bị loại. Hoà thấp nhất thì chơi tiếp tới khi chỉ còn một người.
- Bom chuyền tay: một màn là một lần nổ.
- Người bị loại vẫn ở trong phòng, nhận mọi tin để xem và vẫn nói chuyện được.
- Server sắp thay bản mới thì chơi nốt màn đang chơi rồi dừng, mọi người còn lại cùng thắng.

**Ghế và chỗ:** ghế là số thứ tự trong phòng (`room.players`), không đổi suốt ván. Chỗ là số thứ tự trong bàn của một màn.
`begin.table[chỗ]` cho biết ghế. Các tin trong lúc chơi (`turn`, `bang`, `press`, `result`, `bround`, `throw`, `boom`) dùng chỗ;
`rend.seat` và `pause.seat` dùng ghế.

## Bom chuyền tay

Chỉ ném được cho hai người ngồi kế bên. Hai người chuyền qua lại 2 lần liền thì lần sau phải ném sang bên kia
(`MaxPairThrows`), còn 2 người thì không chặn. Mỗi lần cầm tối đa 3 giây (`HoldMs`), quá giờ thì bom tự bay
ngẫu nhiên sang một trong hai người kế bên (vẫn theo luật chặn ở trên).
Server giữ giờ nổ, mỗi tin về bom có kèm `left` (còn bao nhiêu ms nữa nổ) để mọi máy đếm ngược giống nhau. Luật ở `Core/BombRules.cs`,
trọng tài ở `Core/BombReferee.cs`, phần nối với phòng ở `BangA.Server/Room.Bomb.cs`.

## Gói tin (JSON, trường `t` là loại)

| Từ máy khách | Ý nghĩa |
|---|---|
| `create` name, character, settings | tạo phòng |
| `join` code, name, character | vào phòng bằng mã |
| `pick` character | đổi nhân vật |
| `settings` settings | chủ phòng đổi luật |
| `start` / `again` / `leave` | chủ phòng bắt đầu (hết ván bấm được luôn), về phòng chờ, rời phòng |
| `shoot` target | người cầm súng bắn |
| `throw` target | Bom chuyền tay: người cầm bom ném cho ghế này |
| `voice` voice, on | mã của mình trong kênh nói (Vivox) và mic đang mở hay tắt |
| `aa` ms | bấm Á, ms tính từ lúc nhận BANG |

| Từ server | Ý nghĩa |
|---|---|
| `room` code, voice (tên kênh nói), you, host, state, players, settings | trạng thái phòng (gửi riêng từng người) |
| `begin` round, rounds, game, table, players, settings, shooter, ms | vào một màn; sau ms (màn giới thiệu) thì trò bắt đầu |
| `turn` turn, shooter, scores | lượt mới |
| `bang` shooter, target, windowMs | đã bắn, mở cửa sổ Á |
| `press` seat, ms | ai đó bấm Á được tính |
| `result` turn, scores, seat, on | kết quả lượt; seat khác -1 là hết màn và chỗ đó bị loại, on là đang hoà thấp nhất |
| `bround` turn, seat, ms, left | Bom chuyền tay: vòng mới, bom tới tay ghế này sau ms |
| `throw` shooter, target, ms, left | Bom chuyền tay: ai ném cho ai, bay bao lâu |
| `bstage` stage, left | Bom chuyền tay: bom đổi mặt (0 bình thường, 1 lo, 2 sắp nổ) |
| `boom` seat, on | Bom chuyền tay: bom nổ, chỗ bị loại; on là hết màn |
| `rend` round, rounds, game, next, seat, rank, table, scores, ms | hết màn: ghế bị loại, hạng, trò của màn sau (-1 là hết) |
| `pend` table, players | hết ván: những người trụ lại cùng thắng |
| `error` msg | lỗi (sai mã phòng, nhân vật đã có người...) |
