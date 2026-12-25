using System.Globalization;
using System.Text;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.Enums;
using SmartLogistics.Models.Facilities;
using SmartLogistics.Models.Fleet;
using SmartLogistics.Models.ValueObjects;
using SmartLogistics.Services.Pricing;

namespace SmartLogistics.Services
{
    /// <summary>
    /// Đọc dữ liệu đầu vào (hubs.csv, fleet.csv, orders.csv) và xuất báo cáo đầu ra.
    /// - Dòng lỗi được BỎ QUA và ghi vào <see cref="Warnings"/>, chương trình không bị sập.
    /// - File không tồn tại / không đọc được: ném FileNotFoundException / IOException để Program báo lỗi.
    /// </summary>
    public class CsvDataService
    {
        /// <summary>Danh sách cảnh báo (dòng sai định dạng, dữ liệu không hợp lệ...) của các lần đọc file.</summary>
        public List<string> Warnings { get; } = new();

        // ------------------------------------------------------------------
        // Đọc CSV đầu vào
        // ------------------------------------------------------------------

        /// <summary>hubs.csv: HubId,Name,X,Y</summary>
        public List<LogisticsHub> LoadHubs(string path)
        {
            var hubs = new List<LogisticsHub>();

            foreach ((int lineNo, string[] c) in ReadRows(path, expectedColumns: 4))
            {
                if (!TryParseDouble(c[2], out double x) || !TryParseDouble(c[3], out double y))
                {
                    Warn(path, lineNo, "tọa độ X, Y không phải số.");
                    continue;
                }

                try
                {
                    hubs.Add(new LogisticsHub(c[0], c[1], new GeoCoordinate(x, y)));
                }
                catch (ArgumentException ex)
                {
                    Warn(path, lineNo, CleanMessage(ex));
                }
            }

            return hubs;
        }

        /// <summary>fleet.csv: VehicleId,Type,HubId,MaxCapacityKg,SpeedKmPerRound,FuelSurchargeRate</summary>
        public List<DeliveryVehicle> LoadVehicles(string path, List<LogisticsHub> hubs)
        {
            var vehicles = new List<DeliveryVehicle>();

            foreach ((int lineNo, string[] c) in ReadRows(path, expectedColumns: 6))
            {
                LogisticsHub? hub = hubs.FirstOrDefault(h => string.Equals(h.HubId, c[2], StringComparison.OrdinalIgnoreCase));
                if (hub is null)
                {
                    Warn(path, lineNo, $"xe {c[0]} thuộc kho {c[2]} không tồn tại.");
                    continue;
                }

                if (!TryParseDouble(c[3], out double capacity) ||
                    !TryParseDouble(c[4], out double speed) ||
                    !TryParseDouble(c[5], out double fuelSurchargeRate))
                {
                    Warn(path, lineNo, "tải trọng, tốc độ hoặc FuelSurchargeRate không phải số.");
                    continue;
                }

                try
                {
                    vehicles.Add(CreateVehicle(c[1], c[0], hub, capacity, speed, fuelSurchargeRate));
                }
                catch (ArgumentException ex)
                {
                    Warn(path, lineNo, CleanMessage(ex));
                }
            }

            return vehicles;
        }

        /// <summary>orders.csv: OrderId,HubId,DestX,DestY,WeightKg,Priority,PricingType</summary>
        public List<ShippingOrder> LoadOrders(string path)
        {
            var orders = new List<ShippingOrder>();

            foreach ((int lineNo, string[] c) in ReadRows(path, expectedColumns: 7))
            {
                if (!TryParseDouble(c[2], out double destX) ||
                    !TryParseDouble(c[3], out double destY) ||
                    !TryParseDouble(c[4], out double weightKg))
                {
                    Warn(path, lineNo, "tọa độ đích hoặc khối lượng không phải số.");
                    continue;
                }

                if (!Enum.TryParse(c[5], ignoreCase: true, out CargoPriority priority) || !Enum.IsDefined(priority))
                {
                    Warn(path, lineNo, $"mức ưu tiên '{c[5]}' không hợp lệ (Standard / Express / Critical).");
                    continue;
                }

                IPricingStrategy? pricing = CreatePricing(c[6]);
                if (pricing is null)
                {
                    Warn(path, lineNo, $"gói cước '{c[6]}' không hợp lệ (Standard / Express).");
                    continue;
                }

                try
                {
                    // Constructor nhận sẵn mã đơn (giữ nguyên ORD-xxx trong file)
                    orders.Add(new ShippingOrder(c[0], c[1], new GeoCoordinate(destX, destY), weightKg, priority, pricing));
                }
                catch (ArgumentException ex)
                {
                    Warn(path, lineNo, CleanMessage(ex));
                }
            }

            return orders;
        }

        // ------------------------------------------------------------------
        // Tạo đối tượng dùng chung cho cả đọc CSV và nhập tay trong menu
        // ------------------------------------------------------------------

        /// <summary>
        /// Nhà máy tạo xe theo loại. Đây là NƠI DUY NHẤT gọi constructor MotorbikeCourier / BoxTruck;
        /// nếu constructor của lớp xe thay đổi thì chỉ cần sửa tại đây.
        /// </summary>
        public static DeliveryVehicle CreateVehicle(
            string type, string vehicleId, LogisticsHub hub,
            double maxCapacityKg, double speedKmPerRound, double fuelSurchargeRate)
        {
            switch (type.Trim().ToLowerInvariant())
            {
                case "motorbike":
                case "motorbikecourier":
                    return new MotorbikeCourier(vehicleId, hub.HubId, hub.Location, maxCapacityKg, speedKmPerRound);

                case "boxtruck":
                case "truck":
                    return new BoxTruck(vehicleId, hub.HubId, hub.Location, maxCapacityKg, speedKmPerRound, fuelSurchargeRate);

                default:
                    throw new ArgumentException($"Loại xe '{type}' không hợp lệ (Motorbike / BoxTruck).");
            }
        }

        /// <summary>Chọn chiến lược tính cước theo tên; trả về null nếu tên không hợp lệ.</summary>
        public static IPricingStrategy? CreatePricing(string pricingType)
        {
            return pricingType.Trim().ToLowerInvariant() switch
            {
                "standard" => new StandardPricing(),
                "express" => new ExpressPricing(),
                _ => null
            };
        }

        // ------------------------------------------------------------------
        // Xuất báo cáo đầu ra
        // ------------------------------------------------------------------

        /// <summary>
        /// Xuất csharp_delivery_results.csv: mỗi đơn một dòng với doanh thu, chi phí xe, lợi nhuận.
        /// Đơn chưa giao xong (Pending / InTransit / Failed) có doanh thu = chi phí = 0.
        /// </summary>
        public void ExportResults(string path, List<ShippingOrder> orders, List<DeliveryVehicle> vehicles)
        {
            EnsureDirectoryExists(path);

            // UTF8 có BOM để Excel mở tiếng Việt không bị lỗi font
            using var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            writer.WriteLine("OrderId,HubId,VehicleId,WeightKg,DistanceKm,Status,Revenue,OperatingCost,Profit");

            foreach (ShippingOrder order in orders.OrderBy(o => o.OrderId, StringComparer.OrdinalIgnoreCase))
            {
                DeliveryVehicle? vehicle = vehicles.FirstOrDefault(v =>
                    string.Equals(v.VehicleId, order.AssignedVehicleId, StringComparison.OrdinalIgnoreCase));

                bool delivered = order.Status == OrderStatus.Delivered;
                double revenue = delivered ? order.CalculateShippingFee() : 0;
                double cost = delivered && vehicle is not null ? vehicle.CalculateOperatingCost(order.DistanceKm) : 0;

                writer.WriteLine(string.Join(",",
                    order.OrderId,
                    order.OriginHubId,
                    order.AssignedVehicleId ?? "",
                    Num(order.WeightKg),
                    Num(order.DistanceKm),
                    order.Status,
                    Num(revenue),
                    Num(cost),
                    Num(revenue - cost)));
            }
        }

        /// <summary>Xuất simulation_log.txt: nhật ký chi tiết từng lượt chạy.</summary>
        public void ExportLogs(string path, List<string> logs)
        {
            EnsureDirectoryExists(path);
            File.WriteAllLines(path, logs, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }

        // ------------------------------------------------------------------
        // Hàm hỗ trợ nội bộ
        // ------------------------------------------------------------------

        // Đọc file CSV: bỏ dòng tiêu đề, bỏ dòng trống, cắt khoảng trắng, kiểm tra đủ số cột.
        private List<(int LineNumber, string[] Columns)> ReadRows(string path, int expectedColumns)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Không tìm thấy file dữ liệu: {path}", path);

            var rows = new List<(int, string[])>();

            // using: file tự đóng kể cả khi có lỗi giữa chừng. StreamReader tự bỏ ký tự BOM đầu file.
            using var reader = new StreamReader(path, Encoding.UTF8);

            string? line;
            int lineNo = 0;
            while ((line = reader.ReadLine()) != null)
            {
                lineNo++;
                if (lineNo == 1) continue;                    // dòng tiêu đề
                if (string.IsNullOrWhiteSpace(line)) continue; // dòng trống

                string[] columns = line.Split(',').Select(s => s.Trim()).ToArray();
                if (columns.Length != expectedColumns)
                {
                    Warn(path, lineNo, $"sai số cột (cần {expectedColumns}, có {columns.Length}).");
                    continue;
                }

                rows.Add((lineNo, columns));
            }

            return rows;
        }

        // InvariantCulture: luôn hiểu dấu '.' là dấu thập phân, không phụ thuộc máy cài tiếng Việt hay tiếng Anh.
        private static bool TryParseDouble(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                   && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static string Num(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static void EnsureDirectoryExists(string filePath)
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
        }

        // ArgumentException tự thêm đuôi " (Parameter 'xxx')" vào Message; cắt bỏ cho thông báo gọn.
        private static string CleanMessage(Exception ex)
        {
            int index = ex.Message.IndexOf(" (Parameter", StringComparison.Ordinal);
            return index >= 0 ? ex.Message.Substring(0, index) : ex.Message;
        }

        private void Warn(string path, int lineNo, string message)
        {
            Warnings.Add($"{Path.GetFileName(path)} dòng {lineNo}: {message}");
        }
    }
}
