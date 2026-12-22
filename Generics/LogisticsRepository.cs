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

        }

        public T? GetById(string id)
        {

        }

        public List<T> GetAll()
        {

        }

        public List<T> Find(Func<T, bool> predicate)
        {
            
            
            return KetQua;
        }


    }
}