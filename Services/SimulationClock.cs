namespace SmartLogistics.Services
{
    /// <summary>
    /// Đồng hồ đếm lượt chạy dùng chung cho toàn chương trình.
    /// Là static class: không thể khởi tạo bằng new, không thể kế thừa,
    /// chỉ chứa thành viên static. Cả Engine, Program và log đều đọc chung một giá trị.
    /// </summary>
    public static class SimulationClock
    {
        /// <summary>Lượt hiện tại (0 = chưa chạy lượt nào).</summary>
        public static int CurrentRound { get; private set; }

        /// <summary>Tăng bộ đếm lên 1 lượt. Engine gọi ở đầu mỗi lượt chạy.</summary>
        public static void NextRound()
        {
            CurrentRound++;
        }

        /// <summary>Đưa bộ đếm về 0 (dùng khi bắt đầu một phiên mô phỏng mới).</summary>
        public static void Reset()
        {
            CurrentRound = 0;
        }
    }
}
