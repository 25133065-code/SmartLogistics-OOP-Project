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
* **Cơ chế mô phỏng theo nhịp (Tick Simulation):**
  * Mỗi **1 Tick tương đương 15 phút** thời gian thực trong ngày (`SimulationClock`).
  * Khi đồng hồ rơi vào khung giờ cao điểm (sáng `07:00–09:00` hoặc chiều `16:30–19:00`), hệ số kẹt xe (`TrafficFactor = 1.5`) tự động kích hoạt, làm giảm tốc độ di chuyển thực tế của xe trên đường.
  * Hệ thống tự động chọn đơn ưu tiên cao nhất, tìm xe rảnh tại kho có tải trọng phù hợp nhất, điều xe chạy qua từng Tick cho đến khi giao xong (`RemainingKm <= 0`), tính doanh thu/chi phí và xuất báo cáo lợi nhuận.

---

## 2. Kiến trúc & Cây thư mục dự án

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

## 3. Bảng ánh xạ toàn bộ yêu cầu OOP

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

## 4. Dữ liệu đầu vào & đầu ra (`data/`)

### Dữ liệu đầu vào (`data/input/`)
1. **`hubs.csv`:** Khai báo mã kho, tên kho và tọa độ `(X, Y)`.
2. **`fleet.csv`:** Khai báo mã xe, loại xe (`Motorbike` hoặc `BoxTruck`), kho trực thuộc, tải trọng tối đa (kg), tốc độ cơ bản (km/Tick) và hệ số phụ phí (`ExtraParam`).
3. **`orders.csv`:** Khai báo mã đơn, kho xuất phát, tọa độ giao `(DestX, DestY)`, khối lượng (kg), mức ưu tiên (`Standard`, `Express`, `Critical`) và gói cước (`Standard`, `Express`).

### Dữ liệu đầu ra (`data/output/`)
1. **`csharp_delivery_results.csv`:** Xuất toàn bộ kết quả sau mô phỏng gồm mã đơn, xe phụ trách, trạng thái cuối cùng, doanh thu cước, chi phí vận hành và lợi nhuận ròng.
2. **`simulation_log.txt`:** Lưu lại toàn bộ diễn biến điều xe, kẹt xe và giao hàng thành công qua từng Tick.

---

## 5. Hướng dẫn chạy & Các chức năng trên Console

### Cách khởi chạy
* **Trên Visual Studio:** Mở file `SmartLogistics-OOP-Project.slnx` và nhấn **`F5`** (hoặc **`Ctrl + F5`**).
* **Trên Terminal:** Đứng tại thư mục gốc dự án và chạy:
  ```bash
  dotnet run
  ```

### Menu chức năng chính
1. **Xem tổng quan hệ thống:** Hiển thị danh sách Kho, Đội xe (tình trạng rảnh/bận) và danh sách Đơn hàng hiện có.
2. **Tạo đơn hàng mới thủ công:** Nhập thông tin đơn mới trực tiếp trên Console *(dùng để kiểm thử cơ chế chặn dữ liệu sai của Encapsulation)*.
3. **Gộp 2 đơn hàng cùng điểm đến:** Chọn 2 đơn `Pending` có cùng tọa độ giao để gộp thành 1 đơn bằng toán tử `+`.
4. **Tra cứu nhanh theo mã (`ITrackable`):** Nhập bất kỳ mã `ORD-...` hoặc `VEH-...` để xem vị trí và trạng thái hiện tại thông qua `LogisticsRepository<T>`.
5. **Chạy mô phỏng giao hàng:** Cho phép chạy từng bước (**1 Tick**) để quan sát chi tiết hoặc **chạy tự động** đến khi hoàn tất toàn bộ đơn hàng.
6. **Báo cáo KPI & Xuất file:** Thống kê tổng đơn giao thành công, tổng doanh thu, tổng chi phí, lợi nhuận ròng và xuất ra thư mục `data/output/`.

---

## 6. Quy tắc làm việc nhóm trên GitHub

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