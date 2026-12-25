using System.Globalization;
using System.Text;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.Enums;
using SmartLogistics.Models.Facilities;
using SmartLogistics.Models.Fleet;
using SmartLogistics.Models.ValueObjects;
using SmartLogistics.Services;

namespace SmartLogistics
{
    public class Program
    {
        // Thông số mặc định của từng loại xe (theo đặc tả trong README)
        private const double MotorbikeCapacityKg = 30;
        private const double MotorbikeSpeed = 12;
        private const double TruckCapacityKg = 1500;
        private const double TruckSpeed = 8;

        private static readonly SimulationEngine Engine = new();
        private static readonly CsvDataService Csv = new();
        private static readonly string DataDirectory = FindDataDirectory();

        private static string InputDir => Path.Combine(DataDirectory, "input");
        private static string OutputDir => Path.Combine(DataDirectory, "output");

        public static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            SimulationClock.Reset();
            Console.WriteLine("=== SMART LOGISTICS - MÔ PHỎNG GIAO NHẬN ===");
            LoadInitialData();

            try
            {
                RunMenuLoop();
            }
            catch (EndOfStreamException)
            {
                Console.WriteLine();
                Console.WriteLine("Đầu vào đã đóng, kết thúc chương trình.");
            }
        }

        // ------------------------------------------------------------------
        // Nạp dữ liệu ban đầu từ data/input/*.csv
        // ------------------------------------------------------------------

        private static void LoadInitialData()
        {
            Console.WriteLine($"Thư mục dữ liệu: {DataDirectory}");

            var hubs = new List<LogisticsHub>();
            var vehicles = new List<DeliveryVehicle>();
            var orders = new List<ShippingOrder>();

            SafeLoad("hubs.csv", () => hubs = Csv.LoadHubs(Path.Combine(InputDir, "hubs.csv")));
            PrintCsvWarnings();
            foreach (LogisticsHub hub in hubs)
                TryAdd(() => Engine.AddHub(hub), $"kho {hub.HubId}");

            SafeLoad("fleet.csv", () => vehicles = Csv.LoadVehicles(Path.Combine(InputDir, "fleet.csv"), hubs));
            PrintCsvWarnings();
            foreach (DeliveryVehicle vehicle in vehicles)
                TryAdd(() => Engine.AddVehicle(vehicle), $"xe {vehicle.VehicleId}");

            SafeLoad("orders.csv", () => orders = Csv.LoadOrders(Path.Combine(InputDir, "orders.csv")));
            PrintCsvWarnings();
            foreach (ShippingOrder order in orders)
                TryAdd(() => Engine.AddOrder(order), $"đơn {order.OrderId}");

            Console.WriteLine($"Đã nạp: {Engine.Hubs.Count} kho, {Engine.VehicleRepo.Count} xe, {Engine.OrderRepo.Count} đơn hàng.");
        }

        private static void PrintCsvWarnings()
        {
            foreach (string warning in Csv.Warnings)
                Console.WriteLine($"  [Bỏ qua] {warning}");
            Csv.Warnings.Clear();
        }

        // Đọc file có thể lỗi (thiếu file, bị khóa, không có quyền...) -> báo lỗi và đi tiếp, không làm sập chương trình.
        private static void SafeLoad(string fileLabel, Action loadAction)
        {
            try
            {
                loadAction();
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException
                                          or IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"  [Lỗi] Không đọc được {fileLabel}: {ex.Message}");
            }
        }

        private static void TryAdd(Action addAction, string what)
        {
            try
            {
                addAction();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                Console.WriteLine($"  [Bỏ qua] {what}: {ex.Message}");
            }
        }

        // Tìm thư mục "data" (chứa "input") bằng cách đi ngược lên từ thư mục chạy chương trình,
        // vì khi chạy từ Visual Studio file .exe nằm sâu trong bin/Debug/netX.
        private static string FindDataDirectory()
        {
            foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                DirectoryInfo? dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string candidate = Path.Combine(dir.FullName, "data");
                    if (Directory.Exists(Path.Combine(candidate, "input")))
                        return candidate;
                    dir = dir.Parent;
                }
            }

            return Path.Combine(Directory.GetCurrentDirectory(), "data");
        }

        // ------------------------------------------------------------------
        // Menu chính
        // ------------------------------------------------------------------

        private static void RunMenuLoop()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=============== MENU ===============");
                Console.WriteLine("1. Xem danh sách Kho, Đội xe, Đơn hàng");
                Console.WriteLine("2. Quản lý dữ liệu (Thêm Kho / Thêm Xe / Thêm Đơn hàng)");
                Console.WriteLine("3. Tự động gộp đơn hàng trùng tọa độ giao");
                Console.WriteLine("4. Tra cứu nhanh theo mã (ORD-... / VEH-...)");
                Console.WriteLine("5. CHẠY GIAO HÀNG (từng lượt hoặc tự động)");
                Console.WriteLine("6. Xem KPI & xuất báo cáo (CSV + Log)");
                Console.WriteLine("0. Thoát");

                int choice = ReadInt("Chọn chức năng: ", 0, 6);
                Console.WriteLine();

                switch (choice)
                {
                    case 1: ShowAllData(); break;
                    case 2: ManageDataMenu(); break;
                    case 3: MergeOrders(); break;
                    case 4: LookupById(); break;
                    case 5: RunSimulationMenu(); break;
                    case 6: ShowKpiAndExport(); break;
                    case 0:
                        Console.WriteLine("Tạm biệt!");
                        return;
                }
            }
        }

        // ------------------------------------------------------------------
        // [1] Xem danh sách
        // ------------------------------------------------------------------

        private static void ShowAllData()
        {
            Console.WriteLine($"--- KHO ({Engine.Hubs.Count}) ---");
            foreach (LogisticsHub hub in Engine.Hubs)
                Console.WriteLine($"{hub.HubId} | {hub.Name} | Tọa độ {hub.Location} | {hub.Vehicles.Count} xe");

            // Xe và đơn hàng cùng implement ITrackable nên in chung bằng một hàm (đa hình qua interface).
            Console.WriteLine($"--- ĐỘI XE ({Engine.VehicleRepo.Count}) ---");
            PrintTrackables(Engine.VehicleRepo.GetAll());

            Console.WriteLine($"--- ĐƠN HÀNG ({Engine.OrderRepo.Count}) ---");
            PrintTrackables(Engine.OrderRepo.GetAll());
        }

        private static void PrintTrackables(IEnumerable<ITrackable> items)
        {
            bool any = false;
            foreach (ITrackable item in items)
            {
                Console.WriteLine(item.GetStatusSummary());
                any = true;
            }

            if (!any) Console.WriteLine("(trống)");
        }

        // ------------------------------------------------------------------
        // [2] Thêm Kho / Xe / Đơn hàng (chỉ lưu trong RAM, không sửa file CSV gốc)
        // ------------------------------------------------------------------

        private static void ManageDataMenu()
        {
            Console.WriteLine("--- QUẢN LÝ DỮ LIỆU ---");
            Console.WriteLine("1. Thêm Kho");
            Console.WriteLine("2. Thêm Xe");
            Console.WriteLine("3. Thêm Đơn hàng");
            Console.WriteLine("0. Quay lại");

            switch (ReadInt("Chọn: ", 0, 3))
            {
                case 1: AddHubInteractive(); break;
                case 2: AddVehicleInteractive(); break;
                case 3: AddOrderInteractive(); break;
            }
        }

        private static void AddHubInteractive()
        {
            string id;
            while (true)
            {
                id = ReadNonEmpty("Mã kho (vd HUB-03): ");
                if (Engine.Hubs.Any(h => string.Equals(h.HubId, id, StringComparison.OrdinalIgnoreCase)))
                    Console.WriteLine("  ! Mã kho đã tồn tại, hãy nhập mã khác.");
                else
                    break;
            }

            string name = ReadNonEmpty("Tên kho: ");
            double x = ReadDouble("Tọa độ X: ");
            double y = ReadDouble("Tọa độ Y: ");

            try
            {
                var hub = new LogisticsHub(id, name, new GeoCoordinate(x, y));
                Engine.AddHub(hub);
                Console.WriteLine($"Đã thêm kho {hub.HubId} - {hub.Name} tại {hub.Location}.");
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                Console.WriteLine($"  [Lỗi] {ex.Message}");
            }
        }

        private static void AddVehicleInteractive()
        {
            if (Engine.Hubs.Count == 0)
            {
                Console.WriteLine("Chưa có kho nào. Hãy thêm kho trước khi thêm xe.");
                return;
            }

            Console.WriteLine("Loại xe: 1. Xe máy (30 kg, 12 km/lượt)   2. Xe tải thùng (1.500 kg, 8 km/lượt)");
            int type = ReadInt("Chọn loại xe: ", 1, 2);

            string id;
            while (true)
            {
                id = ReadNonEmpty("Mã xe (vd VEH-M05): ");
                if (Engine.VehicleRepo.Find(v => string.Equals(v.VehicleId, id, StringComparison.OrdinalIgnoreCase)).Count > 0)
                    Console.WriteLine("  ! Mã xe đã tồn tại, hãy nhập mã khác.");
                else
                    break;
            }

            LogisticsHub? hub = ReadExistingHub();
            if (hub is null)
            {
                Console.WriteLine("Đã hủy thêm xe.");
                return;
            }

            try
            {
                DeliveryVehicle vehicle;
                if (type == 1)
                {
                    vehicle = CsvDataService.CreateVehicle("Motorbike", id, hub, MotorbikeCapacityKg, MotorbikeSpeed, 0);
                }
                else
                {
                    double surcharge = ReadDouble("Phụ phí nhiên liệu (vd 0.25 = 25%): ", min: 0);
                    vehicle = CsvDataService.CreateVehicle("BoxTruck", id, hub, TruckCapacityKg, TruckSpeed, surcharge);
                }

                Engine.AddVehicle(vehicle);
                Console.WriteLine("Đã thêm xe: " + vehicle.GetStatusSummary());
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                Console.WriteLine($"  [Lỗi] {ex.Message}");
            }
        }

        private static void AddOrderInteractive()
        {
            if (Engine.Hubs.Count == 0)
            {
                Console.WriteLine("Chưa có kho nào. Hãy thêm kho trước khi thêm đơn hàng.");
                return;
            }

            LogisticsHub? hub = ReadExistingHub();
            if (hub is null)
            {
                Console.WriteLine("Đã hủy thêm đơn hàng.");
                return;
            }

            double destX = ReadDouble("Tọa độ giao X: ");
            double destY = ReadDouble("Tọa độ giao Y: ");
            double weight = ReadDouble("Khối lượng (kg, > 0): ", min: 0, minExclusive: true);

            Console.WriteLine("Mức ưu tiên: 1. Standard   2. Express   3. Critical");
            var priority = (CargoPriority)ReadInt("Chọn mức ưu tiên: ", 1, 3);

            Console.WriteLine("Gói cước: 1. Standard   2. Express");
            IPricingStrategy pricing = CsvDataService.CreatePricing(ReadInt("Chọn gói cước: ", 1, 2) == 1 ? "Standard" : "Express")!;

            try
            {
                // Constructor tự sinh mã ORD-xxx (biến static trong ShippingOrder)
                var order = new ShippingOrder(hub.HubId, new GeoCoordinate(destX, destY), weight, priority, pricing);
                Engine.AddOrder(order);
                Console.WriteLine("Đã thêm đơn: " + order.GetStatusSummary());
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                Console.WriteLine($"  [Lỗi] {ex.Message}");
            }
        }

        // Cho người dùng chọn một kho đang có; để trống để hủy.
        private static LogisticsHub? ReadExistingHub()
        {
            Console.WriteLine("Các kho hiện có: " + string.Join(", ", Engine.Hubs.Select(h => h.HubId)));

            while (true)
            {
                Console.Write("Mã kho (để trống để hủy): ");
                string input = ReadLine();
                if (input.Length == 0) return null;

                LogisticsHub? hub = Engine.Hubs.FirstOrDefault(h =>
                    string.Equals(h.HubId, input, StringComparison.OrdinalIgnoreCase));
                if (hub is not null) return hub;

                Console.WriteLine("  ! Không có kho này, hãy nhập lại.");
            }
        }

        // ------------------------------------------------------------------
        // [3] Gộp đơn trùng tọa độ
        // ------------------------------------------------------------------

        private static void MergeOrders()
        {
            int logStart = Engine.Logs.Count;
            int merged = Engine.MergeDuplicateOrders();

            if (merged == 0)
                Console.WriteLine("Không có đơn Pending nào trùng kho và tọa độ giao để gộp.");
            else
                Console.WriteLine($"Đã gộp thành công {merged} nhóm đơn hàng.");

            PrintNewLogs(logStart);
        }

        // ------------------------------------------------------------------
        // [4] Tra cứu ITrackable
        // ------------------------------------------------------------------

        private static void LookupById()
        {
            string id = ReadNonEmpty("Nhập mã cần tra (ORD-... hoặc VEH-...): ");
            ITrackable? item = Engine.SearchTrackable(id);

            if (item is null)
            {
                Console.WriteLine("Không tìm thấy mã này.");
                return;
            }

            string kind = item switch
            {
                ShippingOrder => "Đơn hàng",
                DeliveryVehicle => "Phương tiện",
                _ => "Đối tượng"
            };

            Console.WriteLine($"[{kind}] {item.GetStatusSummary()}");
            Console.WriteLine($"Vị trí hiện tại: {item.CurrentLocation}");
        }

        // ------------------------------------------------------------------
        // [5] Chạy mô phỏng
        // ------------------------------------------------------------------

        private static void RunSimulationMenu()
        {
            if (!Engine.HasPendingOrInTransitOrders())
            {
                Console.WriteLine("Không có đơn nào đang chờ hoặc đang giao. Hãy thêm đơn hàng mới để chạy tiếp.");
                return;
            }

            Console.WriteLine("1. Chạy 1 lượt");
            Console.WriteLine("2. Chạy tự động đến khi giao xong");
            Console.WriteLine("0. Quay lại");

            int mode = ReadInt("Chọn: ", 0, 2);
            if (mode == 0) return;

            int logStart = Engine.Logs.Count;
            if (mode == 1) Engine.RunNextRound();
            else Engine.RunAllRounds();

            PrintNewLogs(logStart);

            if (!Engine.HasPendingOrInTransitOrders())
            {
                Console.WriteLine();
                Console.WriteLine("Tất cả đơn hàng đã được xử lý xong.");
                ShowKpiAndExport();
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine($"Đã chạy tới lượt {SimulationClock.CurrentRound}, vẫn còn đơn chưa giao xong.");
            }
        }

        // ------------------------------------------------------------------
        // [6] KPI & xuất báo cáo
        // ------------------------------------------------------------------

        private static void ShowKpiAndExport()
        {
            Console.WriteLine(Engine.GetKpiSummary());

            string resultsPath = Path.Combine(OutputDir, "csharp_delivery_results.csv");
            string logPath = Path.Combine(OutputDir, "simulation_log.txt");

            try
            {
                Csv.ExportResults(resultsPath, Engine.OrderRepo.GetAll(), Engine.VehicleRepo.GetAll());
                Csv.ExportLogs(logPath, Engine.Logs);
                Console.WriteLine();
                Console.WriteLine($"Đã xuất báo cáo: {resultsPath}");
                Console.WriteLine($"Đã xuất nhật ký: {logPath}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Lỗi thường gặp: file CSV đang mở trong Excel nên bị khóa ghi.
                Console.WriteLine($"  [Lỗi] Không ghi được file báo cáo: {ex.Message}");
                Console.WriteLine("  Hãy đóng file đang mở (ví dụ trong Excel) rồi chọn lại chức năng 6.");
            }
        }

        private static void PrintNewLogs(int fromIndex)
        {
            for (int i = fromIndex; i < Engine.Logs.Count; i++)
                Console.WriteLine(Engine.Logs[i]);
        }

        // ------------------------------------------------------------------
        // Hàm nhập liệu có kiểm tra (nhập sai thì hỏi lại, không bao giờ làm sập chương trình)
        // ------------------------------------------------------------------

        private static string ReadLine()
        {
            string? line = Console.ReadLine();
            if (line is null) throw new EndOfStreamException();
            return line.Trim();
        }

        private static string ReadNonEmpty(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = ReadLine();
                if (input.Length > 0) return input;
                Console.WriteLine("  ! Không được để trống.");
            }
        }

        private static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(ReadLine(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                    && value >= min && value <= max)
                {
                    return value;
                }

                Console.WriteLine($"  ! Vui lòng nhập số nguyên từ {min} đến {max}.");
            }
        }

        private static double ReadDouble(string prompt, double? min = null, bool minExclusive = false)
        {
            while (true)
            {
                Console.Write(prompt);
                string raw = ReadLine().Replace(',', '.'); // chấp nhận cả "2,5" lẫn "2.5"

                if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                    || double.IsNaN(value) || double.IsInfinity(value))
                {
                    Console.WriteLine("  ! Vui lòng nhập một số hợp lệ.");
                    continue;
                }

                if (min.HasValue && (minExclusive ? value <= min.Value : value < min.Value))
                {
                    Console.WriteLine(minExclusive
                        ? $"  ! Giá trị phải lớn hơn {min.Value}."
                        : $"  ! Giá trị phải từ {min.Value} trở lên.");
                    continue;
                }

                return value;
            }
        }
    }
}
