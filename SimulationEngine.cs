using SmartLogistics.Generics;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.Enums;
using SmartLogistics.Models.Facilities;
using SmartLogistics.Models.Fleet;

namespace SmartLogistics.Services
{
    
    public class SimulationEngine
    {
        public List<LogisticsHub> Hubs { get; } = new();
        public LogisticsRepository<DeliveryVehicle> VehicleRepo { get; } = new();
        public LogisticsRepository<ShippingOrder> OrderRepo { get; } = new();
        public List<string> Logs { get; } = new();

        public double TotalRevenue { get; private set; }
        public double TotalOperatingCost { get; private set; }
        public double TotalProfit => TotalRevenue - TotalOperatingCost;

        
        public void AddHub(LogisticsHub hub)
        {
           
        }

        public void AddVehicle(DeliveryVehicle vehicle)
        {
           
        }

        public void AddOrder(ShippingOrder order)
        {
           
        }

        
        public int MergeDuplicateOrders()
        {
            
            throw new NotImplementedException();
        }

        
        public bool HasPendingOrInTransitOrders()
        {
            throw new NotImplementedException();
        }

        public void RunNextRound()
        {
        }

        public void RunAllRounds()
        {
        }

        private void DispatchOrders()
        {
        }

        private void MoveVehicles()
        {
            
        }

        private void CompleteArrivals()
        {
           
        }

        
        public ITrackable? SearchTrackable(string id)
        {
            
            throw new NotImplementedException();
        }

        
        public string GetKpiSummary()
        {
            throw new NotImplementedException();
        }
    }
}
