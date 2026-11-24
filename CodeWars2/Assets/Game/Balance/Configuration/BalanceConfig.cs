using Unity.Entities;
using UnityEngine;

namespace Sprint2.Balance
{
    public static class BalanceConfig
    {
        public static T Read<T>(TextAsset asset) where T : class, new()
        {
            var config = new T();
            if (asset != null) JsonUtility.FromJsonOverwrite(asset.text, config);
            return config;
        }

        internal static T Read<T>(IBaker baker, TextAsset asset) where T : class, new()
        {
            baker.DependsOn(asset);
            return Read<T>(asset);
        }
    }
}
