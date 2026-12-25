using System;
using SmartLogistics.Interfaces;
namespace SmartLogistics.Generics
{
    public class LogisticsReponsitory<T> where T : class, ITrackable
    {
        private List<T> lItems;

        public int Count
        {
            get { return lItems.Count; }
        }

        public LogisticsReponsitory()
        {
            lItems = new List<T>();
        }

        public void Add(T item)
        {
            lItems.Add(item);
        }

        public bool Remove(string id)
        {
            T? TimThay = GetById(id);
            if (TimThay == null)
            {
                return false;
            }

            lItems.Remove(TimThay);
            return true;

        }

        public T? GetById(string id)
        {
            foreach (T item in lItems)
            {
                if (item.TrackingId == id)
                {
                    return item;
                }
            }

            return null;
        }

        public List<T> GetAll()
        {
            return lItems;
        }

        public List<T> Find(Func<T, bool> predicate)
        {
            List<T> KetQua = new List<T>();

            foreach (T item in lItems)
            {
                if (predicate(item) == true)
                {
                    KetQua.Add(item);
                }
            }
            
            return KetQua;
        }


    }
}