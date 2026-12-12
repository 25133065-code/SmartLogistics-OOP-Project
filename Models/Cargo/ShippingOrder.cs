using System;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Enums;
using SmartLogistics.Models.ValueObjects;
using SmartLogistics.Services.Pricing;

namespace SmartLogistics.Models.Cargo
{
    public class ShippingOrder : ITrackable
    {
        private static int _nextId = 1;

        public string OrderId { get; }
        public string TrackingId => OrderId;
        public string OriginHubId { get; }
        public GeoCoordinate Destination { get; }
        public GeoCoordinate CurrentLocation => Destination;
        public double WeightKg { get; }
        public CargoPriority Priority { get; }
        public OrderStatus Status { get; private set; }
        public IPricingStrategy PricingStrategy { get; }
        public string? AssignedVehicleId { get; private set; }
        public double DistanceKm { get; private set; }

        // Constructor 1: Tự động sinh mã đơn (dùng khi thêm tay hoặc gộp đơn bằng toán tử +)
        public ShippingOrder(
            string originHubId,
            GeoCoordinate destination,
            double weightKg,
            CargoPriority priority,
            IPricingStrategy pricingStrategy)
            : this(GenerateNextOrderId(), originHubId, destination, weightKg, priority, pricingStrategy)
        {
        }

        // Constructor 2: Nhận mã đơn có sẵn (dùng khi đọc từ file orders.csv)
        public ShippingOrder(
            string orderId,
            string originHubId,
            GeoCoordinate destination,
            double weightKg,
            CargoPriority priority,
            IPricingStrategy pricingStrategy)
        {
            if (string.IsNullOrWhiteSpace(orderId))
                throw new ArgumentException("Mã đơn hàng không được để trống.", nameof(orderId));
            if (string.IsNullOrWhiteSpace(originHubId))
                throw new ArgumentException("Mã kho xuất phát không được để trống.", nameof(originHubId));
            if (weightKg <= 0)
                throw new ArgumentException("Khối lượng đơn hàng phải lớn hơn 0 kg.", nameof(weightKg));

            OrderId = orderId.Trim();
            SyncNextId(OrderId);

            OriginHubId = originHubId.Trim();
            Destination = destination ?? throw new ArgumentNullException(nameof(destination));
            WeightKg = weightKg;
            Priority = priority;
            PricingStrategy = pricingStrategy ?? throw new ArgumentNullException(nameof(pricingStrategy));

            // Trạng thái mặc định khi khởi tạo đơn hàng mới
            Status = OrderStatus.Pending;
            AssignedVehicleId = null;
            DistanceKm = 0;
        }

        private static string GenerateNextOrderId()
        {
            return $"ORD-{_nextId++:D3}";
        }

        // Đồng bộ bộ đếm static để mã sinh tự động không trùng với mã đọc từ CSV
        private static void SyncNextId(string orderId)
        {
            if (orderId.StartsWith("ORD-", StringComparison.OrdinalIgnoreCase))
            {
                string numberPart = orderId.Substring(4);
                if (int.TryParse(numberPart, out int parsedNumber) && parsedNumber >= _nextId)
                {
                    _nextId = parsedNumber + 1;
                }
            }
        }

        public void MarkInTransit(string vehicleId, double distanceKm)
        {
            if (Status != OrderStatus.Pending)
                throw new InvalidOperationException($"Đơn {OrderId} đang ở trạng thái {Status}, không thể chuyển sang InTransit.");
            if (string.IsNullOrWhiteSpace(vehicleId))
                throw new ArgumentException("Mã phương tiện không được để trống.", nameof(vehicleId));
            if (distanceKm < 0)
                throw new ArgumentException("Quãng đường không được âm.", nameof(distanceKm));

            AssignedVehicleId = vehicleId;
            DistanceKm = distanceKm;
            Status = OrderStatus.InTransit;
        }

        public void MarkDelivered()
        {
            if (Status != OrderStatus.InTransit)
                throw new InvalidOperationException($"Đơn {OrderId} chưa ở trạng thái InTransit nên không thể chốt Delivered.");

            Status = OrderStatus.Delivered;
        }

        public void MarkFailed()
        {
            Status = OrderStatus.Failed;
        }

        public double CalculateShippingFee()
        {
            return PricingStrategy.CalculateCost(this, DistanceKm);
        }

        public string GetStatusSummary()
        {
            string vehicleInfo = string.IsNullOrEmpty(AssignedVehicleId) ? "Chưa gán xe" : AssignedVehicleId;
            return $"[{OrderId}] Kho: {OriginHubId} -> Đích: {Destination} | {WeightKg:0.##} kg | " +
                   $"Ưu tiên: {Priority} | Gói: {PricingStrategy.StrategyName} | Trạng thái: {Status} | Xe: {vehicleInfo}";
        }

        // Nạp chồng toán tử (+) gộp 2 đơn Pending có cùng kho xuất phát và cùng tọa độ giao
        public static ShippingOrder operator +(ShippingOrder a, ShippingOrder b)
        {
            if (a is null) throw new ArgumentNullException(nameof(a));
            if (b is null) throw new ArgumentNullException(nameof(b));

            if (a.Status != OrderStatus.Pending || b.Status != OrderStatus.Pending)
                throw new InvalidOperationException("Chỉ được gộp các đơn hàng đang ở trạng thái Pending.");

            if (!string.Equals(a.OriginHubId, b.OriginHubId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Không thể gộp 2 đơn hàng khác kho xuất phát.");

            if (a.Destination != b.Destination)
                throw new InvalidOperationException("Không thể gộp 2 đơn hàng khác tọa độ giao.");

            double mergedWeight = a.WeightKg + b.WeightKg;
            CargoPriority mergedPriority = a.Priority >= b.Priority ? a.Priority : b.Priority;
            IPricingStrategy mergedStrategy =
                (a.PricingStrategy is ExpressPricing || b.PricingStrategy is ExpressPricing || mergedPriority != CargoPriority.Standard)
                    ? new ExpressPricing()
                    : new StandardPricing();

            return new ShippingOrder(a.OriginHubId, a.Destination, mergedWeight, mergedPriority, mergedStrategy);
        }

        // Nạp chồng toán tử (>) so sánh độ ưu tiên đơn hàng
        public static bool operator >(ShippingOrder a, ShippingOrder b)
        {
            if (a is null) throw new ArgumentNullException(nameof(a));
            if (b is null) throw new ArgumentNullException(nameof(b));

            return a.Priority > b.Priority;
        }

        // Nạp chồng toán tử (<) so sánh độ ưu tiên đơn hàng
        public static bool operator <(ShippingOrder a, ShippingOrder b)
        {
            if (a is null) throw new ArgumentNullException(nameof(a));
            if (b is null) throw new ArgumentNullException(nameof(b));

            return a.Priority < b.Priority;
        }
    }
}
