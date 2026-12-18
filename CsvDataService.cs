using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.Facilities;
using SmartLogistics.Models.Fleet;

namespace SmartLogistics.Services
{
   
    public class CsvDataService
    {
       
        public List<LogisticsHub> LoadHubs(string path)
        {
            throw new NotImplementedException();
        }

        public List<DeliveryVehicle> LoadVehicles(string path, List<LogisticsHub> hubs)
        {
            throw new NotImplementedException();
        }

        public List<ShippingOrder> LoadOrders(string path)
        {
           
            throw new NotImplementedException();
        }

        public void ExportResults(string path, List<ShippingOrder> orders, List<DeliveryVehicle> vehicles)
        {
            
        }

        
        public void ExportLogs(string path, List<string> logs)
        {
           
        }
    }
}
