using UnityEngine;

namespace HH
{
    /// <summary>The watering can (a big item, carried in the hand). Holds water for 3 plants; refill at the rain barrel.</summary>
    public class WateringCan : MonoBehaviour
    {
        public const string Id = "watering_can";
        public int capacity = 3;
        public int Water { get; set; }
        public static WateringCan Held => ItemHand.Instance && ItemHand.Instance.Held ? ItemHand.Instance.Held.GetComponent<WateringCan>() : null;
    }
}
