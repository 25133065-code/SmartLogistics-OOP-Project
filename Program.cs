using System.Text;
using SmartLogistics.Services;

namespace SmartLogistics
{
    
    public class Program
    {
        private static readonly SimulationEngine Engine = new();
        private static readonly CsvDataService Csv = new();

        public static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8; 
            Console.InputEncoding = Encoding.UTF8;

            SimulationClock.Reset();
            LoadInitialData();
            RunMenuLoop();
        }

        private static void LoadInitialData()
        {
    
        }

        private static void RunMenuLoop()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("MENU");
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

        private static void ShowAllData()
        {
            Console.WriteLine("TODO: ShowAllData");
        }

       
        private static void ManageDataMenu()
        {
        
            Console.WriteLine("TODO: ManageDataMenu");
        }

        private static void AddHubInteractive()
        {

        
        }

        private static void AddVehicleInteractive()
        {
           
        }

        private static void AddOrderInteractive()
        {

        }
           

        private static void MergeOrders()
        {
            Console.WriteLine("TODO: MergeOrders");
        }

        private static void LookupById()
        {
            Console.WriteLine("TODO: LookupById");
        }

        private static void RunSimulationMenu()
        {
            Console.WriteLine("TODO: RunSimulationMenu");
        }

        private static void ShowKpiAndExport()
        {
            Console.WriteLine("TODO: ShowKpiAndExport");
        }

        
        private static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? line = Console.ReadLine();
                if (line is null) throw new EndOfStreamException(); // đầu vào đã đóng (vd chạy bằng file)

                if (int.TryParse(line.Trim(), out int value) && value >= min && value <= max)
                    return value;

                Console.WriteLine($"  ! Vui lòng nhập số nguyên từ {min} đến {max}.");
            }
        }

    }
}
