using UnityEngine;

namespace HH
{
    /// <summary>Room outlines for the in-game map pieces (drawn by code from these numbers, matching the house builder).</summary>
    public static class MapData
    {
        public struct Room
        {
            public string name; public float x0, x1, z0, z1;
            public Room(string n, float a, float b, float c, float d) { name = n; x0 = a; x1 = b; z0 = c; z1 = d; }
        }

        public static Room[] Rooms(string level)
        {
            switch (level)
            {
                case "ground": return new[] {
                    new Room("Living room",0,9,0,8), new Room("Foyer",9,15,0,8), new Room("Library",15,22,0,8), new Room("",22,24,0,8),
                    new Room("Dining room",0,9,8,14), new Room("Corridor",9,24,8,11), new Room("WC",9,13,11,14), new Room("Cellar stairs",13,20,11,14),
                    new Room("Study",20,24,11,14), new Room("Kitchen",0,10,14,20.5f), new Room("Pantry",0,3,20.5f,24), new Room("Mudroom",3,10,20.5f,24),
                    new Room("Porch",6,18,-3,0) };
                case "upper": return new[] {
                    new Room("Grandma",0,6,0,6.4f), new Room("Sitting room",6,13,0,6.4f), new Room("",13,15,0,6.4f), new Room("Music room",15,22,0,6.4f),
                    new Room("",22,24,0,9.2f), new Room("Corridor",0,22,6.4f,9.2f), new Room("Bath",0,4,9.2f,14), new Room("",4,6,9.2f,14), new Room("",6,8,9.2f,14),
                    new Room("Guest",8,12,9.2f,14), new Room("Box room",12,16,9.2f,14), new Room("Child",16,20.5f,9.2f,14), new Room("Store",20.5f,24,9.2f,14),
                    new Room("Master bedroom",0,10,14,21), new Room("Bath",0,4,21,24), new Room("Walk-in",4,10,21,24), new Room("Balcony",6,18,-3,0) };
                case "attic": return new[] { new Room("Attic", 0, 24, 0, 14) };
                case "basement": return new[] {
                    new Room("Boiler room",13,24,0,8), new Room("Storage",13,24,8,14), new Room("Coal room",8,13,0,6), new Room("Laundry",8,13,6,14),
                    new Room("Wine cellar",0,10,14,24), new Room("Cellar",0,8,3,14), new Room("Shrine",0,8,0,3), new Room("Tunnel",-9,0,11,13) };
                case "grounds": return new[] {
                    new Room("",-18,44,-18,44), new Room("House",0,24,0,14), new Room("",0,10,14,24), new Room("Porch",6,18,-3,0),
                    new Room("Greenhouse",26,36,24,32), new Room("Shed",-10,-5,-11,-6), new Room("Well",-9.4f,-6.6f,10.6f,13.4f), new Room("Hut",-12.8f,-9.2f,1.2f,4.8f), new Room("Gate",10.2f,13.8f,-18.5f,-17.5f) };
            }
            return new Room[0];
        }

        /// <summary>Which map piece shows where the player stands right now.</summary>
        public static string LevelAt(Vector3 p)
        {
            if (p.y > 7f) return "attic";
            if (p.y > 3f) return "upper";
            if (p.y < -2f) return "basement";
            bool inHouse = (p.x > 0 && p.x < 24 && p.z > -3 && p.z < 14) || (p.x > 0 && p.x < 10 && p.z >= 14 && p.z < 24);
            return inHouse ? "ground" : "grounds";
        }
    }
}
