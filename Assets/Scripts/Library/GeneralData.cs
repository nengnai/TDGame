// 用于泛型数据的存储

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TDGameLibrary
{
    public abstract class GeneralData
    {
    }

    public class LocationTargetData : GeneralData
    {
        public Vector3 Location;
    }
    
    
    
    
    // 多个泛型数据的容器
    public class GeneralDataContainer
    {
        private readonly Dictionary<FGameTag, GeneralData> Data = new();

        public void Add(FGameTag InGameTag, GeneralData InData)
        {
            Data.Add(InGameTag, InData);
        }

        public T Get<T>(FGameTag InGameTag) where T : GeneralData
        {
            if (Data.TryGetValue(InGameTag, out var data))
            {
                return data as T;
            }

            return null;
        }

        public IEnumerable<T> GetAll<T>()
            where T : GeneralData
        {
            return Data.Values.OfType<T>();
        }
    }
}