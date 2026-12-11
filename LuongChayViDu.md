# Luồng Chạy Ví Dụ Chi Tiết (End-to-End Walkthrough)

Tài liệu này mô tả chi tiết từng bước cách **SmartLogistics** nạp dữ liệu từ CSV, gán trạng thái mặc định, xử lý các tình huống nghiệp vụ và chạy giao hàng song song giữa các kho.

---

## Tình huống 1: Khởi động & Nạp dữ liệu từ CSV (Gán trạng thái mặc định)

Khi chạy `Program.cs`, `CsvDataService` đọc 3 file trong `data/input/` và chuyển thành các đối tượng trong RAM. Các trường trạng thái động không lưu trong CSV mà được **Constructor tự động khởi tạo**:

### 1.1. Đọc `hubs.csv` $\rightarrow$ Tạo `List<LogisticsHub>`
Giả sử hệ thống có **2 kho trung chuyển** ở 2 khu vực khác nhau:
* **`HUB-01` ("Kho Thu Duc"):** Tọa độ `(10, 10)`.
* **`HUB-02` ("Kho Tan Binh"):** Tọa độ `(0, 0)`.

### 1.2. Đọc `fleet.csv` $\rightarrow$ Tạo đội xe vào `LogisticsRepository<DeliveryVehicle>`
```csv
VehicleId,Type,HubId,MaxCapacityKg,SpeedKmPerRound,FuelSurchargeRate
VEH-M01,Motorbike,HUB-01,30,12,0
VEH-T01,BoxTruck,HUB-01,1500,8,0.25
VEH-M02,Motorbike,HUB-02,30,12,0
```
* **Thuộc tính mặc định từ Constructor `DeliveryVehicle`:** Mọi xe vừa tạo ra đều tự động có `IsAvailable = true` (Rảnh) và `RemainingKm = 0`.
* **Phân bổ về kho:** `HUB-01` giữ 2 xe (`VEH-M01`, `VEH-T01`); `HUB-02` giữ 1 xe (`VEH-M02`).

### 1.3. Đọc `orders.csv` $\rightarrow$ Tạo đơn hàng vào `LogisticsRepository<ShippingOrder>`
Giả sử có **5 đơn hàng** đổ về hệ thống:
* **`ORD-001`:** Kho `HUB-01` $\rightarrow$ `(19, 22)`, nặng `4 kg`, ưu tiên **`Critical`**, gói **`Express`**.
* **`ORD-002`:** Kho `HUB-01` $\rightarrow$ `(16, 18)`, nặng `200 kg`, ưu tiên **`Standard`**, gói **`Standard`**.
* **`ORD-003`:** Kho `HUB-01` $\rightarrow$ `(16, 18)`, nặng `300 kg`, ưu tiên **`Express`**, gói **`Express`**.
* **`ORD-004`:** Kho `HUB-01` $\rightarrow$ `(13, 14)`, nặng `10 kg`, ưu tiên **`Standard`**, gói **`Standard`**.
* **`ORD-005`:** Kho `HUB-02` $\rightarrow$ `(6, 8)`, nặng `5 kg`, ưu tiên **`Express`**, gói **`Express`**.
* **Thuộc tính mặc định từ Constructor `ShippingOrder`:** Toàn bộ 5 đơn đều tự động mang trạng thái `Status = OrderStatus.Pending`.

---

## Tình huống 2: Thêm dữ liệu tay & Tự động gộp đơn (Menu `[2]` và `[3]`)

### 2.1. Thêm Kho / Xe / Đơn hàng mới (Menu `[2]`)
* Người dùng có thể nhập thêm Kho mới, Xe mới (`MotorbikeCourier` hoặc `BoxTruck`) hoặc Đơn hàng mới trực tiếp trên Console.
* Dữ liệu mới được lưu vào RAM (`List` / `LogisticsRepository`) để chạy cùng phiên mô phỏng hiện tại và xuất ra báo cáo kết quả, **không ghi đè làm thay đổi 3 file CSV gốc** trong `data/input/`.

### 2.2. Tự động gộp đơn hàng trùng tọa độ (Menu `[3]`)
Khi chọn chức năng `[3]`, `SimulationEngine` quét toàn bộ đơn `Pending`:
1. Phát hiện **`ORD-002`** và **`ORD-003`** có cùng kho xuất phát (`HUB-01`) và cùng tọa độ giao `(16, 18)` (kiểm tra bằng toán tử `ord2.Destination == ord3.Destination` trả về `true`).
2. Thực hiện gộp đơn bằng toán tử `+`:
   ```csharp
   ShippingOrder mergedOrder = ord2 + ord3;
   ```
   * **Mã đơn mới tự sinh (`static`):** `ORD-006`.
   * **Khối lượng mới:** $200 + 300 = 500\text{ kg}$.
   * **Độ ưu tiên mới:** Lấy mức cao hơn giữa `Standard` và `Express` $\rightarrow$ **`Express`** (dùng chiến lược `ExpressPricing`).
3. **Cập nhật lại dữ liệu đơn hàng:** Xóa 2 đơn cũ `ORD-002`, `ORD-003` và thêm `ORD-006` vào `LogisticsRepository<ShippingOrder>`.
4. **Danh sách đơn cần giao lúc này còn 4 đơn:**
   * `HUB-01` có 3 đơn: `ORD-001` (`4 kg`, `Critical`), `ORD-006` (`500 kg`, `Express`), `ORD-004` (`10 kg`, `Standard`).
   * `HUB-02` có 1 đơn: `ORD-005` (`5 kg`, `Express`).

---

## Tình huống 3: Chạy giao hàng đa kho & Xếp hàng chờ xe (Menu `[5]`)

**Nguyên tắc điều phối trong mỗi lượt (`RunNextRound`):**
* **Đa kho song song:** Tất cả các kho (`HUB-01`, `HUB-02`) hoạt động đồng thời trong cùng 1 lượt. Kho nào có đơn và có xe rảnh tại kho đó là xuất phát ngay, không phải chờ kho khác.
* **Thứ tự 3 bước cố định trong mỗi lượt:** `(1) Gán đơn cho xe rảnh` $\rightarrow$ `(2) Cho xe đang chạy di chuyển` $\rightarrow$ `(3) Chốt đơn nếu tới nơi & giải phóng xe`.

---

### Lượt 1 (`SimulationClock.CurrentRound = 1`)

#### Bước 1: Điều phối đơn (`Dispatching` — Xếp theo ưu tiên `Critical` $\rightarrow$ `Express` $\rightarrow$ `Standard`)
1. **`ORD-001` (`Critical`, `HUB-01`, `4 kg`):**
   * Tìm xe rảnh tại `HUB-01` $\rightarrow$ chọn xe máy **`VEH-M01`** (tải tối đa `30 kg`).
   * Tính khoảng cách bằng toán tử `-`: $(19, 22) - (10, 10) = \sqrt{9^2 + 12^2} = 15\text{ km}$.
   * Gán `ORD-001` cho `VEH-M01` (`IsAvailable = false`, `RemainingKm = 15`), đơn đổi sang `InTransit`.
2. **`ORD-006` (`Express`, `HUB-01`, `500 kg`):**
   * Tìm xe rảnh tại `HUB-01` $\rightarrow$ chọn xe tải **`VEH-T01`** (tải tối đa `1.500 kg`).
   * Tính khoảng cách: $(16, 18) - (10, 10) = \sqrt{6^2 + 8^2} = 10\text{ km}$.
   * Gán `ORD-006` cho `VEH-T01` (`IsAvailable = false`, `RemainingKm = 10`), đơn đổi sang `InTransit`.
3. **`ORD-005` (`Express`, `HUB-02`, `5 kg`):** *(Chạy song song tại `HUB-02`)*
   * Tìm xe rảnh tại `HUB-02` $\rightarrow$ chọn xe máy **`VEH-M02`** (tải tối đa `30 kg`).
   * Tính khoảng cách: $(6, 8) - (0, 0) = \sqrt{6^2 + 8^2} = 10\text{ km}$.
   * Gán `ORD-005` cho `VEH-M02` (`IsAvailable = false`, `RemainingKm = 10`), đơn đổi sang `InTransit`.
4. **`ORD-004` (`Standard`, `HUB-01`, `10 kg`):** *(Tình huống kho hết xe rảnh)*
   * Kiểm tra `HUB-01` $\rightarrow$ cả `VEH-M01` và `VEH-T01` đều đang bận (`IsAvailable == false`).
   * Hệ thống giữ nguyên `ORD-004` ở trạng thái **`Pending`** để chờ lượt sau.

#### Bước 2 & 3: Di chuyển đa hình (`MoveNextRound`) & Trả hàng
* **`VEH-M01` (giao `ORD-001`):** Chạy `12 km` $\rightarrow$ `RemainingKm = 15 - 12 = 3 km` *(Đang giao)*.
* **`VEH-T01` (giao `ORD-006`):** Chạy `8 km` $\rightarrow$ `RemainingKm = 10 - 8 = 2 km` *(Đang giao)*.
* **`VEH-M02` (giao `ORD-005` tại `HUB-02`):** Chạy `12 km` $\rightarrow$ `RemainingKm = 10 - 12 <= 0` $\rightarrow$ **Giao thành công ngay trong Lượt 1!**
  * Đơn `ORD-005` chuyển sang **`Delivered`**.
  * **Doanh thu (`ExpressPricing`):** $(5\text{ kg} \times 5.000 + 10\text{ km} \times 2.000) \times 1.5 = 45.000 \times 1.5 =$ **$67.500\text{đ}$**.
  * **Chi phí xe (`MotorbikeCourier`):** $10\text{ km} \times 2.000 =$ **$20.000\text{đ}$**.
  * **Lợi nhuận:** **`+47.500đ`**. Giải phóng `VEH-M02` về trạng thái rảnh (`IsAvailable = true`).

---

### Lượt 2 (`SimulationClock.CurrentRound = 2`)

#### Bước 1: Điều phối đơn
* Đơn `ORD-004` (`HUB-01`) kiểm tra lại `HUB-01`: cả 2 xe của `HUB-01` vẫn chưa giao xong chuyến cũ (`3 km` và `2 km` nữa mới tới nơi) nên `ORD-004` tiếp tục nằm chờ `Pending`.

#### Bước 2 & 3: Di chuyển & Trả hàng
* **`VEH-M01` (giao `ORD-001`):** Chạy tiếp `12 km` $\rightarrow$ `RemainingKm` về **`0 km` (Tới đích!)**.
  * Đơn `ORD-001` chuyển sang **`Delivered`**.
  * **Doanh thu (`ExpressPricing` + phụ phí `Critical`):** $(4\text{ kg} \times 5.000 + 15\text{ km} \times 2.000) \times 1.5 + 20.000 = 75.000 + 20.000 =$ **$95.000\text{đ}$**.
  * **Chi phí xe (`MotorbikeCourier`):** $15\text{ km} \times 2.000 =$ **$30.000\text{đ}$**.
  * **Lợi nhuận:** **`+65.000đ`**. Giải phóng `VEH-M01` về trạng thái rảnh (`IsAvailable = true`).
* **`VEH-T01` (giao `ORD-006`):** Chạy tiếp `8 km` $\rightarrow$ `RemainingKm` về **`0 km` (Tới đích!)**.
  * Đơn `ORD-006` chuyển sang **`Delivered`**.
  * **Doanh thu (`ExpressPricing`):** $(500\text{ kg} \times 5.000 + 10\text{ km} \times 2.000) \times 1.5 = 2.520.000 \times 1.5 =$ **$3.780.000\text{đ}$**.
  * **Chi phí xe (`BoxTruck`, `FuelSurchargeRate = 0.25`):** $(10\text{ km} \times 5.000) \times (1 + 0.25) = 50.000 \times 1.25 =$ **$62.500\text{đ}$**.
  * **Lợi nhuận:** **`+3.717.500đ`**. Giải phóng `VEH-T01` về trạng thái rảnh (`IsAvailable = true`).

---

### Lượt 3 (`SimulationClock.CurrentRound = 3`)

#### Bước 1: Điều phối đơn
* **`ORD-004` (`Standard`, `HUB-01`, `10 kg`):** Lúc này `VEH-M01` vừa rảnh ở cuối Lượt 2 nên nhận ngay đơn `ORD-004`!
  * Tính khoảng cách: $(13, 14) - (10, 10) = \sqrt{3^2 + 4^2} = 5\text{ km}$.
  * `ORD-004` chuyển sang `InTransit`, `VEH-M01` có `RemainingKm = 5`.

#### Bước 2 & 3: Di chuyển & Trả hàng
* **`VEH-M01` (giao `ORD-004`):** Chạy `12 km` $\rightarrow$ `RemainingKm` về **`0 km` (Tới đích!)**.
  * Đơn `ORD-004` chuyển sang **`Delivered`**.
  * **Doanh thu (`StandardPricing`):** $10\text{ kg} \times 5.000 + 5\text{ km} \times 2.000 =$ **$60.000\text{đ}$**.
  * **Chi phí xe (`MotorbikeCourier`):** $5\text{ km} \times 2.000 =$ **$10.000\text{đ}$**.
  * **Lợi nhuận:** **`+50.000đ`**. Giải phóng `VEH-M01` về trạng thái rảnh.

---

## Tình huống 4: Kết thúc & Xuất file báo cáo (`data/output/`)

Sau **3 lượt chạy**, toàn bộ 4 đơn hàng (`ORD-001`, `ORD-006`, `ORD-005`, `ORD-004`) đều đã đạt trạng thái `Delivered`. Hệ thống tự động xuất kết quả ra 2 file:

1. **`data/output/csharp_delivery_results.csv`:**
   ```csv
   OrderId,HubId,VehicleId,WeightKg,DistanceKm,Status,Revenue,OperatingCost,Profit
   ORD-005,HUB-02,VEH-M02,5,10,Delivered,67500,20000,47500
   ORD-001,HUB-01,VEH-M01,4,15,Delivered,95000,30000,65000
   ORD-006,HUB-01,VEH-T01,500,10,Delivered,3780000,62500,3717500
   ORD-004,HUB-01,VEH-M01,10,5,Delivered,60000,10000,50000
   ```
2. **`data/output/simulation_log.txt`:** Lưu toàn bộ lịch sử điều xe, chờ xe và giao hàng thành công qua Lượt 1, Lượt 2 và Lượt 3.
