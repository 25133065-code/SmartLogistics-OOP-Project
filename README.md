# SmartLogistics-OOP-Project (Phiên bản C#)

Hệ thống **Mô phỏng & Quản lý Vận hành Giao nhận Logistics** — Đồ án môn Lập trình Hướng đối tượng (OOP).

---

## 1. Dự án này giải quyết bài toán gì?

Thay vì chỉ làm các bài toán quản lý thêm/sửa/xóa tĩnh thông thường, **SmartLogistics** mô phỏng hoạt động thực tế của một mạng lưới giao nhận hàng hóa theo **từng nhịp thời gian (Tick)**:

* **Mạng lưới vận hành:** Hệ thống quản lý nhiều **Kho trung chuyển (`LogisticsHub`)** đặt tại các tọa độ khác nhau (ví dụ: Kho Thủ Đức, Kho Tân Bình). Mỗi kho sở hữu một đội xe trực thuộc.
* **Đội phương tiện đặc thù tại Việt Nam:**
  * **Xe máy giao hàng (`MotorbikeCourier`):** Chở hàng nhẹ (tối đa `30 kg`), tốc độ nhanh trong nội thành, ít bị ảnh hưởng khi kẹt xe và chi phí vận hành thấp.
  * **Xe tải thùng (`BoxTruck`):** Chở hàng nặng/cồng kềnh (tối đa `1.500 kg`), tốc độ chậm hơn, bị giảm tốc mạnh vào giờ cao điểm và tốn thêm chi phí nhiên liệu + phí cầu đường theo quãng đường.
* **Luồng xử lý đơn hàng (`ShippingOrder`):**
  * Đơn hàng đổ về từ file CSV hoặc nhập tay trên Console với 3 mức ưu tiên: **Hỏa tốc khẩn cấp (`Critical`)** $\rightarrow$ **Nhanh (`Express`)** $\rightarrow$ **Tiêu chuẩn (`Standard`)**.
  * Cước phí được tính linh hoạt theo gói cước (**Strategy Pattern**: `StandardPricing` hoặc `ExpressPricing`).
  * Hỗ trợ **gộp 2 đơn hàng có cùng tọa độ giao** thành 1 đơn duy nhất bằng toán tử `+` để tối ưu chuyến xe.

---

## 2. Luồng chạy của dự án (Execution Flow)

### A. Sơ đồ tổng quan từ lúc khởi chạy đến lúc xuất báo cáo

```text
[1. KHỞI ĐỘNG - Program.cs]
       │
       ▼  CsvDataService đọc 3 file trong data/input/
┌─────────────────────────────────────────────────────────────────┐
│  hubs.csv    ──► List<LogisticsHub>                             │
│  fleet.csv   ──► LogisticsRepository<DeliveryVehicle>           │
│  orders.csv  ──► LogisticsRepository<ShippingOrder>             │
└─────────────────────────────────────────────────────────────────┘
       │
       ▼
[2. MENU CONSOLE TƯƠNG TÁC]
  ├── [1] Xem danh sách Kho, Xe, Đơn hàng
  ├── [2] Tạo đơn mới thủ công (kiểm tra Encapsulation)
  ├── [3] Gộp 2 đơn cùng tọa độ giao (toán tử +)
  ├── [4] Tra cứu nhanh theo mã ORD-... / VEH-... (ITrackable)
  └── [5] CHẠY MÔ PHỎNG GIAO HÀNG ──┐
                                    ▼
┌─────────────────────────────────────────────────────────────────┐
│ [3. VÒNG LẶP MÔ PHỎNG THEO TỪNG TICK - SimulationEngine]        │
│                                                                 │
│  Bước 3.1: SimulationClock.AdvanceTick()                        │
│            Cộng +15 phút. Nếu 07:00-09:00 hoặc 16:30-19:00      │
│            ──► Bật kẹt xe (TrafficFactor = 1.5)                 │
│                                                                 │
│  Bước 3.2: Điều phối đơn (Dispatching)                          │
│            Lọc đơn Pending ─► Xếp theo ưu tiên (Critical trước) │
│            Tìm xe rảnh tại kho có MaxCapacityKg >= WeightKg     │
│            Tính quãng đường = (Kho - Đích) ─► Đổi sang InTransit│
│                                                                 │
│  Bước 3.3: Di chuyển đa hình (Polymorphism)                     │
│            Gọi vehicle.MoveNextTick() cho tất cả xe đang chạy   │
│            RemainingKm -= Tốc độ thực tế (đã trừ hao kẹt xe)    │
│                                                                 │
│  Bước 3.4: Trả hàng & Chốt sổ chuyến (Arrival)                  │
│            Nếu RemainingKm <= 0:                                │
│            • Đơn đổi trạng thái ──► Delivered                   │
│            • Tính Doanh thu (IPricingStrategy)                  │
│            • Tính Chi phí xe (CalculateOperatingCost)           │
│            • Giải phóng xe về trạng thái Rảnh tại kho           │
└─────────────────────────────────────────────────────────────────┘
       │ (Lặp lại đến khi hết đơn Pending & InTransit)
       ▼
[4. TỔNG KẾT KPI & XUẤT FILE - data/output/]
  ├── csharp_delivery_results.csv  (Bảng doanh thu, chi phí, lãi/lỗ từng đơn)
  └── simulation_log.txt           (Nhật ký chi tiết từng Tick)
```

### B. Ví dụ thực tế đường đi của 1 đơn hàng (`ORD-001`)

Để dễ hình dung cách các lớp tương tác với nhau trong bộ nhớ, hãy theo dõi đơn **`ORD-001`** (`2.5 kg`, ưu tiên `Critical`, gói `Express`, giao từ `HUB-01` tọa độ `(10, 15)` đến `(14, 18)`):

1. **Nạp dữ liệu:** `CsvDataService` đọc dòng `ORD-001` từ `orders.csv`, gắn chiến lược tính cước `ExpressPricing` và lưu vào `LogisticsRepository<ShippingOrder>` với trạng thái `Pending`.
2. **Tick 1 (`07:15` — Giờ cao điểm):**
   * `SimulationClock` tăng lên `07:15` và bật `TrafficFactor = 1.5`.
   * `SimulationEngine` thấy `ORD-001` có độ ưu tiên cao nhất (`Critical`), hỏi kho `HUB-01` tìm xe rảnh chở được `2.5 kg`.
   * Kho cấp phát xe máy **`VEH-M01`** (tải tối đa `30 kg`, tốc độ gốc `12 km/Tick`).
   * Toán tử `-` trên `GeoCoordinate` tính khoảng cách: $\sqrt{(14-10)^2 + (18-15)^2} = 5.0\text{ km}$.
   * `VEH-M01` nhận đơn (`IsAvailable = false`, `RemainingKm = 5.0`), đơn chuyển sang `InTransit`.
3. **Di chuyển trong Tick 1:**
   * Gọi đa hình `VEH-M01.MoveNextTick()`: Vì là xe máy nên ít bị kẹt xe (tốc độ thực tế còn `9.6 km/Tick` > `5.0 km`), xe chạy một mạch tới đích (`RemainingKm = 0`).
4. **Hoàn tất giao hàng:**
   * `ORD-001` chuyển sang `Delivered`.
   * Hệ thống ghi nhận doanh thu từ `ExpressPricing`, trừ chi phí vận hành của `VEH-M01`, giải phóng `VEH-M01` về trạng thái rảnh để nhận đơn tiếp theo ở Tick 2.

---

## 3. Kiến trúc & Cây thư mục dự án

Dự án được tổ chức theo kiến trúc phân tầng gọn gàng gồm **12 lớp nghiệp vụ + 2 Interface + 2 Enum** (vượt chuẩn tối thiểu 7 lớp của môn học, tách bạch dữ liệu, mô hình và dịch vụ để dễ bảo trì và chuyển đổi sang Java sau này):

```text
SmartLogistics-OOP-Project/
├── README.md                              # Tài liệu tổng quan dự án (file này)
├── .gitignore                             # Loại trừ file tạm của Visual Studio (bin/, obj/, .vs/)
├── SmartLogistics-OOP-Project.slnx        # File Solution mở bằng Visual Studio
├── SmartLogistics-OOP-Project.csproj      # File cấu hình Project .NET Console App
├── Program.cs                             # Điểm khởi chạy chương trình & Menu tương tác Console
├── docs/
│   └── uml/
│       └── ClassDiagram.png               # Sơ đồ lớp UML của toàn hệ thống
├── data/
│   ├── input/                             # Kịch bản dữ liệu đầu vào (CSV)
│   │   ├── hubs.csv                       # Danh sách kho trung chuyển & tọa độ (X, Y)
│   │   ├── fleet.csv                      # Danh sách đội xe (Motorbike, BoxTruck) của từng kho
│   │   └── orders.csv                     # Danh sách đơn hàng cần giao
│   └── output/                            # Kết quả tự động xuất sau khi mô phỏng
│       ├── csharp_delivery_results.csv    # Bảng đối soát trạng thái, doanh thu, chi phí từng đơn
│       └── simulation_log.txt             # Nhật ký chi tiết từng nhịp Tick
├── Interfaces/
│   ├── ITrackable.cs                      # Giao diện theo dõi chung cho cả Xe và Đơn hàng
│   └── IPricingStrategy.cs                # Giao diện chiến lược tính cước vận chuyển
├── Models/
│   ├── Enums/
│   │   ├── OrderStatus.cs                 # Pending, InTransit, Delivered, Failed
│   │   └── CargoPriority.cs               # Standard (1), Express (2), Critical (3)
│   ├── ValueObjects/
│   │   └── GeoCoordinate.cs               # Tọa độ bản đồ (X, Y)
│   ├── Cargo/
│   │   └── ShippingOrder.cs               # Thực thể đơn hàng
│   ├── Fleet/
│   │   ├── DeliveryVehicle.cs             # Lớp trừu tượng gốc của phương tiện
│   │   ├── MotorbikeCourier.cs            # Lớp con: Xe máy nội thành
│   │   └── BoxTruck.cs                    # Lớp con: Xe tải thùng
│   └── Facilities/
│       └── LogisticsHub.cs                # Thực thể kho trung chuyển
├── Generics/
│   └── LogisticsRepository.cs             # Kho lưu trữ Generic dùng chung cho Xe & Đơn hàng
└── Services/
    ├── Pricing/
    │   ├── StandardPricing.cs             # Công thức tính cước tiêu chuẩn
    │   └── ExpressPricing.cs              # Công thức tính cước hỏa tốc
    ├── SimulationClock.cs                 # Lớp tĩnh quản lý đồng hồ giả lập & kẹt xe
    ├── SimulationEngine.cs                # Bộ não điều phối xe, chạy vòng lặp Tick & tính KPI
    └── CsvDataService.cs                  # Đọc dữ liệu từ CSV & xuất file báo cáo đầu ra
```

---

## 4. Bảng ánh xạ toàn bộ yêu cầu OOP

| Cơ chế OOP | Thành phần áp dụng | Cách triển khai thực tế trong code |
| :--- | :--- | :--- |
| **Encapsulation**<br>*(Tính đóng gói)* | `ShippingOrder`, `DeliveryVehicle`, `LogisticsHub` | Kiểm tra hợp lệ dữ liệu đầu vào (chặn cân nặng $\le 0$, chặn nhận hàng vượt `MaxCapacityKg`). Trạng thái đơn chỉ được thay đổi thông qua các phương thức nghiệp vụ (`MarkInTransit()`, `MarkDelivered()`), không cho phép gán bừa bãi từ bên ngoài. |
| **Inheritance**<br>*(Tính kế thừa)* | `DeliveryVehicle` $\rightarrow$ `MotorbikeCourier`, `BoxTruck` | Hai lớp xe con kế thừa toàn bộ thuộc tính chung (`VehicleId`, `MaxCapacityKg`, `SpeedKmPerTick`, `RemainingKm`, `IsAvailable`) và logic nhận/trả chuyến từ lớp cha `DeliveryVehicle`. |
| **Polymorphism**<br>*(Tính đa hình)* | `SimulationEngine`, `ITrackable`, `IPricingStrategy` | Quản lý chung tất cả phương tiện trong một danh sách `List<DeliveryVehicle>`. Khi gọi `vehicle.MoveNextTick()` hoặc `vehicle.CalculateOperatingCost()`, mỗi loại xe tự thực thi công thức tốc độ và chi phí riêng. |
| **Abstract / Virtual / Static** | `DeliveryVehicle`, `SimulationClock`, `ShippingOrder` | • `abstract class DeliveryVehicle` định nghĩa khung chuẩn với phương thức trừu tượng `MoveNextTick()`.<br>• `virtual CalculateOperatingCost()` ở lớp cha được `BoxTruck` dùng `override` để cộng thêm phụ phí nhiên liệu & cầu đường.<br>• `static class SimulationClock` lưu đồng hồ dùng chung toàn hệ thống; biến `static` trong `ShippingOrder` tự động cấp phát mã đơn tăng dần. |
| **Interfaces**<br>*(Giao diện)* | `ITrackable`, `IPricingStrategy` | • `ITrackable` giúp tra cứu thống nhất cả Xe lẫn Đơn hàng bằng cùng một hàm tìm kiếm.<br>• `IPricingStrategy` tách rời thuật toán tính tiền cước ra khỏi lớp `ShippingOrder`. |
| **Operator Overloading**<br>*(Nạp chồng toán tử)* | `GeoCoordinate`, `ShippingOrder` | • `GeoCoordinate`: Toán tử `-` tính khoảng cách Euclidean giữa 2 điểm; `==` và `!=` kiểm tra hai tọa độ có trùng nhau không.<br>• `ShippingOrder`: Toán tử `+` gộp 2 đơn hàng cùng điểm đến (cộng dồn khối lượng, giữ mức ưu tiên cao hơn); `>` và `<` so sánh mức độ ưu tiên giữa 2 đơn. |
| **Generics**<br>*(Lập trình tổng quát)* | `LogisticsRepository<T>` | Ràng buộc `where T : class, ITrackable`, tái sử dụng một bộ hàm `Add`, `GetById`, `GetAll`, `Find` cho cả kho quản lý Đội xe lẫn kho quản lý Đơn hàng. |

---

## 5. Hướng dẫn chạy & Quy tắc làm việc nhóm

### Cách khởi chạy
* **Trên Visual Studio:** Mở file `SmartLogistics-OOP-Project.slnx` và nhấn **`F5`** (hoặc **`Ctrl + F5`**).
* **Trên Terminal:** Đứng tại thư mục gốc dự án và chạy:
  ```bash
  dotnet run
  ```

### Quy tắc làm việc nhóm trên GitHub
* **Trước khi bắt đầu code:** Luôn kéo phiên bản mới nhất về máy để tránh xung đột file:
  ```bash
  git pull origin main
  ```
* **Trước khi đẩy code lên GitHub:** Nhấn **`Ctrl + Shift + B`** trong Visual Studio để đảm bảo project **Build Succeeded (0 Errors)** rồi mới chạy:
  ```bash
  git add .
  git commit -m "mo ta ngan gon phan vua code"
  git push origin main
  ```
