# Phân Công Nhiệm Vụ Nhóm (3 Thành Viên)

Nguyên tắc chia việc: **Mỗi người phụ trách trọn vẹn một cụm nghiệp vụ liên kết chặt chẽ với nhau**, đảm bảo khối lượng code ngang nhau và ai cũng nắm vững các cơ chế OOP cốt lõi để tự tin trả lời vấn đáp trước giảng viên.

---

## 1. Bảng phân chia module chi tiết

### Thành viên 1: Tầng Lõi, Đơn hàng & Chiến lược tính cước (Core & Cargo)
* **Các file phụ trách (8 file nhỏ & vừa):**
  1. `Models/Enums/OrderStatus.cs`
  2. `Models/Enums/CargoPriority.cs`
  3. `Interfaces/ITrackable.cs`
  4. `Interfaces/IPricingStrategy.cs`
  5. `Models/ValueObjects/GeoCoordinate.cs`
  6. `Models/Cargo/ShippingOrder.cs`
  7. `Services/Pricing/StandardPricing.cs`
  8. `Services/Pricing/ExpressPricing.cs`
* **Cơ chế OOP đảm nhiệm khi vấn đáp:**
  * **Interface & Strategy Pattern:** `ITrackable`, `IPricingStrategy`, `StandardPricing`, `ExpressPricing`.
  * **Operator Overloading:** Toán tử `-`, `==`, `!=` trên `GeoCoordinate`; toán tử `+`, `>`, `<` trên `ShippingOrder`.
  * **Encapsulation & Static:** Ràng buộc cân nặng/trạng thái và tự động sinh mã đơn `ORD-...` bằng biến `static`.

---

### Thành viên 2: Đội phương tiện, Kho bãi & Kho lưu trữ Generic (Fleet, Hub & Generics)
* **Các file phụ trách (5 lớp cốt lõi):**
  1. `Models/Fleet/DeliveryVehicle.cs` (`abstract class`)
  2. `Models/Fleet/MotorbikeCourier.cs`
  3. `Models/Fleet/BoxTruck.cs`
  4. `Models/Facilities/LogisticsHub.cs`
  5. `Generics/LogisticsRepository.cs` (`Generic <T>`)
* **Cơ chế OOP đảm nhiệm khi vấn đáp:**
  * **Abstract Class & Inheritance:** Lớp trừu tượng `DeliveryVehicle` và 2 lớp kế thừa `MotorbikeCourier`, `BoxTruck`.
  * **Virtual / Override & Polymorphism:** Ghi đè `CalculateOperatingCost()` và `MoveNextRound()` cho từng loại xe.
  * **Generics:** Xây dựng `LogisticsRepository<T> where T : class, ITrackable` dùng chung cho cả Xe và Đơn hàng.

---

### Thành viên 3: Bộ não Điều phối, Xử lý File CSV & Giao diện Console (Engine, I/O & UI)
* **Các file phụ trách (4 lớp điều phối & giao diện):**
  1. `Services/SimulationClock.cs` (`static class`)
  2. `Services/SimulationEngine.cs`
  3. `Services/CsvDataService.cs`
  4. `Program.cs` (Menu tương tác Console)
* **Cơ chế OOP đảm nhiệm khi vấn đáp:**
  * **Static Class:** Quản lý bộ đếm lượt chạy `SimulationClock`.
  * **Polymorphism thực chiến:** Điều phối đa hình qua `List<DeliveryVehicle>`, `ITrackable` và `IPricingStrategy` trong `SimulationEngine`.
  * **File I/O & Tích hợp hệ thống:** Đọc/ghi file CSV, xuất báo cáo KPI và kiểm thử toàn bộ luồng chạy trên `Program.cs`.

---

## 2. Thứ tự hoàn thành & Điểm bàn giao (Để không ai bị kẹt code)

Vì các lớp có sự phụ thuộc lẫn nhau, nhóm triển khai theo **3 mốc bàn giao nối tiếp** (mỗi mốc xong là `git push` ngay để người tiếp theo `git pull` về làm):

```text
[MỐC 1 - BẮT BUỘC XONG TRƯỚC] ──► Thành viên 1
   Hoàn thành: OrderStatus, CargoPriority, ITrackable, IPricingStrategy,
               GeoCoordinate, ShippingOrder (và 2 lớp Pricing).
   Lý do: Thành viên 2 cần ITrackable & ShippingOrder để viết lớp Xe;
          Thành viên 3 cần ShippingOrder & IPricingStrategy để viết Engine/CSV.
       │
       ▼ (Thành viên 1 push lên GitHub ──► Thành viên 2 & 3 pull về)

[MỐC 2 - XONG TIẾP THEO] ──────► Thành viên 2
   Hoàn thành: DeliveryVehicle, MotorbikeCourier, BoxTruck,
               LogisticsHub, LogisticsRepository<T>.
   *(Trong lúc chờ Mốc 2, Thành viên 3 viết trước SimulationClock.cs
     và khung Menu giao diện trong Program.cs)*
       │
       ▼ (Thành viên 2 push lên GitHub ──► Thành viên 3 pull về)

[MỐC 3 - TÍCH HỢP & HOÀN THIỆN] ─► Thành viên 3 (cùng cả nhóm test)
   Hoàn thành: SimulationEngine.cs, CsvDataService.cs, ráp hoàn chỉnh Program.cs.
   Cả nhóm cùng chạy thử trên dữ liệu CSV, kiểm tra lỗi và vẽ sơ đồ UML.
```

---

## 3. Quy tắc phối hợp GitHub cho 3 người (Tránh xung đột code)

1. **Mỗi người chỉ sửa đúng các file được giao ở Mục 1** (không tự ý sửa chéo file của thành viên khác khi chưa thống nhất).
2. **Luôn kéo code mới trước khi làm việc:**
   ```bash
   git pull origin main
   ```
3. **Chỉ đẩy code khi Visual Studio báo Build thành công (`0 Errors`):**
   ```bash
   git add .
   git commit -m "feat(ten-ban): mo ta ngan gon file vua lam"
   git push origin main
   ```
4. **Chuẩn bị khi sang phiên bản Java:** Sau khi bản C# chạy mượt ở Mốc 3, giữ nguyên phân công này — mỗi người tự chuyển đổi đúng cụm file của mình sang cú pháp Java.
