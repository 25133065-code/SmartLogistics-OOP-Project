# SmartLogistics-OOP-Project (C# Version)

Hệ thống Mô phỏng & Quản lý Vận hành Giao nhận Logistics — Đồ án cuối kỳ môn Lập trình Hướng đối tượng (OOP 2026–2027).

## Ánh xạ yêu cầu OOP (12 lớp + 2 Interface)
| Cơ chế OOP | Thành phần áp dụng |
| :--- | :--- |
| **Encapsulation** | Kiểm soát cân nặng, tải trọng tối đa và chuyển trạng thái tại ShippingOrder, DeliveryVehicle, LogisticsHub. |
| **Inheritance** | DeliveryVehicle -> MotorbikeCourier, BoxTruck. |
| **Polymorphism** | Điều phối & mô phỏng đa hình qua List<DeliveryVehicle>, ITrackable, IPricingStrategy. |
| **Abstract / Virtual / Static** | abs




tract DeliveryVehicle, virtual CalculateOperatingCost(), static SimulationClock, static auto-ID. |
| **Interfaces** | ITrackable, IPricingStrategy. |
| **Operator Overloading** | GeoCoordinate (-, ==, !=), ShippingOrder (+, >, <). |
| **Generics** | LogisticsRepository<T> (where T : class, ITrackable). |
