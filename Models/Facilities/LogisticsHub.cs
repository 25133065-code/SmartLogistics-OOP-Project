using System;
using SmartLogistics.Models.Fleet;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Facilities
{
    public class LogisticsHub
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

        public LogisticsHub(string HubId, string Name, GeoCoordinate Location)
        {
            sHubId = HubId;
            sName = Name;
            GLocation = Location;
            LVehicles = new List<DeliveryVehicle>();

        }

        public void AddVehicle(DeliveryVehicle vehicle)
        {
            LVehicles.Add(vehicle);
        }

        public DeliveryVehicle? FindAvailableVehicle(double weightKg)
        {
            DeliveryVehicle? ChonDuoc = null;
            foreach (DeliveryVehicle vehicle in LVehicles)
            {
                if (vehicle.IsAvailable == false)
                {
                    continue;
                }

                if (vehicle.MaxCapacityKg < weightKg)
                {
                    continue;
                }

                if (ChonDuoc == null)
                {
                    ChonDuoc = vehicle;
                }
                else if (vehicle.MaxCapacityKg < ChonDuoc.MaxCapacityKg)
                {
                    ChonDuoc = vehicle;
                }
            }

            return ChonDuoc;
        }
    }
}