using System.Globalization;
using System.Text;
using SmartLogistics.Generics;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.Enums;
using SmartLogistics.Models.Facilities;
using SmartLogistics.Models.Fleet;

namespace SmartLogistics.Services
{
    /// <summary>
    /// Bộ não điều phối: giữ dữ liệu kho/xe/đơn, gộp đơn trùng tọa độ,
    /// chạy từng lượt giao hàng đa kho và tính KPI.
    /// </summary>
    public class SimulationEngine
    {
        // Chốt chặn an toàn để RunAllRounds không bao giờ lặp vô hạn nếu dữ liệu bất thường.
        private const int MaxRoundsSafetyLimit = 1000;

        public List<LogisticsHub> Hubs { get; } = new();
        public LogisticsRepository<DeliveryVehicle> VehicleRepo { get; } = new();
        public LogisticsRepository<ShippingOrder> OrderRepo { get; } = new();
        public List<string> Logs { get; } = new();

        public double TotalRevenue { get; private set; }
        public double TotalOperatingCost { get; private set; }
        public double TotalProfit => TotalRevenue - TotalOperatingCost;

        // ------------------------------------------------------------------
        // 1. Thêm dữ liệu
        // ------------------------------------------------------------------

        public void AddHub(LogisticsHub hub)
        {
            if (hub is null) throw new ArgumentNullException(nameof(hub));
            if (FindHub(hub.HubId) is not null)
                throw new InvalidOperationException($"Mã kho {hub.HubId} đã tồn tại.");

            Hubs.Add(hub);
        }

        public void AddVehicle(DeliveryVehicle vehicle)
        {
            if (vehicle is null) throw new ArgumentNullException(nameof(vehicle));

            LogisticsHub hub = FindHub(vehicle.HubId)
                ?? throw new InvalidOperationException(
                    $"Không tìm thấy kho {vehicle.HubId} cho xe {vehicle.VehicleId}.");

            if (VehicleRepo.Find(v => SameId(v.VehicleId, vehicle.VehicleId)).Count > 0)
                throw new InvalidOperationException($"Mã xe {vehicle.VehicleId} đã tồn tại.");

            // Xe thuộc kho nào thì nằm trong danh sách xe của kho đó (kho tìm xe rảnh qua danh sách này).
            if (!hub.Vehicles.Contains(vehicle))
                hub.AddVehicle(vehicle);

            VehicleRepo.Add(vehicle);
        }

        public void AddOrder(ShippingOrder order)
        {
            if (order is null) throw new ArgumentNullException(nameof(order));

            if (FindHub(order.OriginHubId) is null)
                throw new InvalidOperationException(
                    $"Đơn {order.OrderId} có kho xuất phát {order.OriginHubId} không tồn tại.");

            if (OrderRepo.Find(o => SameId(o.OrderId, order.OrderId)).Count > 0)
                throw new InvalidOperationException($"Mã đơn {order.OrderId} đã tồn tại.");

            OrderRepo.Add(order);
        }

        // ------------------------------------------------------------------
        // 2. Tự động gộp đơn trùng kho xuất phát + trùng tọa độ giao
        // ------------------------------------------------------------------

        /// <summary>
        /// Quét các đơn Pending, đơn nào cùng kho và cùng tọa độ giao (toán tử ==)
        /// thì gộp bằng toán tử +, xóa các đơn cũ và thêm đơn mới vào kho đơn hàng.
        /// Không gộp nếu tổng khối lượng vượt tải xe lớn nhất của kho (tránh biến 2 đơn giao được thành 1 đơn thất bại).
        /// </summary>
        /// <returns>Số đơn mới được tạo ra nhờ gộp (mỗi nhóm trùng tọa độ cho ra 1 đơn).</returns>
        public int MergeDuplicateOrders()
        {
            List<ShippingOrder> pending = OrderRepo.Find(o => o.Status == OrderStatus.Pending);
            var consumedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int mergedGroups = 0;

            for (int i = 0; i < pending.Count; i++)
            {
                ShippingOrder first = pending[i];
                if (consumedIds.Contains(first.OrderId)) continue;

                LogisticsHub? hub = FindHub(first.OriginHubId);
                double capacityLimit = hub is null ? 0 : MaxCapacityOfHub(hub);

                ShippingOrder merged = first;
                var sourceIds = new List<string> { first.OrderId };

                for (int j = i + 1; j < pending.Count; j++)
                {
                    ShippingOrder other = pending[j];
                    if (consumedIds.Contains(other.OrderId)) continue;

                    bool sameHub = string.Equals(merged.OriginHubId, other.OriginHubId, StringComparison.OrdinalIgnoreCase);
                    bool sameDestination = merged.Destination == other.Destination; // toán tử == của GeoCoordinate
                    if (!sameHub || !sameDestination) continue;

                    if (capacityLimit > 0 && merged.WeightKg + other.WeightKg > capacityLimit)
                    {
                        AddLog($"Bỏ qua gộp đơn {other.OrderId} vào {merged.OrderId}: tổng khối lượng vượt tải xe lớn nhất của kho {first.OriginHubId} ({capacityLimit:0.##} kg).");
                        continue;
                    }

                    try
                    {
                        merged = merged + other; // toán tử + của ShippingOrder -> sinh đơn mới
                    }
                    catch (InvalidOperationException ex)
                    {
                        AddLog($"Không gộp được đơn {other.OrderId}: {ex.Message}");
                        continue;
                    }

                    sourceIds.Add(other.OrderId);
                }

                if (sourceIds.Count < 2) continue;

                foreach (string id in sourceIds)
                {
                    OrderRepo.Remove(id);
                    consumedIds.Add(id);
                }

                OrderRepo.Add(merged);
                mergedGroups++;
                AddLog($"Gộp các đơn [{string.Join(", ", sourceIds)}] thành {merged.OrderId}: " +
                       $"{merged.WeightKg:0.##} kg, ưu tiên {merged.Priority}, gói {merged.PricingStrategy.StrategyName}.");
            }

            return mergedGroups;
        }

        // ------------------------------------------------------------------
        // 3. Chạy mô phỏng
        // ------------------------------------------------------------------

        public bool HasPendingOrInTransitOrders()
        {
            return OrderRepo.Find(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.InTransit).Count > 0;
        }

        /// <summary>Chạy 1 lượt: (1) gán đơn cho xe rảnh -> (2) xe đang chạy di chuyển -> (3) chốt đơn & giải phóng xe.</summary>
        public void RunNextRound()
        {
            SimulationClock.NextRound();
            AddLog($"===== BẮT ĐẦU LƯỢT {SimulationClock.CurrentRound} =====");

            DispatchOrders();
            MoveVehicles();
            CompleteArrivals();
        }

        /// <summary>Chạy liên tục từng lượt cho đến khi không còn đơn Pending / InTransit.</summary>
        public void RunAllRounds()
        {
            int executedRounds = 0;

            while (HasPendingOrInTransitOrders())
            {
                if (executedRounds >= MaxRoundsSafetyLimit)
                {
                    AddLog($"Dừng khẩn cấp: đã chạy quá {MaxRoundsSafetyLimit} lượt mà vẫn còn đơn chưa xử lý xong.");
                    break;
                }

                RunNextRound();
                executedRounds++;
            }
        }

        // Bước 1: Điều phối. Đơn ưu tiên cao (Critical -> Express -> Standard) được chọn xe trước.
        private void DispatchOrders()
        {
            List<ShippingOrder> pending = OrderRepo.Find(o => o.Status == OrderStatus.Pending);

            pending.Sort((a, b) =>
            {
                if (a > b) return -1; // toán tử > của ShippingOrder: ưu tiên cao xếp trước
                if (a < b) return 1;
                return string.Compare(a.OrderId, b.OrderId, StringComparison.OrdinalIgnoreCase);
            });

            foreach (ShippingOrder order in pending)
            {
                LogisticsHub? hub = FindHub(order.OriginHubId);
                if (hub is null)
                {
                    order.MarkFailed();
                    AddLog($"Đơn {order.OrderId} THẤT BẠI: không tìm thấy kho {order.OriginHubId}.");
                    continue;
                }

                // Không xe nào của kho chở nổi (ví dụ đơn > 1.500 kg) -> báo Failed, tránh chờ vô hạn.
                if (order.WeightKg > MaxCapacityOfHub(hub))
                {
                    order.MarkFailed();
                    AddLog($"Đơn {order.OrderId} THẤT BẠI: {order.WeightKg:0.##} kg vượt tải mọi xe của kho {hub.HubId}.");
                    continue;
                }

                DeliveryVehicle? vehicle = hub.FindAvailableVehicle(order.WeightKg); // Best-Fit
                if (vehicle is null)
                {
                    AddLog($"Đơn {order.OrderId} ({order.Priority}, {order.WeightKg:0.##} kg) tại {hub.HubId} chờ xe rảnh.");
                    continue;
                }

                double distanceKm = hub.Location - order.Destination; // toán tử - của GeoCoordinate
                vehicle.AssignOrder(order, distanceKm);

                // Phòng trường hợp AssignOrder đã tự chuyển trạng thái đơn: chỉ gọi MarkInTransit khi đơn còn Pending.
                if (order.Status == OrderStatus.Pending)
                    order.MarkInTransit(vehicle.VehicleId, distanceKm);

                AddLog($"Gán đơn {order.OrderId} ({order.Priority}) cho xe {vehicle.VehicleId} " +
                       $"[{vehicle.GetType().Name}] từ {hub.HubId}, quãng đường {distanceKm:0.##} km.");
            }
        }

        // Bước 2: Đa hình. Engine chỉ biết "DeliveryVehicle"; xe máy hay xe tải tự thực thi MoveNextRound của mình.
        private void MoveVehicles()
        {
            foreach (DeliveryVehicle vehicle in VehicleRepo.GetAll().Where(v => !v.IsAvailable).ToList())
            {
                AddLog(vehicle.MoveNextRound());
            }
        }

        // Bước 3: Xe tới nơi -> chốt đơn, tính doanh thu (IPricingStrategy) và chi phí xe, giải phóng xe.
        private void CompleteArrivals()
        {
            foreach (DeliveryVehicle vehicle in VehicleRepo.GetAll().Where(v => !v.IsAvailable && v.RemainingKm <= 0).ToList())
            {
                ShippingOrder? order = vehicle.CurrentOrder;
                if (order is null) continue;

                double revenue = order.CalculateShippingFee();                    // đa hình qua IPricingStrategy
                double operatingCost = vehicle.CalculateOperatingCost(order.DistanceKm); // đa hình qua virtual/override

                // Giải phóng xe trước, rồi chốt đơn nếu xe chưa tự chốt (tránh chốt Delivered hai lần).
                vehicle.CompleteDelivery();
                if (order.Status == OrderStatus.InTransit)
                    order.MarkDelivered();

                TotalRevenue += revenue;
                TotalOperatingCost += operatingCost;

                AddLog($"Xe {vehicle.VehicleId} giao xong đơn {order.OrderId}. " +
                       $"Doanh thu {FormatMoney(revenue)}, chi phí {FormatMoney(operatingCost)}, " +
                       $"lợi nhuận {FormatMoney(revenue - operatingCost)}. Xe về kho {vehicle.HubId}, sẵn sàng.");
            }
        }

        // ------------------------------------------------------------------
        // 4. Tra cứu & KPI
        // ------------------------------------------------------------------

        /// <summary>Tra cứu theo mã ORD-... hoặc VEH-... qua interface ITrackable.</summary>
        public ITrackable? SearchTrackable(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            id = id.Trim();

            ITrackable? found = OrderRepo.Find(o => SameId(o.TrackingId, id)).FirstOrDefault();
            found ??= VehicleRepo.Find(v => SameId(v.TrackingId, id)).FirstOrDefault();
            return found;
        }

        public string GetKpiSummary()
        {
            List<ShippingOrder> orders = OrderRepo.GetAll();
            int delivered = orders.Count(o => o.Status == OrderStatus.Delivered);
            int inTransit = orders.Count(o => o.Status == OrderStatus.InTransit);
            int pending = orders.Count(o => o.Status == OrderStatus.Pending);
            int failed = orders.Count(o => o.Status == OrderStatus.Failed);
            double totalKm = orders.Where(o => o.Status == OrderStatus.Delivered).Sum(o => o.DistanceKm);

            var sb = new StringBuilder();
            sb.AppendLine("========== KPI TỔNG KẾT ==========");
            sb.AppendLine($"Số lượt đã chạy        : {SimulationClock.CurrentRound}");
            sb.AppendLine($"Tổng số đơn            : {orders.Count}");
            sb.AppendLine($"  - Đã giao            : {delivered}");
            sb.AppendLine($"  - Đang vận chuyển    : {inTransit}");
            sb.AppendLine($"  - Đang chờ           : {pending}");
            sb.AppendLine($"  - Thất bại           : {failed}");
            sb.AppendLine($"Tổng quãng đường giao  : {totalKm:0.##} km");
            sb.AppendLine($"Tổng doanh thu         : {FormatMoney(TotalRevenue)}");
            sb.AppendLine($"Tổng chi phí vận hành  : {FormatMoney(TotalOperatingCost)}");
            sb.Append($"Tổng lợi nhuận         : {FormatMoney(TotalProfit)}");
            return sb.ToString();
        }

        /// <summary>Định dạng tiền kiểu Việt Nam: 3.780.000đ (không phụ thuộc cài đặt ngôn ngữ của máy).</summary>
        public static string FormatMoney(double amount)
        {
            return amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.') + "đ";
        }

        // ------------------------------------------------------------------
        // Hàm hỗ trợ nội bộ
        // ------------------------------------------------------------------

        private LogisticsHub? FindHub(string hubId)
        {
            return Hubs.FirstOrDefault(h => SameId(h.HubId, hubId));
        }

        private static double MaxCapacityOfHub(LogisticsHub hub)
        {
            return hub.Vehicles.Count == 0 ? 0 : hub.Vehicles.Max(v => v.MaxCapacityKg);
        }

        private static bool SameId(string? a, string? b)
        {
            return string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private void AddLog(string message)
        {
            Logs.Add($"[Lượt {SimulationClock.CurrentRound}] {message}");
        }
    }
}
