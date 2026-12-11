# Luồng Chạy Ví Dụ Chi Tiết (End-to-End Walkthrough)

Tài liệu này mô tả từng bước cách hệ thống **SmartLogistics** nạp dữ liệu, xử lý nghiệp vụ trên bộ nhớ và chạy mô phỏng giao hàng qua từng lượt với các con số cụ thể.

---

## Bước 1: Khởi động & Nạp dữ liệu từ CSV vào bộ nhớ RAM

Khi chạy `Program.cs`, đối tượng `CsvDataService` đọc 3 file trong thư mục `data/input/` và chuyển các dòng văn bản thành các **đối tượng C#**:

### 1.1. Đọc `hubs.csv` $\rightarrow$ Tạo `List<LogisticsHub>`
Giả sử `hubs.csv` có kho `HUB-01` tại tọa độ `(10, 10)`:
* Tạo đối tượng `LogisticsHub`: `HubId = "HUB-01"`, `Name = "Kho Thu Duc"`, `Location = new GeoCoordinate(10, 10)`.

### 1.2. Đọc `fleet.csv` $\rightarrow$ Tạo đội xe vào `LogisticsRepository<DeliveryVehicle>`
Dữ liệu trong `fleet.csv` sử dụng cột `FuelSurchargeRate`:
```csv
VehicleId,Type,HubId,MaxCapacityKg,SpeedKmPerRound,FuelSurchargeRate
VEH-M01,Motorbike,HUB-01,30,12,0
VEH-T01,BoxTruck,HUB-01,1500,8,0.25
```
* **Dòng 1 (`Motorbike`):** Đọc `FuelSurchargeRate = 0`, khởi tạo `new MotorbikeCourier("VEH-M01", "HUB-01", 30, 12)`.
* **Dòng 2 (`BoxTruck`):** Đọc `FuelSurchargeRate = 0.25` (phụ phí 25% nhiên liệu), khởi tạo `new BoxTruck("VEH-T01", "HUB-01", 1500, 8, 0.25)`.
* Cả 2 xe được đưa vào kho `HUB-01` và lưu chung vào `LogisticsRepository<DeliveryVehicle>` với trạng thái ban đầu `IsAvailable = true` (Rảnh).

### 1.3. Đọc `orders.csv` $\rightarrow$ Tạo đơn hàng vào `LogisticsRepository<ShippingOrder>`
Giả sử `orders.csv` có 3 đơn hàng xuất phát từ `HUB-01`:
* **`ORD-001`:** Giao tới `(19, 22)`, nặng `4 kg`, ưu tiên **`Critical`**, gói **`Express`**.
* **`ORD-002`:** Giao tới `(16, 18)`, nặng `200 kg`, ưu tiên **`Standard`**, gói **`Standard`**.
* **`ORD-003`:** Giao tới `(16, 18)`, nặng `300 kg`, ưu tiên **`Express`**, gói **`Express`**.

Tất cả đều mang trạng thái ban đầu là `OrderStatus.Pending`.

---

## Bước 2: Thao tác trên Menu Console trước khi chạy giao hàng

Trước khi bấm chạy giao hàng, người dùng có thể tương tác với dữ liệu đang nằm trong RAM:

### 2.1. Thêm dữ liệu mới (Menu `[2]`)
* Người dùng có thể **Thêm Kho mới**, **Thêm Xe mới** (`MotorbikeCourier` hoặc `BoxTruck` với `FuelSurchargeRate`) hoặc **Thêm Đơn hàng mới**.
* *(Lưu ý: Dữ liệu thêm tay chỉ nằm trên RAM để chạy phiên hiện tại và xuất ra báo cáo kết quả, không ghi đè làm hỏng 3 file CSV mẫu ban đầu).*

### 2.2. Tự động gộp đơn hàng trùng tọa độ (Menu `[3]`)
Khi người dùng chọn chức năng `[3]`, `SimulationEngine` quét toàn bộ đơn `Pending` trong `LogisticsRepository<ShippingOrder>`:
1. Phát hiện `ORD-002` và `ORD-003` đều xuất phát từ `HUB-01` và có cùng tọa độ đích `(16, 18)` (kiểm tra bằng toán tử `ord2.Destination == ord3.Destination` trả về `true`).
2. Thực hiện phép cộng đối tượng bằng toán tử `+`:
   ```csharp
   ShippingOrder mergedOrder = ord2 + ord3;
   ```
   * **Mã đơn mới tự sinh (`static`):** `ORD-004`.
   * **Khối lượng gộp:** $200 + 300 = 500\text{ kg}$.
   * **Độ ưu tiên:** Lấy mức cao hơn giữa `Standard` và `Express` $\rightarrow$ **`Express`** (gắn chiến lược `ExpressPricing`).
3. **Cập nhật lại kho đơn hàng:** Xóa 2 đơn lẻ `ORD-002`, `ORD-003` và thêm `ORD-004` vào `LogisticsRepository<ShippingOrder>`. Lúc này hệ thống chỉ còn **2 đơn cần giao**: `ORD-001` (`4 kg`, `Critical`) và `ORD-004` (`500 kg`, `Express`).

---

## Bước 3: Diễn biến chi tiết qua từng lượt chạy (`RunNextRound`)

Người dùng chọn Menu `[5]` để bắt đầu chạy giao hàng:

### Lượt 1 (`SimulationClock.CurrentRound = 1`)
1. **Sắp xếp & Điều phối đơn (`Dispatching`):**
   * `ORD-001` có mức ưu tiên cao nhất (`Critical`) nên được xử lý trước:
     * Cần chở `4 kg` $\rightarrow$ Kho `HUB-01` chọn xe máy **`VEH-M01`** (tải tối đa `30 kg`).
     * Tính khoảng cách bằng toán tử `-`:
       $$\text{Distance} = (19, 22) - (10, 10) = \sqrt{(19-10)^2 + (22-10)^2} = \sqrt{81 + 144} = 15\text{ km}$$
     * Gán `ORD-001` cho `VEH-M01` (`RemainingKm = 15`), đơn chuyển sang `InTransit`.
   * Tiếp theo xử lý `ORD-004` (`Express`, `500 kg`):
     * Xe máy không chở nổi `500 kg` $\rightarrow$ Kho `HUB-01` chọn xe tải **`VEH-T01`** (tải tối đa `1.500 kg`).
     * Tính khoảng cách:
       $$\text{Distance} = (16, 18) - (10, 10) = \sqrt{(16-10)^2 + (18-10)^2} = \sqrt{36 + 64} = 10\text{ km}$$
     * Gán `ORD-004` cho `VEH-T01` (`RemainingKm = 10`), đơn chuyển sang `InTransit`.

2. **Di chuyển đa hình (`Polymorphism`):**
   * Gọi `VEH-M01.MoveNextRound()`: Xe máy đi được `12 km` $\rightarrow$ `RemainingKm = 15 - 12 = 3 km` *(Đang trên đường)*.
   * Gọi `VEH-T01.MoveNextRound()`: Xe tải đi được `8 km` $\rightarrow$ `RemainingKm = 10 - 8 = 2 km` *(Đang trên đường)*.

---

### Lượt 2 (`SimulationClock.CurrentRound = 2`)
1. **Điều phối đơn:** Không còn đơn `Pending` nào chờ lấy xe.
2. **Di chuyển đa hình & Trả hàng (`Arrival`):**
   * **`VEH-M01` (giao `ORD-001`):** Chạy tiếp `12 km` $\rightarrow$ `RemainingKm` giảm từ `3 km` về **`0 km` (Đã tới nơi!)**.
     * Đơn `ORD-001` đổi trạng thái thành **`Delivered`**.
     * **Tính Doanh thu (`ExpressPricing`):**
       * Giá tiêu chuẩn = $4\text{ kg} \times 5.000 + 15\text{ km} \times 2.000 = 50.000\text{đ}$.
       * Nhân hệ số Hỏa tốc (`1.5`) + Phụ phí `Critical` (`20.000đ`) = **$95.000\text{đ}$**.
     * **Tính Chi phí xe (`MotorbikeCourier.CalculateOperatingCost`):**
       * $15\text{ km} \times 2.000\text{đ} =$ **$30.000\text{đ}$**.
     * **Lợi nhuận đơn `ORD-001`:** $95.000 - 30.000 =$ **`+65.000đ`**.
     * Giải phóng `VEH-M01` về trạng thái rảnh (`IsAvailable = true`).
   * **`VEH-T01` (giao `ORD-004`):** Chạy tiếp `8 km` $\rightarrow$ `RemainingKm` giảm từ `2 km` về **`0 km` (Đã tới nơi!)**.
     * Đơn `ORD-004` đổi trạng thái thành **`Delivered`**.
     * **Tính Doanh thu (`ExpressPricing`):**
       * Giá tiêu chuẩn = $500\text{ kg} \times 5.000 + 10\text{ km} \times 2.000 = 2.520.000\text{đ}$.
       * Nhân hệ số Hỏa tốc (`1.5`) = **$3.780.000\text{đ}$**.
     * **Tính Chi phí xe (`BoxTruck.CalculateOperatingCost`):**
       * Tiền đường ($10\text{ km} \times 5.000\text{đ} = 50.000\text{đ}$) $\times (1 + \text{FuelSurchargeRate } 0.25) =$ **$62.500\text{đ}$**.
     * **Lợi nhuận đơn `ORD-004`:** $3.780.000 - 62.500 =$ **`+3.717.500đ`**.
     * Giải phóng `VEH-T01` về trạng thái rảnh (`IsAvailable = true`).

---

## Bước 4: Tổng kết KPI & Xuất báo cáo ra `data/output/`

Khi toàn bộ đơn hàng đã chuyển sang `Delivered`, vòng lặp kết thúc sau **2 lượt chạy**. `CsvDataService` ghi kết quả ra 2 file:

1. **`data/output/csharp_delivery_results.csv`:**
   ```csv
   OrderId,HubId,VehicleId,WeightKg,DistanceKm,Status,Revenue,OperatingCost,Profit
   ORD-001,HUB-01,VEH-M01,4,15,Delivered,95000,30000,65000
   ORD-004,HUB-01,VEH-T01,500,10,Delivered,3780000,62500,3717500
   ```
2. **`data/output/simulation_log.txt`:** Lưu toàn bộ dòng nhật ký điều xe, di chuyển và giao hàng thành công của Lượt 1 và Lượt 2 để đối chiếu.
