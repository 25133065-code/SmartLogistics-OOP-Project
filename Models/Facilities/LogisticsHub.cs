using System;
using SmartLogistics.Models.Fleet;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Facilities
{
    public class LogicticsHub
    {
        private string sHubId;
        private string sName;
        private GeoCoordinate GLocation;
        private List<DeliveryVehicle> LVehicles;

        public string HubId
        {
            get { return sHubId; }
        }

        public string Name
        {
            get { return sName; }
        }

        public GeoCoordinate Location
        {
            get { return GLocation; }
        }

        public List<DeliveryVehicle> Vehicles
        {
            get { return LVehicles; }
        }

        public LogicticsHub(string HubId, string Name, GeoCoordinate Location)
        {
            sHubId = HubId;
            sName = Name;
            GLocation = Location;
            LVehicles = new List<DeliveryVehicle>();

        }

        public void AddVehicle(DeliveryVehicle vehicle)
        {

        }

        public DeliveryVehicle? FindAvailableVehicle(double weightKg)
        {

        }
    }
}