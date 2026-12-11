# SmartLogistics-OOP-Project (Phiên bản C#)

Hệ thống **Mô phỏng & Quản lý Vận hành Giao nhận Logistics** — Đồ án môn Lập trình Hướng đối tượng (OOP).

---

## 1. Bài toán & Quy tắc vận hành (Bản chốt cuối)

Dự án mô phỏng hoạt động điều phối và giao nhận hàng hóa theo **từng lượt chạy rời rạc (Round/Turn-based)**:

* **Kho trung chuyển (`LogisticsHub`):** Quản lý tọa độ kho `(X, Y)` và danh sách đội xe trực thuộc.
* **Đội phương tiện (`DeliveryVehicle`):**
  * **Xe máy (`MotorbikeCourier`):** Tải tối đa `30 kg`, tốc độ `12 km/lượt`, chi phí vận hành = `Quãng đường * 2.000đ` (`FuelSurchargeRate = 0`).
  * **Xe tải thùng (`BoxTruck`):** Tải tối đa `1.500 kg`, tốc độ `8 km/lượt`, chi phí vận hành = `(Quãng đường * 5.000đ) * (1 + FuelSurchargeRate)` (với `FuelSurchargeRate` đọc từ `fleet.csv`, ví dụ `0.25` = phụ phí 25% nhiên liệu).
* **Đơn hàng (`ShippingOrder`) & Chiến lược tính cước (`IPricingStrategy`):**
  * Độ ưu tiên xử lý lấy xe: **Khẩn cấp (`Critical`)** $\rightarrow$ **Nhanh (`Express`)** $\rightarrow$ **Tiêu chuẩn (`Standard`)**.
  * **Gói Tiêu chuẩn (`StandardPricing`):** `Khối lượng * 5.000đ + Quãng đường * 2.000đ`.
  * **Gói Hỏa tốc (`ExpressPricing`):** `Giá gói Tiêu chuẩn * 1.5` (nếu đơn có mức ưu tiên `Critical` cộng thêm `20.000đ` phụ phí khẩn cấp).
  * **Tự động gộp đơn:** Hệ thống quét các đơn `Pending` có cùng kho xuất phát và cùng tọa độ giao (`==`), gộp lại bằng toán tử `+` và cập nhật trực tiếp vào kho đơn hàng.

---

## 2. Luồng chạy của chương trình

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
  ├── [1] Xem danh sách Kho, Đội xe, Đơn hàng
  ├── [2] Quản lý dữ liệu: Thêm Kho / Thêm Xe / Thêm Đơn hàng mới
  ├── [3] Tự động gộp các đơn hàng trùng tọa độ giao (toán tử ==, +)
  ├── [4] Tra cứu nhanh theo mã ORD-... / VEH-... (ITrackable)
  └── [5] CHẠY GIAO HÀNG (Từng lượt hoặc Tự động đến khi xong) ──┐
                                                                  ▼
┌─────────────────────────────────────────────────────────────────┐
│ [3. BÊN TRONG MỖI LƯỢT CHẠY - SimulationEngine.RunNextRound()]   │
│                                                                 │
│  Bước 1: Tăng bộ đếm lượt (SimulationClock.NextRound())          │
│                                                                 │
│  Bước 2: Điều phối đơn (Dispatching)                            │
│          Lọc đơn Pending ─► Xếp theo ưu tiên (Critical trước)   │
│          Tìm xe rảnh tại kho có MaxCapacityKg >= WeightKg       │
│          Tính quãng đường = (Kho - Đích) ─► Gán xe (InTransit)  │
│                                                                 │
│  Bước 3: Di chuyển đa hình (Polymorphism)                       │
│          Gọi vehicle.MoveNextRound() cho mọi xe đang chạy:      │
│          RemainingKm -= SpeedKmPerRound.                        │
│                                                                 │
│  Bước 4: Trả hàng & Chốt sổ chuyến (Arrival)                    │
│          Nếu RemainingKm <= 0:                                  │
│          • Đơn chuyển sang Delivered                            │
│          • Tính Doanh thu (IPricingStrategy) & Chi phí xe       │
│          • Giải phóng xe về trạng thái Rảnh tại kho             │
└─────────────────────────────────────────────────────────────────┘
       │
       ▼
[4. TỔNG KẾT KPI & XUẤT BÁO CÁO - data/output/]
  ├── csharp_delivery_results.csv  (Doanh thu, chi phí, lợi nhuận từng đơn)
  └── simulation_log.txt           (Nhật ký chi tiết từng lượt chạy)
```

*(Xem ví dụ chạy từng bước với số liệu cụ thể tại file [`LuongChayViDu.md`](./LuongChayViDu.md)).*

---

## 3. Cây thư mục dự án (12 Lớp + 2 Interface + 2 Enum)

```text
SmartLogistics-OOP-Project/
├── README.md                              # Tài liệu tổng quan dự án
├── PhanCong.md                            # Bảng phân công nhiệm vụ 3 thành viên
├── LuongChayViDu.md                       # Ví dụ chi tiết luồng chạy & biến đổi dữ liệu
├── .gitignore                             # Loại trừ file tạm Visual Studio (bin/, obj/, .vs/)
├── SmartLogistics-OOP-Project.slnx        # File Solution mở bằng Visual Studio
├── SmartLogistics-OOP-Project.csproj      # File cấu hình Project .NET
├── Program.cs                             # Điểm khởi chạy & Menu Console
├── docs/uml/ClassDiagram.png              # Sơ đồ lớp UML
├── data/
│   ├── input/                             # Dữ liệu đầu vào: hubs.csv, fleet.csv, orders.csv
│   └── output/                            # Kết quả xuất ra: csharp_delivery_results.csv, simulation_log.txt
├── Interfaces/
│   ├── ITrackable.cs                      # Giao diện theo dõi chung cho Xe & Đơn hàng
│   └── IPricingStrategy.cs                # Giao diện chiến lược tính cước
├── Models/
│   ├── Enums/
│   │   ├── OrderStatus.cs                 # Pending, InTransit, Delivered, Failed
│   │   └── CargoPriority.cs               # Standard (1), Express (2), Critical (3)
│   ├── ValueObjects/
│   │   └── GeoCoordinate.cs               # Tọa độ (X, Y) - Nạp chồng toán tử (-, ==, !=)
│   ├── Cargo/
│   │   └── ShippingOrder.cs               # Đơn hàng - Static ID, nạp chồng toán tử (+, >, <)
│   ├── Fleet/
│   │   ├── DeliveryVehicle.cs             # Abstract Class gốc của phương tiện
│   │   ├── MotorbikeCourier.cs            # Xe máy nội thành
│   │   └── BoxTruck.cs                    # Xe tải thùng
│   └── Facilities/
│       └── LogisticsHub.cs                # Kho trung chuyển
├── Generics/
│   └── LogisticsRepository.cs             # Kho lưu trữ Generic <T> where T : class, ITrackable
└── Services/
    ├── Pricing/
    │   ├── StandardPricing.cs             # Tính cước gói tiêu chuẩn
    │   └── ExpressPricing.cs              # Tính cước gói hỏa tốc & phụ phí Critical
    ├── SimulationClock.cs                 # Static Class đếm số lượt chạy
    ├── SimulationEngine.cs                # Bộ não điều phối xe, gộp đơn, chạy lượt & tính KPI
    └── CsvDataService.cs                  # Đọc CSV đầu vào & xuất báo cáo đầu ra
```

---

## 4. Bảng ánh xạ đầy đủ 9 tiêu chí OOP

| STT | Tiêu chí / Cơ chế OOP | Thành phần áp dụng | Cách triển khai cụ thể trong dự án |
| :-: | :--- | :--- | :--- |
| **1** | **Encapsulation**<br>*(Tính đóng gói)* | `ShippingOrder`, `DeliveryVehicle`, `LogisticsHub` | Dùng `private set` để bảo vệ dữ liệu; kiểm tra hợp lệ đầu vào (chặn cân nặng $\le 0$, chặn nhận hàng vượt `MaxCapacityKg`); trạng thái đơn chỉ đổi qua các hàm nghiệp vụ (`MarkInTransit()`, `MarkDelivered()`). |
| **2** | **Inheritance**<br>*(Tính kế thừa)* | `DeliveryVehicle` $\rightarrow$ `MotorbikeCourier`, `BoxTruck` | Hai lớp xe con kế thừa toàn bộ thuộc tính (`VehicleId`, `HubId`, `MaxCapacityKg`, `SpeedKmPerRound`, `RemainingKm`, `IsAvailable`) và logic nhận/trả chuyến từ lớp cha `DeliveryVehicle`. |
| **3** | **Polymorphism**<br>*(Tính đa hình)* | `SimulationEngine`, `ITrackable`, `IPricingStrategy` | Quản lý chung tất cả phương tiện trong một `List<DeliveryVehicle>`. Khi gọi `vehicle.MoveNextRound()` hoặc `vehicle.CalculateOperatingCost()`, mỗi loại xe tự thực thi hành vi riêng ở thời điểm chạy (Runtime). |
| **4** | **Abstract Class**<br>*(Lớp & hàm trừu tượng)* | `DeliveryVehicle` | Khai báo `abstract class DeliveryVehicle` làm khuôn mẫu chung cho phương tiện, ép buộc các lớp con phải cài đặt phương thức trừu tượng `abstract string MoveNextRound()`. |
| **5** | **Virtual & Override**<br>*(Phương thức ảo & ghi đè)* | `DeliveryVehicle`, `BoxTruck` | Lớp cha định nghĩa `virtual double CalculateOperatingCost(double km)` mặc định (`km * 2.000đ`); lớp `BoxTruck` dùng `override` để tính theo đơn giá xe tải (`km * 5.000đ`) nhân với hệ số phụ phí nhiên liệu `(1 + FuelSurchargeRate)`. |
| **6** | **Static Class & Member**<br>*(Lớp tĩnh & biến tĩnh)* | `SimulationClock`, `ShippingOrder` | • `static class SimulationClock` lưu biến đếm lượt `CurrentRound` dùng chung toàn chương trình.<br>• Biến `static` trong `ShippingOrder` tự động tăng để cấp phát mã đơn duy nhất (`ORD-001`, `ORD-002`...) khi tạo hoặc gộp đơn. |
| **7** | **Interfaces**<br>*(Giao diện đa kế thừa hành vi)* | `ITrackable`, `IPricingStrategy` | • `ITrackable` chuẩn hóa mã theo dõi, vị trí và trạng thái cho cả **Xe** lẫn **Đơn hàng**.<br>• `IPricingStrategy` tách rời thuật toán tính tiền cước (`StandardPricing`, `ExpressPricing`) khỏi lớp `ShippingOrder` (Strategy Pattern). |
| **8** | **Operator Overloading**<br>*(Nạp chồng toán tử)* | `GeoCoordinate`, `ShippingOrder` | • `GeoCoordinate`: Toán tử `-` tính khoảng cách Euclidean giữa 2 điểm; `==` và `!=` kiểm tra trùng tọa độ.<br>• `ShippingOrder`: Toán tử `+` gộp 2 đơn cùng điểm đến thành 1 đơn mới; `>` và `<` so sánh độ ưu tiên giữa 2 đơn. |
| **9** | **Generics**<br>*(Lập trình tổng quát)* | `LogisticsRepository<T>` | Sử dụng tham số kiểu tổng quát với ràng buộc `where T : class, ITrackable`, tái sử dụng một bộ thao tác `Add`, `Remove`, `GetById`, `GetAll`, `Find` cho cả kho Đội xe lẫn kho Đơn hàng. |
