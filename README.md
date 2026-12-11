# SmartLogistics-OOP-Project (Phiên bản C#)

Hệ thống **Mô phỏng & Quản lý Vận hành Giao nhận Logistics** — Đồ án môn Lập trình Hướng đối tượng (OOP).

---

## 1. Bài toán & Quy tắc vận hành 

Dự án mô phỏng hoạt động điều phối và giao nhận hàng hóa theo **từng lượt chạy (Round/Turn-based)** thay vì đếm thời gian thực phức tạp:

* **Kho trung chuyển (`LogisticsHub`):** Quản lý tọa độ kho `(X, Y)` và đội xe trực thuộc.
* **Đội phương tiện (`DeliveryVehicle`):**
  * **Xe máy (`MotorbikeCourier`):** Tải tối đa `30 kg`, tốc độ `12 km/lượt`, chi phí vận hành = `Quãng đường * 2.000đ`.
  * **Xe tải thùng (`BoxTruck`):** Tải tối đa `1.500 kg`, tốc độ `8 km/lượt`, chi phí vận hành = `Quãng đường * 5.000đ + 50.000đ` (phí bến bãi cố định mỗi chuyến).
* **Đơn hàng (`ShippingOrder`) & Bảng giá (`IPricingStrategy`):**
  * Độ ưu tiên xử lý: **Khẩn cấp (`Critical`)** $\rightarrow$ **Nhanh (`Express`)** $\rightarrow$ **Tiêu chuẩn (`Standard`)**.
  * **Gói Tiêu chuẩn (`StandardPricing`):** `Khối lượng * 5.000đ + Quãng đường * 2.000đ`.
  * **Gói Hỏa tốc (`ExpressPricing`):** `Giá gói Tiêu chuẩn * 1.5`.
  * Hỗ trợ **gộp 2 đơn hàng có cùng tọa độ giao** thành 1 đơn bằng toán tử `+`.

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
  ├── [2] Tạo đơn mới thủ công (kiểm tra Encapsulation)
  ├── [3] Gộp 2 đơn cùng tọa độ giao (toán tử +)
  ├── [4] Tra cứu nhanh theo mã ORD-... / VEH-... (ITrackable)
  └── [5] CHẠY GIAO HÀNG (Từng lượt hoặc Tự động đến khi xong) ──┐
                                                                  ▼
┌─────────────────────────────────────────────────────────────────┐
│ [3. BÊN TRONG MỖI LƯỢT CHẠY - SimulationEngine.RunNextRound()]   │
│                                                                 │
│  Bước 1: Tăng bộ đếm lượt (SimulationClock.NextRound())          │
│                                                                 │
│  Bước 2: Điều phối đơn (Dispatching)                            │
│          Lấy đơn Pending ưu tiên cao nhất ──► Tìm xe rảnh tại   │
│          kho đủ tải trọng ──► Tính khoảng cách = (Kho - Đích)   │
│          ──► Gán xe & chuyển đơn sang InTransit.                │
│                                                                 │
│  Bước 3: Di chuyển đa hình (Polymorphism)                       │
│          Gọi vehicle.MoveNextRound() cho mọi xe đang chạy:      │
│          RemainingKm -= SpeedKmPerRound.                        │
│                                                                 │
│  Bước 4: Trả hàng & Chốt doanh thu (Arrival)                    │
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

---

## 3. Cây thư mục dự án (12 Lớp + 2 Interface + 2 Enum)

```text
SmartLogistics-OOP-Project/
├── README.md                              # Tài liệu tổng quan dự án
├── PhanCong.md                            # Bảng phân công nhiệm vụ 3 thành viên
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
    │   └── ExpressPricing.cs              # Tính cước gói hỏa tốc
    ├── SimulationClock.cs                 # Static Class đếm số lượt chạy
    ├── SimulationEngine.cs                # Bộ não điều phối xe, chạy từng lượt & tính KPI
    └── CsvDataService.cs                  # Đọc CSV đầu vào & xuất báo cáo đầu ra
```

---

## 4. Bảng ánh xạ tiêu chí OOP

| Cơ chế OOP | Thành phần áp dụng | Ý nghĩa trong bài toán |
| :--- | :--- | :--- |
| **Encapsulation** | `ShippingOrder`, `DeliveryVehicle`, `LogisticsHub` | Chặn cân nặng $\le 0$, chặn nhận hàng vượt tải trọng xe, kiểm soát luồng chuyển trạng thái đơn hàng. |
| **Inheritance** | `DeliveryVehicle` $\rightarrow$ `MotorbikeCourier`, `BoxTruck` | Tái sử dụng thuộc tính và logic nhận/trả chuyến từ lớp cha `DeliveryVehicle`. |
| **Polymorphism** | `SimulationEngine`, `ITrackable`, `IPricingStrategy` | Duyệt chung `List<DeliveryVehicle>` gọi `MoveNextRound()` và `CalculateOperatingCost()`, mỗi loại xe tự chạy hành vi riêng. |
| **Abstract / Virtual / Static** | `DeliveryVehicle`, `SimulationClock`, `ShippingOrder` | `abstract` lớp xe gốc; `virtual`/`override` chi phí xe tải; `static` bộ đếm lượt & tự sinh mã đơn. |
| **Interfaces** | `ITrackable`, `IPricingStrategy` | Chuẩn hóa tra cứu chung cho Xe & Đơn; tách biệt công thức tính cước (Strategy Pattern). |
| **Operator Overloading** | `GeoCoordinate`, `ShippingOrder` | `-` tính khoảng cách 2 tọa độ, `==`/`!=` so sánh trùng điểm; `+` gộp 2 đơn cùng điểm đến, `>`/`<` so sánh độ ưu tiên. |
| **Generics** | `LogisticsRepository<T>` | Ràng buộc `where T : class, ITrackable`, dùng chung 1 lớp lưu trữ cho cả Xe và Đơn hàng. |
