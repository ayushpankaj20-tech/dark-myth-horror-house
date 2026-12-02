using UnityEditor;
using UnityEngine;

namespace HH.EditorTools
{
    /// <summary>Game name and author for the builds (window title, itch.io download).</summary>
    public static class Branding
    {
        public const string Product = "DARK MYTH : HORROR HOUSE";
        public const string Company = "Ayush Pankaj";

        [MenuItem("HH/Apply Branding")]
        public static void Apply()
        {
            PlayerSettings.productName = Product;
            PlayerSettings.companyName = Company;
            AssetDatabase.SaveAssets();
            Debug.Log($"[HH] product='{PlayerSettings.productName}' company='{PlayerSettings.companyName}' data='{Application.persistentDataPath}'");
        }
    }
}
