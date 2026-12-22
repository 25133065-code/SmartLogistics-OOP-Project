using System;
using System.Security.Cryptography.X509Certificates;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.Enums;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Fleet
{
    public abstract class DeliveryVehicle : ITrackable
    {
        private string sVehicleId;
        private string sHubId;
        private double dMaxCapacityKg;
        private double dSpeedKmPerRound;
        private GeoCoordinate GHubLocation;
        private GeoCoordinate GCurrentLocation;
        private double dRemainingKm;
        private bool bIsAvailable;
        private ShippingOrder? SCurrentOrder;


        public string VehicleId
        {
            get { return sVehicleId; }
        }

        public string HubId
        {
            get { return sHubId; }
        }

        public string TrackingId
        {
            get { return sVehicleId; }
        }

        public double MaxCapacityKg
        {
            get { return dMaxCapacityKg; }
        }

        public double SpeedKmPerRound
        {
            get { return dSpeedKmPerRound; }
        }

        public GeoCoordinate HubLocation
        {

            get { return GHubLocation; }
        }

        public GeoCoordinate CurrentLocation
        {
            get { return GCurrentLocation; }
            protected set { GCurrentLocation = value; }
        }

        public double RemainingKm
        {
            get { return dRemainingKm; }
            protected set { dRemainingKm = value; }
        }

        public bool IsAvailable
        {
            get { return bIsAvailable; }
            protected set { bIsAvailable = value; }
        }

        public ShippingOrder? CurrentOrder
        {
            get { return SCurrentOrder; }
            protected set { SCurrentOrder = value; }
        }


        protected DeliveryVehicle(string VehicleId, string HubId, double MaxCapacityKg, double SpeedKmPerRound, GeoCoordinate HubLocation)//đủ tham số cho BoxTruck, MotorbikeCourier
        {
            sVehicleId = VehicleId;
            sHubId = HubId;
            dMaxCapacityKg = MaxCapacityKg;
            GHubLocation = HubLocation;
            dSpeedKmPerRound = SpeedKmPerRound;
            GCurrentLocation = HubLocation;
            dRemainingKm = 0;
            bIsAvailable = true;
            SCurrentOrder = null;


        }

        ~DeliveryVehicle()
        {
        }

        public void AssignOrder(ShippingOrder order, double distanceKm)
        {
            SCurrentOrder = order;
            dRemainingKm = distanceKm;
            bIsAvailable = false;
            GCurrentLocation = GHubLocation;

            order.MarkInTransit(sVehicleId, distanceKm);

        }

        public abstract string MoveNextRound();

        public virtual double CalculateOperatingCost(double km)
        {
            double ChiPhi = km * 2000;
            return ChiPhi;

        }

        public void CompleteDelivery()
        {
            if (SCurrentOrder != null && SCurrentOrder.Status == OrderStatus.InTransit)
            {
                SCurrentOrder.MarkDelivered();
            }

            SCurrentOrder = null;
            dRemainingKm = 0;
            GCurrentLocation = GHubLocation;
            bIsAvailable = true;

        }

        public string GetStatusSummary()
        {
            string TenLoaiXe = GetType().Name;
            string TrangThai;
            string ViTri;

            if (bIsAvailable == true)
            {
                TrangThai = "Free";
                ViTri = string.Format("Tại kho {0} {1}", sHubId, GHubLocation);


            }
            else
            {
                string MaDon = "??";
                if(SCurrentOrder != null)
                {
                    MaDon = SCurrentOrder.OrderId;
                }

                TrangThai = "Đang giao đơn " + MaDon;
                ViTri = string.Format("Còn {0} km tới đích", dRemainingKm);

            }

            string KetQua = string.Format("[{0}]{1}\nKho{2}\nTrạng Thái:{3}\nVị Trí:{4}\nTải tối đa:{5}kg\nTốc Độ:{6} km/lượt", sVehicleId, TenLoaiXe, sHubId, TrangThai, ViTri, dMaxCapacityKg, dSpeedKmPerRound);

            return KetQua;
        }

    }
}