# Bằng chứng chấm Lab 7 – Back-End

Mọi lệnh dưới đây chạy trên máy nộp bài, backend ở `http://localhost:5080`,
CSDL `game_pet_adventure`. Output dán nguyên văn.

> Ghi chú về ký tự: console PowerShell hiển thị tiếng Việt thành `G�i D?ng`
> do codepage. Dữ liệu thật là UTF-8; ảnh `Docs/ASM1/TC-A*.png` và `TC-B01.png`
> hiện đúng "Gói Bạc", "Gói Vàng".

## 1. CSDL đúng 6 bảng, quan hệ, dữ liệu mẫu, migration chạy được (2,0)

```
mysql> SHOW TABLES;
Tables_in_game_pet_adventure
__efmigrationshistory
accounts
characterclasses
characters
roles
topuporders
topuppackages
```

```
mysql> SELECT Id,Name FROM Roles;
Id  Name
1   Admin
2   Player
```

```
mysql> SELECT Id,Name,BaseHp,BaseAttack,BaseDefense,HpPerLevel,AttackPerLevel,DefensePerLevel FROM CharacterClasses;
Id  Name     BaseHp  BaseAttack  BaseDefense  HpPerLevel  AttackPerLevel  DefensePerLevel
1   Warrior  150     12          10           20          3               3
2   Mage     90      18          4            10          5               1
3   Archer   110     15          6            14          4               2
```

```
mysql> SELECT Id,Name,Price,Xu,BonusXu FROM TopupPackages;
Id  Name              Price   Xu    BonusXu
1   Gói Đồng          20000   200   0
2   Gói Bạc           50000   500   25
3   Gói Vàng          100000  1000  100
4   Gói Kim Cương     200000  2000  300
```

```
mysql> SELECT MigrationId FROM __efmigrationshistory ORDER BY MigrationId;
20261125123852_InitialCreate
20261204164726_Lab7
```

Kiểu cột của `Accounts` lấy từ `SHOW COLUMNS`:

```
Id            int           PRI  auto_increment
Username      varchar(50)   UNI
PasswordHash  varchar(255)
CreatedAt     datetime(6)
AccountCode   varchar(20)   UNI
Balance       int
RoleId        int           MUL
```

Ảnh Workbench: `Docs/ASM1/Tables-6.png`, `Docs/ASM1/Seed-Data.png`.

## 2. Mã tài khoản, JWT có vai trò, admin seed, 401/403 (2,0)

Giải mã payload JWT của tài khoản Player:

```
JWT payload (player) = {"http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier":"5",
"http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name":"lab8b1796404130675",
"http://schemas.microsoft.com/ws/2008/06/identity/claims/role":"Player","exp":1796814737}
```

Có claim `nameidentifier` (AccountId) và claim `role` (phân quyền).

```
login admin  = status=200 role=Admin
login player = status=200 role=Player
GET /api/admin/topups no token      = 401
GET /api/admin/topups player token  = 403
GET /api/admin/topups admin token   = 200
GET /api/admin/accounts as player   = 403
GET /api/admin/characters as player = 403
GET /api/admin/characters as admin  = 200
POST /api/auth/login wrong password = 401
POST /api/auth/register duplicate username = 409
GET /api/accounts/me with no token  = 401
```

Mã tài khoản sinh tự động, dạng `GA` + 6 ký tự:

```
GET /api/accounts/me = {"id":5,"username":"lab8b1796404130675","role":"Player",
"accountCode":"GA3S97UY","balance":0,"createdAt":"2026-12-04T17:08:55.083962Z"}
```

Lỗi tự trả đều là object `{ "message": "..." }`:

```
POST /api/auth/login sai mật khẩu   -> 401 {"message":"Sai tên đăng nhập hoặc mật khẩu"}
POST /api/auth/register trùng tên   -> 409 {"message":"Tên đăng nhập đã tồn tại"}
POST /api/characters classId=99     -> 400 {"message":"Lớp nhân vật không tồn tại"}
POST /api/characters/{id}/level-up  -> 409 {"message":"Nhân vật đã đạt cấp tối đa (100)"}
PUT  /api/admin/topups/{id}/approve -> 409 {"message":"Đơn đã được xử lý trước đó"}
```

## 3. API tài khoản, lớp, nhân vật theo lớp, thăng cấp (2,0)

```
GET /api/classes = [{"id":1,"name":"Warrior","baseHp":150,"baseAttack":12,"baseDefense":10,
"hpPerLevel":20,"attackPerLevel":3,"defensePerLevel":3},
{"id":2,"name":"Mage","baseHp":90,"baseAttack":18,"baseDefense":4,"hpPerLevel":10,"attackPerLevel":5,"defensePerLevel":1},
{"id":3,"name":"Archer","baseHp":110,"baseAttack":15,"baseDefense":6,"hpPerLevel":14,"attackPerLevel":4,"defensePerLevel":2}]
```

Tạo nhân vật nhận `classId`, chỉ số lấy từ lớp:

```
created Warrior L1 = {"id":24,"name":"EvidenceWarrior","classId":1,"className":"Warrior",
"level":1,"hp":150,"attack":12,"defense":10,"accountId":5}
```

Thăng cấp đúng công thức `base + (level-1) * perLevel`:

```
level-up #1 = 200 {"id":24,...,"level":2,"hp":170,"attack":15,"defense":13}
level-up #2 = 200 {"id":24,...,"level":3,"hp":190,"attack":18,"defense":16}
expected L3 Warrior hp=150+2*20=190 atk=12+2*3=18 def=10+2*3=16
```

`PUT` không cho sửa `level`/`hp` trực tiếp (gửi `level:99, hp:9999` bị bỏ qua):

```
PUT tries to set level/hp directly (must be ignored) = {"id":24,...,"level":3,"hp":190,"attack":18,"defense":16}
```

Chặn ở cấp 100:

```
after loop level = 100
level-up at level 100 = 409 {"message":"Nhân vật đã đạt cấp tối đa (100)"}
```

Kiểm tra dữ liệu vào:

```
POST /api/characters empty name  = 400
POST /api/characters classId=99  = 400
DELETE other user character as player = 404
```

Đổi mật khẩu:

```
change password wrong current = 400
change password ok            = 204
login with new password       = 200
```

## 4. Nạp tiền phía người chơi (1,5)

```
GET /api/topup-packages = [{"id":1,"name":"Gói Đồng","price":20000,"xu":200,"bonusXu":0,"totalXu":200},
{"id":2,"name":"Gói Bạc","price":50000,"xu":500,"bonusXu":25,"totalXu":525},
{"id":3,"name":"Gói Vàng","price":100000,"xu":1000,"bonusXu":100,"totalXu":1100},
{"id":4,"name":"Gói Kim Cương","price":200000,"xu":2000,"bonusXu":300,"totalXu":2300}]

create topup order = 201 {"id":9,"packageId":2,"packageName":"Gói Bạc","amount":50000,
"xuReceived":525,"transferContent":"GA3S97UY","status":"Pending","createdAt":"2026-12-08T11:12:19.2640617Z"}

second order while one Pending = 409 {"message":"Bạn đang có đơn nạp chờ duyệt. Hãy chờ admin xử lý hoặc hủy đơn đó."}
cancel order = 200 {"id":11,...,"status":"Cancelled","processedAt":"2026-12-08T11:13:21.6780708Z"}
```

`transferContent` chính là mã tài khoản, dùng làm nội dung chuyển khoản.

## 5. Quản trị: duyệt trong transaction có điều kiện (2,0)

```
approve by admin = 200 {"id":10,...,"status":"Approved",
"createdAt":"2026-12-08T11:13:21.429648Z","processedAt":"2026-12-08T11:13:21.608977Z"}

balance before / after approve = 0 -> 525 (delta 525)

approve same order twice = 409 {"message":"Đơn đã được xử lý trước đó"}
balance after double approve attempt = 525 (no double credit)
```

Duyệt đơn không tồn tại trả 404:

```
PUT /api/admin/topups/999999/approve = 404
```

Mã nguồn điều kiện duyệt, `Services/AdminService.cs`:

```
44:  await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync();
56:  int changed = await db.TopupOrders
57:      .Where(item => item.Id == orderId && item.Status == TopupStatus.Pending)
58:      .ExecuteUpdateAsync(setters => setters
59:          .SetProperty(item => item.Status, TopupStatus.Approved)
60:          .SetProperty(item => item.ProcessedAt, now)
61:          .SetProperty(item => item.ProcessedById, adminId));
62:  if (changed == 0) { return null; }   // -> controller trả 409
67:  await db.Accounts
69:      .ExecuteUpdateAsync(setters => setters
70:          .SetProperty(item => item.Balance, item => item.Balance + order.XuReceived));
72:  await transaction.CommitAsync();
```

Giờ trong JSON đều có `Z` (UTC), kể cả `processedAt` sau khi duyệt/hủy:

```
createdAt   = 2026-12-08T11:13:21.429648Z
processedAt = 2026-12-08T11:13:21.608977Z
```

## 6. Ảnh TC-A01 … TC-A22 và ảnh Workbench (0,5)

Thư mục `Docs/ASM1/` có 24 ảnh:

```
Seed-Data.png  Tables-6.png
TC-A01.png … TC-A22.png
```

## Lệnh tái lập

```powershell
cd "D:\Unity\Pet Adventure\Backend\GameApi"
dotnet run --no-launch-profile --urls http://localhost:5080
# Swagger: http://localhost:5080/swagger
```

```powershell
& "C:\Program Files\MySQL\MySQL Server 26.10\bin\mysql.exe" -uroot -p123456 -D game_pet_adventure
```
