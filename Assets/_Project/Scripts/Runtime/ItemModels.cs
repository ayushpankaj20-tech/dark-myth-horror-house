using UnityEngine;

namespace HH
{
    /// <summary>
    /// 3D models for small items (keys, fuses, keycard, pills...). Prefabs live in Resources/ItemModels/&lt;itemId&gt;
    /// (built by the HH editor menu from free CC0 models or simple shapes). Used in the hand, the pocket slots and
    /// for items put down on the floor.
    /// </summary>
    public static class ItemModels
    {
        public static readonly Vector3 HoldOffset = new Vector3(0.3f, -0.29f, 0.42f);

        public static Vector3 HoldEuler(string id)
        {
            switch (id)
            {
                case "keycard": return new Vector3(-20f, -25f, 0f);
                case "fuse": return new Vector3(0f, 0f, 70f);
                default: return new Vector3(-15f, -30f, 10f);
            }
        }

        public static GameObject Spawn(string id, Transform parent)
        {
            var prefab = Resources.Load<GameObject>("ItemModels/" + id);
            GameObject go;
            if (prefab) go = Object.Instantiate(prefab, parent, false);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(parent, false);
                go.transform.localScale = Vector3.one * 0.08f;
            }
            go.name = "Model_" + id;
            return go;
        }

        /// <summary>World bounds of a model (all renderers).</summary>
        public static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>An item lying in the world that can be taken back into a pocket.</summary>
        public static ItemPickup MakeWorldPickup(string id, string displayName, bool handheld = false)
        {
            var root = new GameObject("Dropped_" + id);
            var model = Spawn(id, root.transform);
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            var b = BoundsOf(model);
            var col = root.AddComponent<BoxCollider>();
            col.center = root.transform.InverseTransformPoint(b.center);
            col.size = Vector3.Max(b.size, Vector3.one * 0.25f);
            var p = root.AddComponent<ItemPickup>();
            p.itemId = id; p.displayName = displayName; p.stackable = true;
            if (handheld) { p.handheld = true; p.holdOffset = new Vector3(0.3f, -0.38f, 0.55f); p.holdEuler = new Vector3(10f, -90f, 0f); }
            return p;
        }
    }
}
