using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace HH.EditorTools
{
    /// <summary>
    /// Builds the whole game scene from code (HH menu). Re-run any time; the scene is recreated from scratch.
    ///
    /// L-shaped house: main block x 0..24, z 0..14 + kitchen wing x 0..10, z 14..24. Front (porch) faces south.
    /// Levels (floor tops): basement -4, ground 0, upper 4, attic 8 (inside the pitched roof).
    ///
    /// GROUND   Living 0-9|0-8  Foyer+grand stairs 9-15|0-8  Library 15-22|0-8  (secret shaft 22-24)
    ///          Dining 0-9|8-14  Corridor 9-24|8-10.2  WC 9-13  Cellar stairs 13-20  Study 20-24 (|10.2-14)
    ///          Kitchen 0-10|14-20.5  Pantry 0-3|20.5-24  Mudroom 3-10|20.5-24 (back door)
    /// UPPER    Grandma's room 0-6|0-6.4  Sitting room 6-13 (balcony)  Stairwell 13-15  Music room 15-22
    ///          Corridor 0-22|6.4-8.6  Bath 0-4  Linen 4-6  Wing hall 6-8  Guest 8-12  Box room 12-16  Child 16-20.5  Storeroom 20.5-24
    ///          Master bedroom 0-10|14-21  Master bath 0-4|21-24  Walk-in wardrobe 4-10|21-24
    /// BASEMENT Boiler 13-24|0-8  Storage 13-24|8-14  Cellar (flooded) 4-13|0-14  Shrine 0-4|4-10  Tunnel to the well
    /// ATTIC    under the main gable roof, ladder from the box room
    /// </summary>
    public static class HHBuilder
    {
        const string Root = "Assets/_Project";
        const string ScenePath = Root + "/Scenes/HorrorHouse.unity";
        const string MatDir = Root + "/Materials/Greybox";
        const string MeshDir = Root + "/Materials/Meshes";

        const float B = -4f, G = 0f, U = 4f, A = 8f;
        const float RoomH = 3.8f, Slab = 0.2f, WallT = 0.2f;
        const float DoorW = 1.3f, DoorH = 2.7f;

        // ================================================================ menu
        [MenuItem("HH/Rebuild ALL", priority = 0)]
        public static void RebuildAll()
        {
            PlayerSettings.runInBackground = true;
            ItemModelBuilder.BuildAll();
            MixamoSetup.Ensure();
            BuildHouseScene();
            Debug.Log("[HH] Rebuild ALL finished: " + ScenePath);
        }

        [MenuItem("HH/Rebuild House Scene", priority = 20)]
        public static void BuildHouseScene()
        {
            doorRecs.Clear(); zoneRecs.Clear();
            EnsureFolders();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            liftSpots.Clear();
            SetupLighting();

            var house = new GameObject("House").transform;
            BuildBasement(Child(house, "0_Basement"));
            BuildGround(Child(house, "1_Ground"));
            BuildUpper(Child(house, "2_Upper"));
            BuildRoofAndAttic(Child(house, "3_Roof_Attic"));
            BuildPorch(Child(house, "Porch_Balcony"));
            BuildOutside(Child(null, "Outside"));
            LinkShortcuts();

            BuildPlayer(new Vector3(5f, G + 0.05f, 19.2f), 180f);
            BuildStartItems();
            new GameObject("DevCheats (editor only)").AddComponent<HH.DevCheats>();

            SignsAndLabels();
            HH.EditorTools.ShipTools.AddSceneVolume();
            BakeNavMesh();
            HouseTextures.Apply();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        // ================================================================ materials
        static Material Plaster => Mat("Wall_Plaster", new Color(0.55f, 0.52f, 0.48f));
        static Material Plaster2 => Mat("Wall_Plaster_Upper", new Color(0.5f, 0.47f, 0.45f));
        static Material Wallpaper => Mat("Wall_Wallpaper", new Color(0.42f, 0.36f, 0.32f));
        static Material Ext => Mat("Wall_Exterior", new Color(0.40f, 0.37f, 0.35f));
        static Material Stone => Mat("Wall_Stone", new Color(0.30f, 0.30f, 0.30f));
        static Material Wood => Mat("Floor_Wood", new Color(0.33f, 0.24f, 0.17f));
        static Material DarkWood => Mat("Floor_DarkWood", new Color(0.25f, 0.18f, 0.13f));
        static Material Tiles => Mat("Floor_Tiles", new Color(0.42f, 0.42f, 0.40f));
        static Material Carpet => Mat("Floor_Carpet", new Color(0.30f, 0.12f, 0.12f));
        static Material Concrete => Mat("Floor_Concrete", new Color(0.33f, 0.33f, 0.32f));
        static Material DoorMat => Mat("Door_Wood", new Color(0.28f, 0.19f, 0.12f));
        static Material PropWood => Mat("Prop_Wood", new Color(0.36f, 0.27f, 0.19f));
        static Material Metal => Mat("Prop_Metal", new Color(0.25f, 0.26f, 0.28f));
        static Material RailMat => Mat("Rail", new Color(0.22f, 0.16f, 0.11f));
        static Material Frame => Mat("Prop_Frame", new Color(0.45f, 0.36f, 0.2f));

        // ================================================================ GROUND FLOOR
        static void BuildGround(Transform p)
        {
            float y = G;
            var f = Child(p, "Floors");
            Floor(f, "Floor_Living", 0, 9, 0, 8, y, Wood);
            Floor(f, "Floor_Foyer", 9, 15, 0, 8, y, DarkWood);
            Floor(f, "Floor_Library", 15, 22, 0, 8, y, Carpet);
            Floor(f, "Floor_Shaft", 22, 24, 0, 8, y, DarkWood);
            Floor(f, "Floor_Dining", 0, 9, 8, 14, y, Wood);
            Floor(f, "Floor_Corridor", 9, 24, 8, 11f, y, DarkWood);
            Floor(f, "Floor_WC", 9, 13, 11f, 14, y, Tiles);
            Floor(f, "Floor_CellarStairs", 13, 20, 11f, 14, y, DarkWood, new Rect(14.6f, 11.4f, 4.8f, 2.3f));
            Floor(f, "Floor_Study", 20, 24, 11f, 14, y, Wood, new Rect(20.15f, 11.15f, 1.0f, 0.9f));   // broken hole down to the basement storage
            Floor(f, "Floor_Kitchen", 0, 10, 14, 20.5f, y, Tiles);
            Floor(f, "Floor_Pantry", 0, 3, 20.5f, 24, y, Tiles);
            Floor(f, "Floor_Mudroom", 3, 10, 20.5f, 24, y, Concrete);

            var w = Child(p, "Walls");
            // Exterior
            Wall(w, "Ext_S", -0.1f, 0, 24.1f, 0, y, Ext, Win(2.5f), Win(6.5f), Opening(12f, 1.8f, 3.0f), Win(18.5f));
            Wall(w, "Ext_W", 0, 0, 0, 24, y, Ext, Win(4f), Win(11f), Win(17.5f));
            Wall(w, "Ext_E", 24, 0, 24, 14, y, Ext, Win(12f));
            Wall(w, "Ext_N_Main", 10, 14, 24.1f, 14, y, Ext, Win(11.5f, 0.8f, 1.6f), Win(22f));
            Wall(w, "Ext_E_Wing", 10, 14, 10, 24, y, Ext, Win(16.5f), Opening(22.2f));
            Wall(w, "Ext_N_Wing", -0.1f, 24, 10.1f, 24, y, Ext, Win(6.5f));
            // Interior
            Wall(w, "Living_Foyer", 9, 0, 9, 8, y, Wallpaper, Opening(4f));
            Wall(w, "Foyer_Library", 15, 0, 15, 8, y, Plaster);
            Wall(w, "Library_Shaft", 22, 0, 22, 8, y, Plaster, Opening(7.2f));
            Wall(w, "Living_Dining", 0, 8, 9, 8, y, Wallpaper);   // closed: the weapon cabinet stands here
            Wall(w, "Foyer_Corridor", 9, 8, 15, 8, y, Plaster, Opening(12f, 3.2f, 3.0f));
            Wall(w, "Library_Corridor", 15, 8, 24, 8, y, Plaster, Opening(18.5f));
            Wall(w, "Dining_Corridor", 9, 8, 9, 14, y, Wallpaper, Opening(9.5f));
            Wall(w, "Corridor_North", 9, 11f, 24, 11f, y, Plaster, Opening(11f, 1.0f), Opening(13.9f), Opening(22f));
            Wall(w, "WC_Stairs", 13, 11f, 13, 14, y, Plaster);
            Wall(w, "Stairs_Study", 20, 11f, 20, 14, y, Plaster);
            Wall(w, "Dining_Kitchen", -0.1f, 14, 10, 14, y, Plaster, Opening(5f));
            Wall(w, "Kitchen_Back", 0, 20.5f, 10, 20.5f, y, Plaster, Opening(1.5f, 1.0f), Opening(6.5f));
            Wall(w, "Pantry_Mudroom", 3, 20.5f, 3, 24, y, Plaster);

            var d = Child(p, "Doors");
            MakeDoor(d, "Door_Front", new Vector3(12f, y, 0f), true, 1.8f, 3.0f, DoorMat).doorName = "front door";
            MakeDoor(d, "Door_Living", new Vector3(9f, y, 4f), false, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_Dining", new Vector3(9f, y, 9.5f), false, DoorW, DoorH, DoorMat);
            var lib = MakeDoor(d, "Door_Library", new Vector3(18.5f, y, 8f), true, DoorW, DoorH, DoorMat);
            lib.doorName = "library door";
            lib.isLocked = true;
            lib.requiredFlag = HH.GameFlags.LibraryOpen;
            lib.lockedMessage = "Locked. No keyhole, just four little portrait frames carved into the wood.";
            MakeDoor(d, "Door_WC", new Vector3(11f, y, 11f), true, 1.0f, DoorH, DoorMat).doorName = "toilet door";
            MakeDoor(d, "Door_CellarStairs", new Vector3(13.9f, y, 11f), true, DoorW, DoorH, DoorMat).doorName = "cellar door";
            MakeDoor(d, "Door_Study", new Vector3(22f, y, 11f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_Kitchen", new Vector3(5f, y, 14f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_Pantry", new Vector3(1.5f, y, 20.5f), true, 1.0f, DoorH, DoorMat).doorName = "pantry door";
            MakeDoor(d, "Door_Mudroom", new Vector3(6.5f, y, 20.5f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_Back", new Vector3(10f, y, 22.2f), false, DoorW, DoorH, DoorMat).doorName = "back door";

            var pr = Child(p, "Props");
            var stairMat = Mat("Stairs_Wood", new Color(0.30f, 0.22f, 0.16f));
            // Grand staircase in the foyer (up along +Z), cellar stairs (down along +X), secret stairs (up along -Z)
            Stairs(pr, "Stairs_Grand", new Vector3(14f, y, 1.5f), Vector3.forward, 2f, 4f, stairMat);
            Stairs(pr, "Stairs_Cellar", new Vector3(19.4f, B, 12.5f), Vector3.left, 2f, 4f, stairMat);
            Box(pr, "Rail_Cellar_S", new Vector3(17f, y + 0.5f, 11.35f), new Vector3(4.8f, 1f, 0.08f), RailMat);
            Box(pr, "Rail_Cellar_N", new Vector3(17f, y + 0.5f, 13.75f), new Vector3(4.8f, 1f, 0.08f), RailMat);
            Stairs(pr, "Stairs_Secret", new Vector3(23f, y, 6.4f), Vector3.back, 1.8f, 4f, stairMat);

            // Living room: sofa, fireplace, 4 portraits (puzzle 2)
            Box(pr, "Living_Sofa", new Vector3(4.5f, y + 0.4f, 1.0f), new Vector3(2.6f, 0.8f, 0.9f), Mat("Prop_Fabric", new Color(0.25f, 0.2f, 0.22f)));
            Box(pr, "Living_Table", new Vector3(4.5f, y + 0.25f, 3.0f), new Vector3(1.4f, 0.5f, 0.8f), PropWood);
            Box(pr, "Living_Fireplace", new Vector3(7.4f, y + 0.7f, 7.65f), new Vector3(1.8f, 1.4f, 0.5f), Stone);
            foreach (var (pz, i) in new[] { (1.5f, 1), (2.7f, 2), (5.3f, 3), (6.5f, 4) })
                Box(pr, $"PuzzleSpot_Portrait_{i}", new Vector3(0.15f, y + 1.9f, pz), new Vector3(0.08f, 0.9f, 0.75f), Frame);

            // Foyer: newspaper table (time of death clue)
            Box(pr, "PuzzleSpot_Newspaper_Table", new Vector3(10f, y + 0.4f, 6.8f), new Vector3(0.8f, 0.8f, 1.2f), PropWood);

            // Library: clock, shelves, desk, secret bookshelf (puzzle 3)
            Box(pr, "PuzzleSpot_GrandfatherClock", new Vector3(15.5f, y + 1.15f, 0.45f), new Vector3(0.7f, 2.3f, 0.45f), PropWood);
            Box(pr, "Library_Shelf_W", new Vector3(15.35f, y + 1.3f, 4.5f), new Vector3(0.5f, 2.6f, 4.5f), PropWood);
            Box(pr, "Library_Shelf_S", new Vector3(20.8f, y + 1.3f, 0.35f), new Vector3(2f, 2.6f, 0.5f), PropWood);
            Box(pr, "Library_Desk", new Vector3(18.5f, y + 0.4f, 4f), new Vector3(2f, 0.8f, 1f), PropWood);
            var secret = Box(pr, "PuzzleSpot_SecretBookshelf", new Vector3(21.75f, y + 1.35f, 7.2f), new Vector3(0.35f, 2.7f, 1.4f), PropWood);
            secret.isStatic = false;
            var mover = secret.AddComponent<HH.FlagMover>();
            mover.flag = HH.GameFlags.SecretStairsOpen;
            mover.offset = new Vector3(0f, 0f, -1.5f);
            mover.sound = "door_open";

            // Dining, WC, study
            Box(pr, "Dining_Table", new Vector3(4.5f, y + 0.4f, 11f), new Vector3(3.2f, 0.8f, 1.2f), PropWood);
            Box(pr, "WC_Toilet", new Vector3(10f, y + 0.25f, 13.4f), new Vector3(0.45f, 0.5f, 0.7f), Mat("Prop_Porcelain", new Color(0.75f, 0.75f, 0.72f)));
            Box(pr, "Study_Desk", new Vector3(21f, y + 0.4f, 13.4f), new Vector3(1.6f, 0.8f, 0.8f), PropWood);

            // Kitchen: table, counters, lift (to the master bedroom), pantry hiding place
            var counter = Mat("Prop_Counter", new Color(0.5f, 0.5f, 0.48f));
            Box(pr, "Kitchen_Table", new Vector3(5f, y + 0.4f, 17.2f), new Vector3(1.8f, 0.8f, 1.0f), PropWood);
            Box(pr, "Kitchen_Counter_E", new Vector3(9.55f, y + 0.45f, 18.3f), new Vector3(0.7f, 0.9f, 3.6f), counter);
            Box(pr, "Kitchen_Counter_N", new Vector3(4f, y + 0.45f, 20.05f), new Vector3(2.6f, 0.9f, 0.7f), counter);
            KitchenLift(pr, new Vector3(0.45f, y, 15.6f), "ground");
            Wardrobe(pr, "Hide_Pantry", new Vector3(1.5f, y, 23.45f), 180f, "Hide in the pantry");
            Box(pr, "Mudroom_Bench", new Vector3(5f, y + 0.25f, 23.6f), new Vector3(2f, 0.5f, 0.5f), PropWood);
            ViceBench(pr, new Vector3(8.1f, y, 23.5f));

            CreakyBoards(Child(p, "CreakyBoards"), y,
                (new Vector3(12f, 0, 9.5f), 0f), (new Vector3(17f, 0, 9.5f), 0f), (new Vector3(11f, 0, 5.5f), 90f),
                (new Vector3(2f, 0, 6.6f), 90f), (new Vector3(6.5f, 0, 11f), 0f));

            var l = Child(p, "Lights");
            RoomLight(l, "Light_Living", new Vector3(4.5f, y + 3.4f, 4f), 0.8f);
            RoomLight(l, "Light_Foyer", new Vector3(11.5f, y + 3.4f, 4f), 0.7f);
            RoomLight(l, "Light_Library", new Vector3(18.5f, y + 3.4f, 4f), 0.8f);
            RoomLight(l, "Light_Dining", new Vector3(4.5f, y + 3.4f, 11f), 0.7f);
            RoomLight(l, "Light_Corridor_W", new Vector3(12f, y + 3.4f, 9.5f), 0.5f, 6f);
            RoomLight(l, "Light_Corridor_E", new Vector3(20f, y + 3.4f, 9.5f), 0.5f, 6f);
            RoomLight(l, "Light_WC", new Vector3(11f, y + 3.4f, 12.5f), 0.4f, 5f);
            RoomLight(l, "Light_CellarStairs", new Vector3(14f, y + 3.4f, 12.5f), 0.4f, 6f);
            RoomLight(l, "Light_Study", new Vector3(22f, y + 3.4f, 12.5f), 0.5f, 5f);
            RoomLight(l, "Light_Kitchen", new Vector3(5f, y + 3.4f, 17.2f), 0.9f);
            RoomLight(l, "Light_Mudroom", new Vector3(6.5f, y + 3.4f, 22.2f), 0.4f, 6f);
            var lamp = RoomLight(l, "OilLamp_Kitchen", new Vector3(5.5f, y + 1.1f, 17.2f), 0.9f, 6f, false);
            lamp.color = new Color(1f, 0.65f, 0.35f);
            lamp.shadows = LightShadows.Soft;

            var z = Child(p, "RoomZones");
            Zone(z, "Living room", 0, 9, 0, 8, y); Zone(z, "Foyer", 9, 15, 0, 8, y); Zone(z, "Library", 15, 22, 0, 8, y);
            Zone(z, "Secret stairs", 22, 24, 0, 8, y, 7.8f); Zone(z, "Dining room", 0, 9, 8, 14, y); Zone(z, "Ground corridor", 9, 24, 8, 11f, y);
            Zone(z, "Toilet", 9, 13, 11f, 14, y); Zone(z, "Cellar stairs", 13, 20, 11f, 14, y); Zone(z, "Study", 20, 24, 11f, 14, y);
            Zone(z, "Kitchen", 0, 10, 14, 20.5f, y); Zone(z, "Pantry", 0, 3, 20.5f, 24, y); Zone(z, "Mudroom", 3, 10, 20.5f, 24, y);
        }

        // ================================================================ UPPER FLOOR
        static void BuildUpper(Transform p)
        {
            float y = U;
            var f = Child(p, "Floors");
            var child = Mat("Floor_ChildCarpet", new Color(0.25f, 0.28f, 0.35f));
            Floor(f, "Floor_Grandma", 0, 6, 0, 6.4f, y, Carpet, new Rect(3.65f, 4.05f, 1.1f, 1.1f));
            Floor(f, "Floor_Sitting", 6, 13, 0, 6.4f, y, Wood);
            Floor(f, "Floor_Stairwell", 13, 15, 0, 6.4f, y, DarkWood, new Rect(13f, 1.5f, 2f, 4.9f));
            Floor(f, "Floor_Music", 15, 22, 0, 6.4f, y, Wood);
            Floor(f, "Floor_Shaft", 22, 24, 0, 9.2f, y, DarkWood, new Rect(22f, 1.6f, 2f, 4.8f));
            Floor(f, "Floor_Corridor", 0, 22, 6.4f, 9.2f, y, DarkWood);
            Floor(f, "Floor_Bath", 0, 4, 9.2f, 14, y, Tiles);
            Floor(f, "Floor_Linen", 4, 6, 9.2f, 14, y, Wood);
            Floor(f, "Floor_WingHall", 6, 8, 9.2f, 14, y, DarkWood);
            Floor(f, "Floor_Guest", 8, 12, 9.2f, 14, y, Carpet);
            Floor(f, "Floor_BoxRoom", 12, 16, 9.2f, 14, y, Wood);
            Floor(f, "Floor_Child", 16, 20.5f, 9.2f, 14, y, child);
            Floor(f, "Floor_Storeroom", 20.5f, 24, 9.2f, 14, y, Wood, new Rect(22f, 11.9f, 1.1f, 1.1f));
            Floor(f, "Floor_Master", 0, 10, 14, 21, y, Carpet);
            Floor(f, "Floor_MasterBath", 0, 4, 21, 24, y, Tiles);
            Floor(f, "Floor_WalkIn", 4, 10, 21, 24, y, Wood);

            var w = Child(p, "Walls");
            Wall(w, "Ext_S", -0.1f, 0, 24.1f, 0, y, Ext, Win(3f), Opening(9.5f), Win(11.7f), Win(18.5f));
            Wall(w, "Ext_W", 0, 0, 0, 24, y, Ext, Win(3.2f), Win(11.3f, 0.8f), Win(18.5f));
            Wall(w, "Ext_E", 24, 0, 24, 14, y, Ext, Win(11.3f));
            Wall(w, "Ext_N_Main", 10, 14, 24.1f, 14, y, Ext, Win(14f), Win(18.3f));
            Wall(w, "Ext_E_Wing", 10, 14, 10, 24, y, Ext, Win(17.5f));
            Wall(w, "Ext_N_Wing", -0.1f, 24, 10.1f, 24, y, Ext, Win(7f));

            Wall(w, "Front_Corridor", 0, 6.4f, 13, 6.4f, y, Plaster2, Opening(3f), Opening(9.5f));
            Wall(w, "Music_Corridor", 15, 6.4f, 22, 6.4f, y, Plaster2, Opening(18.5f));
            Wall(w, "Grandma_Sitting", 6, 0, 6, 6.4f, y, Wallpaper);
            Wall(w, "Sitting_Stairwell", 13, 0, 13, 6.4f, y, Plaster2);
            Wall(w, "Stairwell_Music", 15, 0, 15, 6.4f, y, Plaster2);
            Wall(w, "Shaft_W", 22, 0, 22, 9.2f, y, Plaster2, Opening(0.9f, 1.1f));
            Wall(w, "Corridor_North", 0, 9.2f, 22, 9.2f, y, Plaster2, Opening(2f, 1.0f), Opening(5f, 1.0f), Opening(7f, 1.8f, DoorH), Opening(10f), Opening(14f), Opening(18.3f), Opening(21.2f, 1.1f));
            Wall(w, "North_Shaft", 22, 9.2f, 24, 9.2f, y, Plaster2);
            foreach (var x in new[] { 4f, 6f, 8f, 12f, 16f, 20.5f })
                Wall(w, $"North_Div_{x}", x, 9.2f, x, 14, y, Plaster2);
            Wall(w, "Wing_Front", -0.1f, 14, 10, 14, y, Plaster2, Opening(7f));
            Wall(w, "Master_Back", 0, 21, 10, 21, y, Plaster2, Opening(2f, 1.0f), Opening(7f));
            Wall(w, "MasterBath_WalkIn", 4, 21, 4, 24, y, Plaster2);

            var d = Child(p, "Doors");
            MakeDoor(d, "Door_Grandma", new Vector3(3f, y, 6.4f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_Sitting", new Vector3(9.5f, y, 6.4f), true, DoorW, DoorH, DoorMat);
            var music = MakeDoor(d, "Door_Music", new Vector3(18.5f, y, 6.4f), true, DoorW, DoorH, DoorMat);
            music.doorName = "music room door";
            music.isLocked = true;
            music.boltedFromInside = true;
            music.insideDirection = Vector3.back;
            music.lockedMessage = "It won't open. It feels bolted from the inside.";
            MakeDoor(d, "Door_SecretPanel", new Vector3(22f, y, 0.9f), false, 1.1f, DoorH, Plaster2).doorName = "panel";
            MakeDoor(d, "Door_Balcony", new Vector3(9.5f, y, 0f), true, DoorW, DoorH, Mat("Door_Balcony", new Color(0.3f, 0.25f, 0.2f))).doorName = "balcony door";
            MakeDoor(d, "Door_Bath", new Vector3(2f, y, 9.2f), true, 1.0f, DoorH, DoorMat).doorName = "bathroom door";
            MakeDoor(d, "Door_Linen", new Vector3(5f, y, 9.2f), true, 1.0f, DoorH, DoorMat).doorName = "closet door";
            MakeDoor(d, "Door_Guest", new Vector3(10f, y, 9.2f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_BoxRoom", new Vector3(14f, y, 9.2f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_Child", new Vector3(18.3f, y, 9.2f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_Storeroom", new Vector3(21.2f, y, 9.2f), true, 1.1f, DoorH, DoorMat);
            MakeDoor(d, "Door_Master", new Vector3(7f, y, 14f), true, DoorW, DoorH, DoorMat);
            MakeDoor(d, "Door_MasterBath", new Vector3(2f, y, 21f), true, 1.0f, DoorH, DoorMat).doorName = "bathroom door";
            MakeDoor(d, "Door_WalkIn", new Vector3(7f, y, 21f), true, DoorW, DoorH, DoorMat);

            var pr = Child(p, "Props");
            DropHole(pr, "DropHole_Grandma", new Vector3(4.2f, y, 4.6f), 1.1f);
            DropHole(pr, "DropHole_Storeroom", new Vector3(22.55f, y, 12.45f), 1.1f);
            Box(pr, "Rail_Stairwell_S", new Vector3(14f, y + 0.5f, 1.45f), new Vector3(2f, 1f, 0.08f), RailMat);

            // Grandma's room
            Bed(pr, "Hide_GrandmaBed", new Vector3(1.6f, y, 3.4f), new Vector3(1.4f, 0.6f, 2.2f));
            Wardrobe(pr, "Hide_GrandmaWardrobe", new Vector3(4.6f, y, 0.5f), 0f, "Hide in the wardrobe");
            // Sitting room (balcony)
            // His armchair: the chaser naps here (sleep cycle). Big, because he is.
            var chairMat = Mat("Prop_Fabric_Worn", new Color(0.22f, 0.17f, 0.15f));
            Box(pr, "Chaser_Armchair_Seat", new Vector3(8f, y + 0.3f, 4.6f), new Vector3(1.5f, 0.6f, 1.3f), chairMat);
            Box(pr, "Chaser_Armchair_Back", new Vector3(8f, y + 0.95f, 5.15f), new Vector3(1.5f, 1.3f, 0.25f), chairMat, false);
            Box(pr, "Chaser_Armchair_ArmL", new Vector3(7.33f, y + 0.75f, 4.6f), new Vector3(0.18f, 0.4f, 1.3f), chairMat, false);
            Box(pr, "Chaser_Armchair_ArmR", new Vector3(8.67f, y + 0.75f, 4.6f), new Vector3(0.18f, 0.4f, 1.3f), chairMat, false);
            Marker(pr, "Chaser_SleepSpot", new Vector3(8f, y + 0.05f, 4.4f), 180f);
            // Music room: piano (puzzle 4)
            Box(pr, "PuzzleSpot_Piano", new Vector3(20.2f, y + 0.65f, 0.55f), new Vector3(1.6f, 1.3f, 0.7f), Mat("Prop_Piano", new Color(0.08f, 0.06f, 0.05f)));
            // Bathroom, linen closet, guest room, box room (attic ladder), child's room (drawings), storeroom
            Box(pr, "Bath_Tub", new Vector3(1f, y + 0.3f, 12f), new Vector3(1.6f, 0.6f, 3f), Mat("Prop_Porcelain", new Color(0.75f, 0.75f, 0.72f)));
            Wardrobe(pr, "Hide_LinenCloset", new Vector3(5f, y, 13.45f), 180f, "Hide in the linen closet");
            Bed(pr, "Hide_GuestBed", new Vector3(9.4f, y, 12.4f), new Vector3(1.4f, 0.6f, 2.0f));
            // attic ladder: in the far corner of the box room, clear of the door's swing
            var ladder = Box(pr, "AtticLadder", new Vector3(15.1f, y + 1.9f, 11.4f), new Vector3(0.8f, 3.8f, 0.12f), RailMat);
            ladder.GetComponent<Renderer>().enabled = false;
            foreach (var lx in new[] { -0.34f, 0.34f })
                Deco(ladder.transform.parent, "Ladder_Rail", PrimitiveType.Cube, new Vector3(15.1f + lx, y + 1.9f, 11.4f), new Vector3(0.07f, 3.8f, 0.07f), PropWood);
            for (float ry = 0.3f; ry < RoomH - 0.1f; ry += 0.32f)
                Deco(ladder.transform.parent, "Ladder_Rung", PrimitiveType.Cylinder, new Vector3(15.1f, y + ry, 11.4f), new Vector3(0.045f, 0.34f, 0.045f), PropWood, new Vector3(0f, 0f, 90f));
            Box(pr, "AtticHatch", new Vector3(15.1f, y + RoomH - 0.02f, 11.4f), new Vector3(1.2f, 0.05f, 1.0f), Mat("Black", Color.black));
            atticBottom = Marker(pr, "AtticLadder_Bottom", new Vector3(15.1f, y + 0.05f, 10.5f), 0f);
            atticLadderUp = ladder;
            Bed(pr, "Hide_ChildBed", new Vector3(17f, y, 11.8f), new Vector3(1.2f, 0.6f, 2.0f));
            var paper = Mat("Prop_Paper", new Color(0.8f, 0.78f, 0.7f));
            for (int i = 0; i < 4; i++)
                Box(pr, $"PuzzleSpot_Drawing_{i + 1}", new Vector3(20.35f, y + 1.5f, 9.9f + i * 1.0f), new Vector3(0.03f, 0.5f, 0.6f), paper);
            Wardrobe(pr, "Hide_Storeroom", new Vector3(22.3f, y, 13.45f), 180f, "Hide in the cupboard");
            // Master bedroom: bed, safe + photo frames (puzzle 5), lift, walk-in wardrobe
            Bed(pr, "Hide_MasterBed", new Vector3(5f, y, 17.6f), new Vector3(2.2f, 0.7f, 2.4f));
            Box(pr, "PuzzleSpot_Safe", new Vector3(9.5f, y + 0.5f, 20f), new Vector3(0.7f, 1.0f, 0.8f), Metal);
            for (int i = 0; i < 3; i++)
                Box(pr, $"PuzzleSpot_PhotoFrame_{i + 1}", new Vector3(1.6f + i * 1.6f, y + 1.8f, 14.15f), new Vector3(0.6f, 0.5f, 0.06f), Frame);
            KitchenLift(pr, new Vector3(0.45f, y, 15.6f), "upper");
            Wardrobe(pr, "Hide_WalkIn", new Vector3(9.2f, y, 23.45f), 180f, "Hide among the coats");
            Box(pr, "MasterBath_Tub", new Vector3(1f, y + 0.3f, 22.5f), new Vector3(1.6f, 0.6f, 2.6f), Mat("Prop_Porcelain", new Color(0.75f, 0.75f, 0.72f)));

            CreakyBoards(Child(p, "CreakyBoards"), y,
                (new Vector3(5f, 0, 7.8f), 0f), (new Vector3(16.5f, 0, 7.8f), 0f), (new Vector3(7f, 0, 11.5f), 90f), (new Vector3(5f, 0, 16f), 0f));

            var l = Child(p, "Lights");
            RoomLight(l, "Light_Grandma", new Vector3(3f, y + 3.4f, 3.2f), 0.5f, 6f);
            RoomLight(l, "Light_Sitting", new Vector3(9.5f, y + 3.4f, 3.2f), 0.6f, 7f);
            RoomLight(l, "Light_Music", new Vector3(18.5f, y + 3.4f, 3.2f), 0.7f, 7f);
            RoomLight(l, "Light_Corridor_W", new Vector3(4f, y + 3.4f, 7.8f), 0.45f, 6f);
            RoomLight(l, "Light_Corridor_E", new Vector3(15f, y + 3.4f, 7.8f), 0.45f, 6f);
            RoomLight(l, "Light_Bath", new Vector3(2f, y + 3.4f, 11.6f), 0.4f, 5f);
            RoomLight(l, "Light_Guest", new Vector3(10f, y + 3.4f, 11.6f), 0.45f, 5f);
            RoomLight(l, "Light_BoxRoom", new Vector3(14f, y + 3.4f, 11.6f), 0.35f, 5f);
            RoomLight(l, "Light_Child", new Vector3(18.3f, y + 3.4f, 11.6f), 0.5f, 5f);
            RoomLight(l, "Light_Master", new Vector3(5f, y + 3.4f, 17.5f), 0.7f, 8f);
            RoomLight(l, "Light_WalkIn", new Vector3(7f, y + 3.4f, 22.5f), 0.35f, 5f);

            var z = Child(p, "RoomZones");
            Zone(z, "Grandma's room", 0, 6, 0, 6.4f, y); Zone(z, "Sitting room", 6, 13, 0, 6.4f, y); Zone(z, "Stairwell", 13, 15, 0, 6.4f, y);
            Zone(z, "Music room", 15, 22, 0, 6.4f, y); Zone(z, "Upstairs corridor", 0, 22, 6.4f, 9.2f, y);
            Zone(z, "Bathroom", 0, 4, 9.2f, 14, y); Zone(z, "Linen closet", 4, 6, 9.2f, 14, y); Zone(z, "Wing hall", 6, 8, 9.2f, 14, y);
            Zone(z, "Guest room", 8, 12, 9.2f, 14, y); Zone(z, "Box room", 12, 16, 9.2f, 14, y); Zone(z, "Child's room", 16, 20.5f, 9.2f, 14, y);
            Zone(z, "Storeroom", 20.5f, 24, 9.2f, 14, y); Zone(z, "Master bedroom", 0, 10, 14, 21, y);
            Zone(z, "Master bathroom", 0, 4, 21, 24, y); Zone(z, "Walk-in wardrobe", 4, 10, 21, 24, y);
        }

        static Transform atticBottom;
        static GameObject atticLadderUp;

        // ================================================================ ROOF + ATTIC
        static void BuildRoofAndAttic(Transform p)
        {
            float y = A;
            var boards = Mat("Floor_AtticBoards", new Color(0.28f, 0.22f, 0.16f));
            var roof = Mat("Roof_Tiles", new Color(0.18f, 0.12f, 0.11f));
            Floor(p, "Ceiling_Main", -0.1f, 24.1f, -0.1f, 14.1f, y, boards);
            Floor(p, "Ceiling_Wing", -0.1f, 10.1f, 14.1f, 24.1f, y, boards);

            // Main gable roof: ridge along X at z = 7, 4.2 m high, 0.6 m overhang
            float ridgeY = y + 4.2f, eaveY = y - 0.15f;
            RoofSlope(p, "Roof_Main_S", new Vector3(12f, eaveY, -0.7f), new Vector3(12f, ridgeY, 7f), 25.4f, Vector3.right, roof);
            RoofSlope(p, "Roof_Main_N", new Vector3(12f, eaveY, 14.7f), new Vector3(12f, ridgeY, 7f), 25.4f, Vector3.right, roof);
            Gable(p, "Gable_Main_W", new Vector3(0f, y, 0f), new Vector3(0f, y, 14f), new Vector3(0f, y + 4.1f, 7f), Vector3.right, Ext);
            Gable(p, "Gable_Main_E", new Vector3(24f, y, 0f), new Vector3(24f, y, 14f), new Vector3(24f, y + 4.1f, 7f), Vector3.right, Ext);
            // Wing roof: ridge along Z at x = 5, 3.2 m high
            float wRidge = y + 3.2f;
            RoofSlope(p, "Roof_Wing_W", new Vector3(-0.7f, eaveY, 19f), new Vector3(5f, wRidge, 19f), 11.2f, Vector3.forward, roof);
            RoofSlope(p, "Roof_Wing_E", new Vector3(10.7f, eaveY, 19f), new Vector3(5f, wRidge, 19f), 11.2f, Vector3.forward, roof);
            Gable(p, "Gable_Wing_N", new Vector3(0f, y, 24f), new Vector3(10f, y, 24f), new Vector3(5f, y + 3.1f, 24f), Vector3.forward, Ext);
            Box(p, "Chimney", new Vector3(7.4f, y + 3.5f, 9.8f), new Vector3(0.9f, 3.4f, 0.9f), Stone);

            // Attic contents (main roof space)
            var pr = Child(p, "AtticProps");
            Box(pr, "PuzzleSpot_RelicPedestal", new Vector3(20f, y + 0.5f, 7f), new Vector3(0.8f, 1f, 0.8f), Mat("Prop_Stone", new Color(0.4f, 0.4f, 0.42f)));
            Box(pr, "Attic_Crates_1", new Vector3(4f, y + 0.5f, 5f), new Vector3(1.4f, 1f, 1f), PropWood);
            Box(pr, "Attic_Crates_2", new Vector3(6f, y + 0.4f, 9.5f), new Vector3(1f, 0.8f, 1f), PropWood);
            Box(pr, "Attic_Trunk", new Vector3(11f, y + 0.35f, 4.5f), new Vector3(1.4f, 0.7f, 0.8f), PropWood);
            var top = Marker(pr, "AtticLadder_Top", new Vector3(15.1f, y + 0.05f, 10.0f), 0f);
            var hatch = Box(pr, "AtticHatch_Top", new Vector3(15.1f, y + 0.03f, 11.4f), new Vector3(1.2f, 0.06f, 1.0f), PropWood);
            foreach (var lx in new[] { -0.34f, 0.34f })
                Deco(pr, "LadderTop_Rail", PrimitiveType.Cube, new Vector3(15.1f + lx, y + 0.5f, 11.9f), new Vector3(0.07f, 1f, 0.07f), PropWood);
            // Knee walls close the gap between the attic floor and the roof edge
            Box(pr, "KneeWall_S", new Vector3(12f, y + 0.4f, 0.05f), new Vector3(24.2f, 0.8f, 0.2f), boards);
            Box(pr, "KneeWall_N", new Vector3(12f, y + 0.4f, 13.95f), new Vector3(24.2f, 0.8f, 0.2f), boards);
            hatch.GetComponent<BoxCollider>().size = new Vector3(1f, 15f, 1f);
            AddShortcut(hatch, "Climb down the ladder", atticBottom, "", "");
            AddShortcut(atticLadderUp, "Climb up to the attic", top, "", "");

            var l = Child(p, "Lights");
            RoomLight(l, "Light_Attic_W", new Vector3(7f, y + 2.6f, 7f), 0.35f, 7f);
            RoomLight(l, "Light_Attic_E", new Vector3(17f, y + 2.6f, 7f), 0.35f, 7f);
            Zone(Child(p, "RoomZones"), "Attic", 0, 24, 0, 14, y, 4.2f);
        }

        // ================================================================ PORCH + BALCONY
        static void BuildPorch(Transform p)
        {
            var deck = Mat("Porch_Deck", new Color(0.3f, 0.24f, 0.18f));
            Floor(p, "Porch_Floor", 6f, 18f, -3f, 0f, G + 0.12f, deck);
            Box(p, "Porch_Step", new Vector3(12f, G + 0.03f, -3.35f), new Vector3(3f, 0.06f, 0.7f), deck);
            foreach (var x in new[] { 6.15f, 10.3f, 13.7f, 17.85f })
                Box(p, "Porch_Post", new Vector3(x, G + 1.9f, -2.85f), new Vector3(0.22f, 3.8f, 0.22f), PropWood);
            // Porch roof = balcony floor
            Floor(p, "Balcony_Floor", 6f, 18f, -3f, 0f, U, deck);
            Box(p, "Balcony_Rail_S", new Vector3(11.4f, U + 0.55f, -2.95f), new Vector3(10.8f, 1.1f, 0.08f), RailMat);
            Box(p, "Balcony_Rail_W", new Vector3(6.05f, U + 0.55f, -1.5f), new Vector3(0.08f, 1.1f, 3f), RailMat);
            // the east end of the balcony is broken: the rail is gone, so you can jump down into the garden (the chaser can't follow)
            Box(p, "Balcony_Rail_E_Stub", new Vector3(17.95f, U + 0.55f, -0.3f), new Vector3(0.08f, 1.1f, 0.6f), RailMat);
            Box(p, "Balcony_Rail_S_Stub", new Vector3(17.05f, U + 0.3f, -2.95f), new Vector3(0.5f, 0.6f, 0.08f), RailMat);
            Box(p, "Balcony_Rail_Broken", new Vector3(18.3f, U - 0.45f, -1.7f), new Vector3(0.08f, 1.1f, 1.5f), RailMat, false).transform.rotation = Quaternion.Euler(18f, 0f, 38f);
            Box(p, "Balcony_Plank_Hanging", new Vector3(18.15f, U - 0.25f, -2.4f), new Vector3(0.9f, 0.05f, 0.16f), deck, false).transform.rotation = Quaternion.Euler(0f, 15f, -55f);
            Box(p, "Balcony_Debris_1", new Vector3(19.1f, G + 0.04f, -1.5f), new Vector3(1.3f, 0.05f, 0.14f), deck, false).transform.rotation = Quaternion.Euler(0f, 32f, 0f);
            Box(p, "Balcony_Debris_2", new Vector3(18.8f, G + 0.05f, -2.4f), new Vector3(0.08f, 0.9f, 0.08f), RailMat, false).transform.rotation = Quaternion.Euler(80f, 60f, 0f);
            Box(p, "Balcony_Debris_3", new Vector3(19.4f, G + 0.03f, -0.8f), new Vector3(0.7f, 0.04f, 0.15f), deck, false).transform.rotation = Quaternion.Euler(0f, -20f, 0f);
            var lamp = RoomLight(p, "Light_Porch", new Vector3(12f, G + 3.3f, -1.5f), 0.6f, 7f);
            lamp.color = new Color(1f, 0.75f, 0.5f);
            Zone(p, "Porch", 6, 18, -3, 0, G, 3.8f);
            Zone(p, "Balcony", 6, 18, -3, 0, U, 2.5f);
        }

        // ================================================================ BASEMENT
        static void BuildBasement(Transform p)
        {
            // Dry loop before draining: Storage -> Boiler room -> Coal room -> Laundry -> Storage, plus the Wine cellar under the kitchen wing.
            // Flooded until the valves are set: Cellar, Shrine, Well tunnel.
            float y = B;
            var f = Child(p, "Floors");
            Floor(f, "Floor_Boiler", 13, 24, 0, 8, y, Concrete);
            Floor(f, "Floor_Storage", 13, 24, 8, 14, y, Concrete);
            Floor(f, "Floor_Coal", 8, 13, 0, 6, y, Mat("Floor_Coal", new Color(0.18f, 0.18f, 0.19f)));
            Floor(f, "Floor_Laundry", 8, 13, 6, 14, y, Tiles);
            Floor(f, "Floor_Wine", 0, 10, 14, 24, y, Mat("Floor_Brick", new Color(0.33f, 0.22f, 0.18f)));
            Floor(f, "Floor_Cellar", 0, 8, 3, 14, y, Concrete);
            Floor(f, "Floor_Shrine", 0, 8, 0, 3, y, Mat("Floor_ShrineStone", new Color(0.25f, 0.24f, 0.26f)));
            Floor(f, "Floor_Tunnel", -9, 0, 11, 13, y, Concrete);

            var w = Child(p, "Walls");
            Wall(w, "Ext_S", -0.1f, 0, 24.1f, 0, y, Stone);
            Wall(w, "Ext_N_Main", 10, 14, 24.1f, 14, y, Stone);
            Wall(w, "Ext_E", 24, 0, 24, 14, y, Stone);
            Wall(w, "Ext_W", 0, 0, 0, 24, y, Stone, Opening(12f, 1.8f, 2.4f));
            Wall(w, "Ext_E_Wing", 10, 14, 10, 24, y, Stone);
            Wall(w, "Ext_N_Wing", -0.1f, 24, 10.1f, 24, y, Stone);
            Wall(w, "X13", 13, 0, 13, 14, y, Stone, Opening(3f), Opening(11f));
            Wall(w, "Boiler_Storage", 13, 8, 24, 8, y, Stone, Opening(18.5f));
            Wall(w, "X8", 8, 0, 8, 14, y, Stone, Opening(9f));
            Wall(w, "Coal_Laundry", 8, 6, 13, 6, y, Stone, Opening(10.5f));
            Wall(w, "Z14_Wing", -0.1f, 14, 10, 14, y, Stone, Opening(9f, 1.2f));
            Wall(w, "Shrine_Cellar", 0, 3, 8, 3, y, Stone, Opening(4f));
            Wall(w, "Tunnel_S", -9.1f, 11, 0, 11, y, Stone, 2.6f);
            Wall(w, "Tunnel_N", -9.1f, 13, 0, 13, y, Stone, 2.6f);
            Wall(w, "Tunnel_W", -9, 11, -9, 13, y, Stone, 2.6f);
            Box(p, "Tunnel_Ceiling", new Vector3(-4.5f, y + 2.6f + Slab / 2f, 12f), new Vector3(9.2f, Slab, 2.4f), Stone);

            var d = Child(p, "Doors");
            var old = Mat("Door_OldWood", new Color(0.22f, 0.16f, 0.11f));
            MakeDoor(d, "Door_Boiler_Storage", new Vector3(18.5f, y, 8f), true, DoorW, DoorH, old);
            MakeDoor(d, "Door_Boiler_Coal", new Vector3(13f, y, 3f), false, DoorW, DoorH, old);
            MakeDoor(d, "Door_Storage_Laundry", new Vector3(13f, y, 11f), false, DoorW, DoorH, old);
            MakeDoor(d, "Door_Coal_Laundry", new Vector3(10.5f, y, 6f), true, DoorW, DoorH, old);
            MakeDoor(d, "Door_Laundry_Wine", new Vector3(9f, y, 14f), true, 1.2f, DoorH, old).doorName = "wine cellar door";
            MakeDoor(d, "Door_Laundry_Cellar", new Vector3(8f, y, 9f), false, DoorW, DoorH, old).doorName = "cellar door";
            MakeDoor(d, "Door_Shrine", new Vector3(4f, y, 3f), true, DoorW, DoorH, old).doorName = "shrine door";

            var pr = Child(p, "Props");
            var water = Box(pr, "CellarWater", new Vector3(4f, y + 0.6f, 7f), new Vector3(7.8f, 1.2f, 13.8f), Mat("Water", new Color(0.05f, 0.09f, 0.1f)), false);
            water.isStatic = false;
            var flood = water.AddComponent<HH.CellarFlood>();
            flood.drainedY = y - 0.65f;
            var b1 = Blocker(pr, "FloodBlocker_Laundry", new Vector3(7.4f, y + 1.5f, 9f), new Vector3(0.3f, 3f, 1.6f), "The cellar is flooded. The water is far too deep.");
            var b2 = Blocker(pr, "FloodBlocker_Tunnel", new Vector3(-0.5f, y + 1.3f, 12f), new Vector3(0.3f, 2.6f, 2f), "The cellar is flooded. The water is far too deep.");
            flood.blockers = new[] { b1, b2 };

            var barrel = Mat("Prop_Barrel", new Color(0.3f, 0.21f, 0.13f));
            var coal = Mat("Prop_Coal", new Color(0.08f, 0.08f, 0.09f));
            // Storage: fuse box (puzzle 1), shelves, cabinet hiding spot
            Box(pr, "PuzzleSpot_FuseBox", new Vector3(23.85f, y + 1.6f, 10.5f), new Vector3(0.2f, 0.9f, 0.7f), Metal);
            Box(pr, "Storage_Shelf_S", new Vector3(15f, y + 1.1f, 8.45f), new Vector3(3f, 2.2f, 0.6f), PropWood);
            Box(pr, "Storage_Crates", new Vector3(21.5f, y + 0.5f, 9.3f), new Vector3(1.4f, 1f, 1.2f), PropWood);
            Wardrobe(pr, "Hide_StorageCabinet", new Vector3(23.45f, y, 13f), 270f, "Hide in the cabinet");
            // Boiler room: boiler + valves (puzzle 8), pipes as obstacles
            Box(pr, "PuzzleSpot_Boiler", new Vector3(21f, y + 1.4f, 4f), new Vector3(2.4f, 2.8f, 2.4f), Metal);
            for (int i = 0; i < 3; i++)
                Box(pr, $"PuzzleSpot_Valve_{i + 1}", new Vector3(16f + i * 1.2f, y + 1.3f, 0.25f), new Vector3(0.4f, 0.4f, 0.15f), Mat("Prop_Valve", new Color(0.5f, 0.15f, 0.1f)));
            Box(pr, "Boiler_Pipe_A", new Vector3(17f, y + 1.6f, 5.5f), new Vector3(0.3f, 3.2f, 0.3f), Metal);
            Box(pr, "Boiler_Tank", new Vector3(15f, y + 0.8f, 6.2f), new Vector3(1.2f, 1.6f, 1.2f), Metal);
            // Coal room: coal heap + barrels to weave around
            Box(pr, "Coal_Heap", new Vector3(9.6f, y + 0.4f, 1.4f), new Vector3(2.8f, 0.8f, 2.2f), coal);
            foreach (var bp in new[] { new Vector3(12f, 0, 1f), new Vector3(11.2f, 0, 4.4f), new Vector3(9f, 0, 4.6f) })
                Cylinder(pr, "Barrel", new Vector3(bp.x, y + 0.5f, bp.z), new Vector3(0.7f, 0.5f, 0.7f), barrel);
            // Laundry: tubs and a hanging-sheet rack in the middle
            Box(pr, "Laundry_Tubs", new Vector3(12.4f, y + 0.45f, 12.6f), new Vector3(1f, 0.9f, 2f), Mat("Prop_Porcelain", new Color(0.75f, 0.75f, 0.72f)));
            Box(pr, "Laundry_Rack", new Vector3(10.5f, y + 1.0f, 9.8f), new Vector3(0.1f, 2f, 2.6f), PropWood);
            Box(pr, "Laundry_Table", new Vector3(9f, y + 0.45f, 7f), new Vector3(1.4f, 0.9f, 0.8f), PropWood);
            // Wine cellar: rows of racks (aisles to circle the crawler) + old cupboard hiding spot
            foreach (var rz in new[] { 16.6f, 19.0f, 21.4f })
                Box(pr, "WineRack", new Vector3(4.6f, y + 1.1f, rz), new Vector3(5.6f, 2.2f, 0.6f), PropWood);
            Cylinder(pr, "Barrel", new Vector3(8.8f, y + 0.5f, 17.8f), new Vector3(0.8f, 0.5f, 0.8f), barrel);
            Cylinder(pr, "Barrel", new Vector3(8.8f, y + 0.5f, 20.2f), new Vector3(0.8f, 0.5f, 0.8f), barrel);
            Wardrobe(pr, "Hide_WineCupboard", new Vector3(1f, y, 23.45f), 180f, "Hide in the old cupboard");
            // Cellar + shrine (after draining)
            Box(pr, "Cellar_Crates", new Vector3(6.8f, y + 0.5f, 12.8f), new Vector3(1.6f, 1f, 1.2f), PropWood);
            Box(pr, "PuzzleSpot_ShrineAltar", new Vector3(4f, y + 0.6f, 0.6f), new Vector3(2.2f, 1.2f, 0.8f), Mat("Prop_Stone", new Color(0.4f, 0.4f, 0.42f)));
            wellBottomLadder = Box(pr, "WellLadder_Bottom", new Vector3(-8.85f, y + 1.3f, 12f), new Vector3(0.12f, 2.6f, 0.8f), RailMat);
            wellBottomLadder.GetComponent<Renderer>().enabled = false;
            foreach (var lz in new[] { -0.34f, 0.34f })
                Deco(pr, "WellLadder_Rail", PrimitiveType.Cube, new Vector3(-8.85f, y + 1.3f, 12f + lz), new Vector3(0.07f, 2.6f, 0.07f), PropWood);
            for (float ry = 0.3f; ry < 2.6f; ry += 0.32f)
                Deco(pr, "WellLadder_Rung", PrimitiveType.Cylinder, new Vector3(-8.85f, y + ry, 12f), new Vector3(0.045f, 0.34f, 0.045f), PropWood, new Vector3(90f, 0f, 0f));
            wellBottomSpot = Marker(pr, "WellLadder_BottomSpot", new Vector3(-8f, y + 0.05f, 12f), 90f);

            var l = Child(p, "Lights");
            RoomLight(l, "Light_Storage", new Vector3(18.5f, y + 3.3f, 11f), 0.5f);
            RoomLight(l, "Light_Boiler", new Vector3(18.5f, y + 3.3f, 4f), 0.5f);
            RoomLight(l, "Light_Coal", new Vector3(10.5f, y + 3.3f, 3f), 0.3f, 6f);
            RoomLight(l, "Light_Laundry", new Vector3(10.5f, y + 3.3f, 10f), 0.4f, 6f);
            RoomLight(l, "Light_Wine", new Vector3(5f, y + 3.3f, 19f), 0.4f, 8f);
            RoomLight(l, "Light_Cellar", new Vector3(4f, y + 3.3f, 8.5f), 0.35f);
            var candle = RoomLight(l, "Candles_Shrine", new Vector3(4f, y + 1.6f, 1.2f), 0.5f, 5f, false);
            candle.color = new Color(1f, 0.55f, 0.25f);

            var z = Child(p, "RoomZones");
            Zone(z, "Boiler room", 13, 24, 0, 8, y); Zone(z, "Storage", 13, 24, 8, 14, y);
            Zone(z, "Coal room", 8, 13, 0, 6, y); Zone(z, "Laundry", 8, 13, 6, 14, y); Zone(z, "Wine cellar", 0, 10, 14, 24, y);
            Zone(z, "Cellar", 0, 8, 3, 14, y); Zone(z, "Shrine", 0, 8, 0, 3, y); Zone(z, "Well tunnel", -9, 0, 11, 13, y, 2.6f);
        }

        static void Cylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (scale.y < 0.5f * Mathf.Max(scale.x, scale.z))
            {
                // squat cylinder: its capsule collider would be a sphere sticking out far above it
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh; mc.convex = true;
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static GameObject wellBottomLadder;
        static Transform wellBottomSpot;

        // ================================================================ OUTSIDE
        static void BuildOutside(Transform p)
        {
            var grass = Mat("Ground_Grass", new Color(0.12f, 0.15f, 0.10f));
            Floor(p, "Ground", -40f, 66f, -40f, 70f, G - 0.01f, grass, new Rect(-0.1f, -0.1f, 24.2f, 14.2f), new Rect(-0.1f, 14f, 10.2f, 10.1f));
            var path = Mat("Path_Stone", new Color(0.3f, 0.3f, 0.3f));
            Box(p, "Front_Path", new Vector3(12f, G + 0.01f, -10.8f), new Vector3(2.2f, 0.04f, 14.4f), path);
            Box(p, "Back_Path", new Vector3(16f, G + 0.01f, 22.2f), new Vector3(12f, 0.04f, 1.6f), path);

            BoundaryWallAndGate(Child(p, "BoundaryWall"));

            // Greenhouse (north-east)
            var gh = Child(p, "Greenhouse");
            var glass = Mat("Greenhouse_Frame", new Color(0.35f, 0.45f, 0.40f));
            float gx0 = 26f, gx1 = 36f, gz0 = 24f, gz1 = 32f;
            Floor(gh, "Floor_Greenhouse", gx0, gx1, gz0, gz1, G + 0.02f, Mat("Floor_Gravel", new Color(0.3f, 0.29f, 0.27f)));
            Wall(gh, "GH_S", gx0 - 0.1f, gz0, gx1 + 0.1f, gz0, G, glass, 3f, Opening(31f));
            Wall(gh, "GH_N", gx0 - 0.1f, gz1, gx1 + 0.1f, gz1, G, glass, 3f);
            Wall(gh, "GH_W", gx0, gz0, gx0, gz1, G, glass, 3f);
            Wall(gh, "GH_E", gx1, gz0, gx1, gz1, G, glass, 3f);
            Box(gh, "GH_Roof", new Vector3((gx0 + gx1) / 2f, G + 3.1f, (gz0 + gz1) / 2f), new Vector3(gx1 - gx0 + 0.4f, 0.1f, gz1 - gz0 + 0.4f), glass);
            MakeDoor(gh, "Door_Greenhouse", new Vector3(31f, G, gz0), true, DoorW, DoorH, DoorMat).doorName = "greenhouse door";
            var planter = Mat("Prop_Planter", new Color(0.25f, 0.18f, 0.12f));
            for (int i = 0; i < 6; i++)
            {
                float px = gx0 + 1.5f + (i % 3) * 3.5f, pz = i < 3 ? gz0 + 2.2f : gz1 - 1.3f;
                Box(gh, $"PuzzleSpot_Planter_{i + 1}", new Vector3(px, G + 0.4f, pz), new Vector3(1.4f, 0.8f, 0.9f), planter);
            }
            RoomLight(gh, "Light_Greenhouse", new Vector3(31f, G + 2.7f, 28f), 0.35f);
            Zone(gh, "Greenhouse", gx0, gx1, gz0, gz1, G, 3f);

            // Tool shed (north-west), padlocked
            var sh = Child(p, "ToolShed");
            var shedMat = Mat("Shed_Planks", new Color(0.26f, 0.2f, 0.15f));
            float sx0 = -10f, sx1 = -5f, sz0 = -11f, sz1 = -6f;   // front-left of the house, door facing the gate
            Floor(sh, "Floor_Shed", sx0, sx1, sz0, sz1, G + 0.02f, shedMat);
            Wall(sh, "Shed_S", sx0 - 0.1f, sz0, sx1 + 0.1f, sz0, G, shedMat, 2.8f, Opening(-7.5f, DoorW, 2.4f));
            Wall(sh, "Shed_N", sx0 - 0.1f, sz1, sx1 + 0.1f, sz1, G, shedMat, 2.8f);
            Wall(sh, "Shed_W", sx0, sz0, sx0, sz1, G, shedMat, 2.8f);
            Wall(sh, "Shed_E", sx1, sz0, sx1, sz1, G, shedMat, 2.8f);
            Box(sh, "Shed_Roof", new Vector3((sx0 + sx1) / 2f, G + 2.9f, (sz0 + sz1) / 2f), new Vector3(5.6f, 0.15f, 5.6f), Mat("Roof_Tiles", new Color(0.18f, 0.12f, 0.11f)));
            var shedDoor = MakeDoor(sh, "Door_Shed", new Vector3(-7.5f, G, sz0), true, DoorW, 2.4f, shedMat);
            shedDoor.doorName = "shed door";
            shedDoor.isLocked = true;
            shedDoor.requiredFlag = HH.GameFlags.ShedUnlocked;
            shedDoor.lockedMessage = "A heavy padlock with four number wheels.";
            Box(sh, "Shed_Workbench", new Vector3(-7.5f, G + 0.45f, sz1 - 0.6f), new Vector3(3f, 0.9f, 0.8f), PropWood);
            Zone(sh, "Tool shed", sx0, sx1, sz0, sz1, G, 2.8f);

            // Old well (west of the house): ladder down to the tunnel and the cellar
            var wl = Child(p, "OldWell");
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Well_Ring";
            ring.transform.SetParent(wl, false);
            ring.transform.position = new Vector3(-8f, G + 0.5f, 12f);
            ring.transform.localScale = new Vector3(2.8f, 0.5f, 2.8f);
            ring.GetComponent<Renderer>().sharedMaterial = Mat("Well_Stone", new Color(0.35f, 0.35f, 0.36f));
            // a squat cylinder's capsule collider is a big sphere: use the ring's own shape instead
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            var rmc = ring.AddComponent<MeshCollider>(); rmc.sharedMesh = ring.GetComponent<MeshFilter>().sharedMesh; rmc.convex = true;
            var hole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hole.name = "Well_Darkness";
            Object.DestroyImmediate(hole.GetComponent<Collider>());
            hole.transform.SetParent(wl, false);
            hole.transform.position = new Vector3(-8f, G + 1.01f, 12f);
            hole.transform.localScale = new Vector3(2.3f, 0.01f, 2.3f);
            hole.GetComponent<Renderer>().sharedMaterial = Mat("Black", Color.black);
            Box(wl, "Well_Post_A", new Vector3(-8f, G + 1.5f, 10.45f), new Vector3(0.18f, 3f, 0.18f), PropWood);
            Box(wl, "Well_Post_B", new Vector3(-8f, G + 1.5f, 13.55f), new Vector3(0.18f, 3f, 0.18f), PropWood);
            Box(wl, "Well_Beam", new Vector3(-8f, G + 3f, 12f), new Vector3(0.18f, 0.18f, 3.4f), PropWood);
            Box(wl, "Well_RoofA", new Vector3(-8.45f, G + 3.35f, 12f), new Vector3(1.1f, 0.06f, 3.8f), Mat("Roof_Tiles", new Color(0.18f, 0.12f, 0.11f))).transform.rotation = Quaternion.Euler(0f, 0f, 30f);
            Box(wl, "Well_RoofB", new Vector3(-7.55f, G + 3.35f, 12f), new Vector3(1.1f, 0.06f, 3.8f), Mat("Roof_Tiles", new Color(0.18f, 0.12f, 0.11f))).transform.rotation = Quaternion.Euler(0f, 0f, -30f);
            Cylinder(wl, "Well_Bucket", new Vector3(-8f, G + 2.2f, 12f), new Vector3(0.3f, 0.18f, 0.3f), Mat("Prop_Barrel", new Color(0.3f, 0.21f, 0.13f)));
            var topSpot = Marker(wl, "Well_TopSpot", new Vector3(-5.9f, G + 0.05f, 12f), 270f);
            AddShortcut(ring, "Climb down into the well", wellBottomSpot, HH.GameFlags.CellarDrained, "Black water fills the well almost to the top. Not until the water is drained.");
            AddShortcut(wellBottomLadder, "Climb up the ladder", topSpot, "", "");

            GardenHut(p);
            OutsideDressing(p);
        }


        // ================================================================ boundary wall + exit gate
        const float WallX0 = -18f, WallX1 = 44f, WallZ0 = -18f, WallZ1 = 44f, BoundH = 3.2f;

        static void BoundaryWallAndGate(Transform p)
        {
            var stone = Mat("Boundary_Stone", new Color(0.27f, 0.27f, 0.28f));
            float t = 0.5f;
            Box(p, "Wall_N", new Vector3((WallX0 + WallX1) / 2f, BoundH / 2f, WallZ1), new Vector3(WallX1 - WallX0 + t, BoundH, t), stone);
            Box(p, "Wall_W", new Vector3(WallX0, BoundH / 2f, (WallZ0 + WallZ1) / 2f), new Vector3(t, BoundH, WallZ1 - WallZ0 + t), stone);
            Box(p, "Wall_E", new Vector3(WallX1, BoundH / 2f, (WallZ0 + WallZ1) / 2f), new Vector3(t, BoundH, WallZ1 - WallZ0 + t), stone);
            // South wall with the gate opening at x = 12 (end of the straight path)
            float g0 = 10.2f, g1 = 13.8f;
            Box(p, "Wall_S_W", new Vector3((WallX0 + g0) / 2f - 0.2f, BoundH / 2f, WallZ0), new Vector3(g0 - WallX0 + t - 0.4f, BoundH, t), stone);
            Box(p, "Wall_S_E", new Vector3((g1 + WallX1) / 2f + 0.2f, BoundH / 2f, WallZ0), new Vector3(WallX1 - g1 + t - 0.4f, BoundH, t), stone);
            Box(p, "Gate_Pillar_W", new Vector3(g0 - 0.4f, 1.9f, WallZ0), new Vector3(0.8f, 3.8f, 0.8f), stone);
            Box(p, "Gate_Pillar_E", new Vector3(g1 + 0.4f, 1.9f, WallZ0), new Vector3(0.8f, 3.8f, 0.8f), stone);
            Box(p, "Gate_Arch", new Vector3(12f, 3.95f, WallZ0), new Vector3(4.4f, 0.5f, 0.8f), stone);

            // The big double gate = the exit. Three locks: key lock, chain, card reader (puzzle 9, wired up on Day 4).
            var iron = Mat("Gate_Iron", new Color(0.09f, 0.09f, 0.1f));
            const string msg = "The estate gate. A heavy key lock, a thick chain with a padlock, and a card reader.";
            var left = MakeDoor(p, "Gate_Left", new Vector3(11.1f, G, WallZ0), true, 1.8f, 3.4f, iron);
            var right = MakeDoor(p, "Gate_Right", new Vector3(12.9f, G, WallZ0), true, 1.8f, 3.4f, iron);
            right.transform.SetPositionAndRotation(new Vector3(g1, G, WallZ0), Quaternion.Euler(0f, 180f, 0f));
            foreach (var leaf in new[] { left, right })
            {
                leaf.doorName = "estate gate";
                leaf.isLocked = true;
                leaf.requiredItemId = "gate_all_locks";
                leaf.lockedMessage = msg;
            }
            var locks = Child(p, "GateLocks");
            Box(locks, "Lock_KeyPlate", new Vector3(11.75f, 1.3f, WallZ0 + 0.06f), new Vector3(0.25f, 0.35f, 0.04f), Mat("Lock_Brass", new Color(0.55f, 0.45f, 0.2f)), false);
            Box(locks, "Lock_Chain", new Vector3(12f, 1.6f, WallZ0 + 0.08f), new Vector3(0.9f, 0.12f, 0.06f), Mat("Lock_Chain", new Color(0.3f, 0.3f, 0.32f)), false);
            Box(locks, "Lock_Padlock", new Vector3(12f, 1.48f, WallZ0 + 0.1f), new Vector3(0.14f, 0.18f, 0.06f), Mat("Lock_Brass", new Color(0.55f, 0.45f, 0.2f)), false);
            Box(locks, "Lock_CardReader", new Vector3(g1 + 0.4f, 1.4f, WallZ0 + 0.44f), new Vector3(0.22f, 0.32f, 0.08f), Mat("Lock_Reader", new Color(0.12f, 0.12f, 0.13f)), false);
            var led = Box(locks, "Lock_CardReader_Light", new Vector3(g1 + 0.4f, 1.52f, WallZ0 + 0.49f), new Vector3(0.05f, 0.05f, 0.02f), Mat("Lock_Red", new Color(0.6f, 0.05f, 0.05f)), false);
            led.GetComponent<Renderer>().sharedMaterial.EnableKeyword("_EMISSION");
            led.GetComponent<Renderer>().sharedMaterial.SetColor("_EmissionColor", new Color(1.5f, 0.1f, 0.1f));

            // Lamps along the straight path and at the gate (need power)
            RoomLight(p, "Light_GatePillar", new Vector3(12f, 3.3f, WallZ0 + 1.2f), 0.6f, 7f);
            foreach (var z in new[] { -7f, -13f })
            {
                Box(p, "PathLampPost", new Vector3(13.6f, 1.2f, z), new Vector3(0.12f, 2.4f, 0.12f), iron);
                RoomLight(p, "Light_PathLamp", new Vector3(13.6f, 2.5f, z), 0.45f, 6f);
            }
            Zone(p, "Estate gate", 9f, 15f, WallZ0, WallZ0 + 3f, G, 3.5f);
        }

        // ================================================================ broken floor you can drop through
        static void DropHole(Transform parent, string name, Vector3 center, float size)
        {
            var r = Child(parent, name);
            var broken = Mat("Floor_Broken", new Color(0.18f, 0.13f, 0.09f));
            float h = size / 2f;
            // splintered board ends around the edge (no colliders, so they don't block the drop)
            Box(r, "Splinter_N", center + new Vector3(0.1f, 0.02f, h + 0.05f), new Vector3(size * 0.8f, 0.04f, 0.12f), broken, false);
            Box(r, "Splinter_S", center + new Vector3(-0.1f, 0.02f, -h - 0.05f), new Vector3(size * 0.6f, 0.04f, 0.12f), broken, false);
            Box(r, "Splinter_E", center + new Vector3(h + 0.05f, 0.02f, 0f), new Vector3(0.12f, 0.04f, size * 0.7f), broken, false);
            Box(r, "Splinter_W", center + new Vector3(-h - 0.05f, 0.02f, 0.1f), new Vector3(0.12f, 0.04f, size * 0.5f), broken, false);
            var hang = Box(r, "HangingBoard", center + new Vector3(0.2f, -0.6f, h - 0.05f), new Vector3(0.15f, 1.1f, 0.03f), broken, false);
            hang.transform.rotation = Quaternion.Euler(12f, 0f, 8f);
        }

        // ================================================================ player + start items
        static void BuildPlayer(Vector3 pos, float yaw)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.layer = 2; // Ignore Raycast: interaction/footstep rays never hit the player's own body
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50f;

            var camRoot = new GameObject("CameraRoot");
            camRoot.tag = "MainCamera";
            camRoot.transform.SetParent(go.transform, false);
            camRoot.transform.localPosition = new Vector3(0, 1.62f, 0);
            var cam = camRoot.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 150f; cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.01f, 0.02f);
            camRoot.AddComponent<AudioListener>();

            var flGo = new GameObject("FlashlightSpot");
            flGo.transform.SetParent(camRoot.transform, false);
            flGo.transform.localPosition = new Vector3(0.25f, -0.2f, 0.1f);
            var spot = flGo.AddComponent<Light>();
            spot.type = LightType.Spot; spot.range = 18f; spot.spotAngle = 55f; spot.innerSpotAngle = 25f;
            spot.intensity = 3f; spot.color = new Color(1f, 0.95f, 0.85f); spot.shadows = LightShadows.Soft; spot.enabled = false;

            var hand = new GameObject("HandAnchor");
            hand.transform.SetParent(camRoot.transform, false);

            go.AddComponent<HH.PlayerController>().cameraRoot = camRoot.transform;
            go.AddComponent<HH.Inventory>();
            go.AddComponent<HH.Interactor>();
            go.AddComponent<HH.FootstepAudio>();
            go.AddComponent<HH.Flashlight>().spot = spot;
            go.AddComponent<HH.ItemHand>().anchor = hand.transform;
            go.AddComponent<HH.Journal>();
            go.AddComponent<HH.Weapon>();
        }

        static void BuildStartItems()
        {
            var items = new GameObject("Items").transform;

            // Game manager: days + catch sequence. Respawn on the kitchen floor.
            var gm = new GameObject("GameManager");
            var dm = gm.AddComponent<HH.DayManager>();
            dm.respawn = Marker(gm.transform, "Respawn_Kitchen", new Vector3(5f, G + 0.05f, 18.8f), 180f);

            // Safe rooms for reading Files (hiding spots count too)
            SafeRoom(items, "SafeRoom_Toilet", 9, 13, 11, 14, G);
            SafeRoom(items, "SafeRoom_MasterBath", 0, 4, 21, 24, U);
            SafeRoom(items, "SafeRoom_ToolShed", -10, -5, -11, -6, G);

            // Notes, map pieces and risk notes (texts in Resources/Notes/notes.txt)
            NoteProp(items, "diary_start", new Vector3(4.5f, G + 0.81f, 16.9f), 20f, true);
            NoteProp(items, "hint_fuses", new Vector3(9.55f, G + 0.91f, 18.6f), 80f, false);
            NoteProp(items, "map_grounds", new Vector3(5f, G + 0.51f, 23.6f), 0f, false);
            NoteProp(items, "map_ground", new Vector3(10.2f, G + 0.81f, 7.2f), 10f, false);
            NoteProp(items, "risk_poker", new Vector3(7.0f, G + 1.41f, 7.6f), 0f, false);
            NoteProp(items, "map_basement", new Vector3(13.6f, G + 0.01f, 13.4f), 30f, false);
            NoteProp(items, "enemy_tall", new Vector3(8f, U + 0.81f, 4.5f), 0f, true);
            NoteProp(items, "map_upper", new Vector3(1.6f, U + 0.61f, 3.4f), 70f, false);
            NoteProp(items, "risk_days", new Vector3(5f, U + 0.71f, 17.0f), 15f, true);
            NoteProp(items, "risk_house", new Vector3(14.6f, U + 0.01f, 12.6f), 40f, false);
            NoteProp(items, "map_attic", new Vector3(11f, A + 0.71f, 4.5f), 0f, false);
            NoteProp(items, "enemy_crawler", new Vector3(12.4f, B + 0.91f, 12.6f), 90f, true);

            // --- Sleep: food bowl (dining room) + only 2 sleeping pills in the house (Grandma's room, child's room)
            var bowlGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bowlGo.name = "Chaser_FoodBowl";
            bowlGo.transform.SetParent(items, false);
            bowlGo.transform.position = new Vector3(0.9f, G + 0.08f, 13.2f);
            bowlGo.transform.localScale = new Vector3(0.55f, 0.08f, 0.55f);
            bowlGo.GetComponent<Renderer>().sharedMaterial = Metal;
            Object.DestroyImmediate(bowlGo.GetComponent<Collider>());
            bowlGo.AddComponent<BoxCollider>().size = new Vector3(1.2f, 6f, 1.2f);
            var meat = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meat.name = "Meat";
            Object.DestroyImmediate(meat.GetComponent<Collider>());
            meat.transform.SetParent(items, false);
            meat.transform.position = new Vector3(0.9f, G + 0.17f, 13.2f);
            meat.transform.localScale = new Vector3(0.4f, 0.12f, 0.32f);
            meat.GetComponent<Renderer>().sharedMaterial = Mat("Prop_Meat", new Color(0.4f, 0.08f, 0.07f));
            bowlGo.AddComponent<HH.FoodBowl>();
            Box(items, "Grandma_Nightstand", new Vector3(0.45f, U + 0.3f, 1.0f), new Vector3(0.5f, 0.6f, 0.5f), PropWood);
            Box(items, "Child_Dresser", new Vector3(18.6f, U + 0.4f, 13.55f), new Vector3(1.0f, 0.8f, 0.45f), PropWood);
            foreach (var (nm, at) in new[] { ("Pickup_Pill_Grandma", new Vector3(0.45f, U + 0.6f, 1.0f)), ("Pickup_Pill_Child", new Vector3(18.4f, U + 0.8f, 13.55f)) })
                ModelPickup(items, nm, HH.FoodBowl.PillId, "Sleeping pill", "A sleeping pill. Strong enough to put down something big.", at, true);
            NoteProp(items, "watch_out", new Vector3(3.2f, G + 0.91f, 20.05f), 10f, false);
            NoteProp(items, "enemy_sleep", new Vector3(11.8f, U + 0.01f, 5.6f), 25f, true);
            NoteProp(items, "item_pills", new Vector3(3.2f, G + 0.81f, 11.0f), -15f, true);
            NoteProp(items, "true_ending", new Vector3(18.9f, G + 0.81f, 4.1f), 5f, true);

            // Weapon cabinet (living room, left of the fireplace): locked, the poker is inside.
            WeaponCabinet(items, new Vector3(4.6f, G, 7.65f));
            // Its key: in a tin at the top of the secret stairs (reached after puzzles 2 + 3).
            KeyTin(items, "KeyTin_WeaponCabinet", new Vector3(23.55f, U, 0.4f), "weapon_key", "Weapon cabinet key",
                "A small brass key in the tin. The tag says: CABINET - FIREPLACE.");

            // Day 3: puzzles 1-5 and their clue props
            BuildPuzzles1to5(items);
            // Day 4: puzzles 6-9, attic lock, relic, endings
            BuildPuzzles6to9(items);
            BuildTrueEnding(items);
            EndingActors(items);
            Enemies(items);
            CornerLamps(items);

            // Fireplace poker: stuns an enemy, 3 hits
            var poker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            poker.name = "Pickup_Poker";
            poker.transform.SetParent(items, false);
            poker.transform.SetPositionAndRotation(new Vector3(4.6f, G + 0.78f, 7.68f), Quaternion.Euler(0f, 0f, 6f));   // inside the weapon cabinet
            poker.transform.localScale = new Vector3(0.05f, 1.2f, 0.05f);
            poker.GetComponent<Renderer>().sharedMaterial = Mat("Item_poker", new Color(0.12f, 0.12f, 0.13f));
            poker.GetComponent<BoxCollider>().size = new Vector3(6f, 1f, 6f);
            var pp = poker.AddComponent<HH.ItemPickup>();
            pp.itemId = "poker";
            pp.displayName = "Fireplace poker";
            pp.handheld = true;
            pp.holdOffset = new Vector3(0.32f, -0.3f, 0.55f);
            pp.holdEuler = new Vector3(60f, 0f, 0f);
            pp.pickupMessage = "Fireplace poker. Left-click: swing up close. Right-click: throw it. Every hit bends it.";
            // (no flashlight pickup: the player starts with it switched on)
        }


        static void SafeRoom(Transform parent, string name, float x0, float x1, float z0, float z1, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((x0 + x1) / 2f, y + 1.5f, (z0 + z1) / 2f);
            go.layer = 2;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(x1 - x0, 3f, z1 - z0);
            go.AddComponent<HH.SafeZone>();
        }

        static void NoteProp(Transform parent, string id, Vector3 pos, float yaw, bool handwritten)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Note_" + id;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = new Vector3(0.21f, 0.004f, 0.29f);
            go.GetComponent<Renderer>().sharedMaterial = handwritten ? Mat("Note_Paper_Old", new Color(0.78f, 0.72f, 0.58f)) : Mat("Note_Paper", new Color(0.86f, 0.84f, 0.78f));
            go.GetComponent<BoxCollider>().size = new Vector3(1.4f, 60f, 1.2f);
            go.AddComponent<HH.NotePickup>().noteId = id;
        }

        /// <summary>A pocket item lying in the world, shown with its 3D model (Resources/ItemModels). pos = the surface it rests on.</summary>
        static HH.ItemPickup ModelPickup(Transform parent, string name, string id, string displayName, string msg, Vector3 surface, bool stackable)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = surface;
            var prefab = Resources.Load<GameObject>("ItemModels/" + id);
            Bounds b = new Bounds(surface, Vector3.one * 0.08f);
            if (prefab)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                var rs = m.GetComponentsInChildren<Renderer>();
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                m.transform.position += Vector3.up * (surface.y - b.min.y + 0.002f);
                b.center += Vector3.up * (surface.y - b.min.y + 0.002f);
            }
            var col = root.AddComponent<BoxCollider>();
            col.center = root.transform.InverseTransformPoint(b.center);
            col.size = Vector3.Max(b.size, Vector3.one * 0.25f);
            var p = root.AddComponent<HH.ItemPickup>();
            p.itemId = id; p.displayName = displayName; p.pickupMessage = msg; p.stackable = stackable;
            return p;
        }

        static HH.ItemPickup Pickup(Transform parent, string name, string id, string displayName, string msg, Vector3 pos, Vector3 size, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            var m = Mat("Item_" + id, c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 0.25f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<BoxCollider>().size = new Vector3(Mathf.Max(1f, 0.3f / size.x), Mathf.Max(1f, 0.3f / size.y), Mathf.Max(1f, 0.3f / size.z));
            var p = go.AddComponent<HH.ItemPickup>();
            p.itemId = id; p.displayName = displayName; p.pickupMessage = msg;
            return p;
        }

        // ================================================================ furniture with behaviour
        static void Wardrobe(Transform parent, string name, Vector3 floorPos, float yaw, string label)
        {
            float wdt = 1.3f, dep = 0.75f, hgt = 2.3f, t = 0.05f;
            var mat = Mat("Prop_Wardrobe", new Color(0.24f, 0.17f, 0.12f));
            var r = new GameObject(name).transform;
            r.SetParent(parent, false);
            r.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));
            LocalBox(r, "Back", new Vector3(0, hgt / 2, -dep / 2 + t / 2), new Vector3(wdt, hgt, t), mat);
            LocalBox(r, "Left", new Vector3(-wdt / 2 + t / 2, hgt / 2, 0), new Vector3(t, hgt, dep), mat);
            LocalBox(r, "Right", new Vector3(wdt / 2 - t / 2, hgt / 2, 0), new Vector3(t, hgt, dep), mat);
            LocalBox(r, "Top", new Vector3(0, hgt - t / 2, 0), new Vector3(wdt, t, dep), mat);
            LocalBox(r, "Bottom", new Vector3(0, t / 2, 0), new Vector3(wdt, t, dep), mat);
            LocalBox(r, "DoorL", new Vector3(-wdt / 4 - 0.01f, hgt / 2, dep / 2 - t / 2), new Vector3(wdt / 2 - 0.03f, hgt - 0.1f, t), mat);
            LocalBox(r, "DoorR", new Vector3(wdt / 4 + 0.01f, hgt / 2, dep / 2 - t / 2), new Vector3(wdt / 2 - 0.03f, hgt - 0.1f, t), mat);
            var hs = r.gameObject.AddComponent<HH.HideSpot>();
            hs.label = label;
            hs.viewPoint = LocalMarker(r, "ViewPoint", new Vector3(0, 1.55f, 0.05f), 0f);
            hs.exitPoint = LocalMarker(r, "ExitPoint", new Vector3(0, 0.05f, dep / 2 + 0.7f), 0f);
        }

        /// <summary>Bed on legs; hide underneath. The player crawls in from the +X side.</summary>
        static void Bed(Transform parent, string name, Vector3 floorPos, Vector3 size)
        {
            var r = new GameObject(name).transform;
            r.SetParent(parent, false);
            r.position = floorPos;
            float legH = 0.42f;
            LocalBox(r, "Mattress", new Vector3(0, legH + (size.y - legH) / 2f, 0), new Vector3(size.x, size.y - legH, size.z), Mat("Prop_Bed", new Color(0.35f, 0.3f, 0.3f)));
            foreach (var sx in new[] { -1, 1 })
                foreach (var sz in new[] { -1, 1 })
                    LocalBox(r, "Leg", new Vector3(sx * (size.x / 2 - 0.05f), legH / 2, sz * (size.z / 2 - 0.05f)), new Vector3(0.08f, legH, 0.08f), PropWood);
            var hs = r.gameObject.AddComponent<HH.HideSpot>();
            hs.label = "Hide under the bed";
            hs.viewPoint = LocalMarker(r, "ViewPoint", new Vector3(size.x / 2 - 0.3f, 0.22f, 0), 90f);
            hs.exitPoint = LocalMarker(r, "ExitPoint", new Vector3(size.x / 2 + 0.7f, 0.05f, 0), 90f);
        }

        static readonly Dictionary<string, (GameObject obj, Transform spot)> liftSpots = new Dictionary<string, (GameObject, Transform)>();

        static void KitchenLift(Transform parent, Vector3 floorPos, string key)
        {
            var go = Box(parent, "KitchenLift", floorPos + new Vector3(0.1f, 1.0f, 0f), new Vector3(0.5f, 1.2f, 1.0f), Mat("Prop_KitchenLift", new Color(0.3f, 0.25f, 0.2f)));
            go.isStatic = false;
            go.GetComponent<Renderer>().enabled = false;
            {
                Vector3 c = floorPos + new Vector3(0.1f, 1.0f, 0f);
                var frame = Mat("Prop_LiftFrame", new Color(0.24f, 0.16f, 0.1f));
                var dark = Mat("Black", Color.black);
                var steel = Mat("Prop_LiftSteel", new Color(0.4f, 0.41f, 0.43f));
                Deco(go.transform, "Lift_Top", PrimitiveType.Cube, c + new Vector3(0.02f, 0.65f, 0f), new Vector3(0.56f, 0.1f, 1.12f), frame);
                Deco(go.transform, "Lift_Bottom", PrimitiveType.Cube, c + new Vector3(0.02f, -0.65f, 0f), new Vector3(0.56f, 0.1f, 1.12f), frame);
                Deco(go.transform, "Lift_SideA", PrimitiveType.Cube, c + new Vector3(0.02f, 0f, 0.53f), new Vector3(0.56f, 1.4f, 0.06f), frame);
                Deco(go.transform, "Lift_SideB", PrimitiveType.Cube, c + new Vector3(0.02f, 0f, -0.53f), new Vector3(0.56f, 1.4f, 0.06f), frame);
                Deco(go.transform, "Lift_Inside", PrimitiveType.Cube, c + new Vector3(-0.22f, 0f, 0f), new Vector3(0.04f, 1.2f, 1.0f), dark);
                Deco(go.transform, "Lift_Shelf", PrimitiveType.Cube, c + new Vector3(0f, -0.25f, 0f), new Vector3(0.44f, 0.04f, 0.98f), steel);
                Deco(go.transform, "Lift_Gate", PrimitiveType.Cube, c + new Vector3(0.27f, 0.4f, 0f), new Vector3(0.03f, 0.38f, 0.98f), steel);
                for (int k = -2; k <= 2; k++) Deco(go.transform, "Lift_GateBar", PrimitiveType.Cube, c + new Vector3(0.29f, 0.4f, k * 0.19f), new Vector3(0.015f, 0.38f, 0.02f), dark);
                foreach (var rz in new[] { -0.38f, 0.38f }) Deco(go.transform, "Lift_Rope", PrimitiveType.Cylinder, c + new Vector3(-0.12f, 0.2f, rz), new Vector3(0.02f, 0.45f, 0.02f), Mat("Prop_Rope", new Color(0.5f, 0.42f, 0.3f)));
                Deco(go.transform, "Lift_Pulley", PrimitiveType.Cylinder, c + new Vector3(-0.12f, 0.56f, 0f), new Vector3(0.12f, 0.4f, 0.12f), steel, new Vector3(90f, 0f, 0f));
                Deco(go.transform, "Lift_ButtonPlate", PrimitiveType.Cube, c + new Vector3(0.26f, 0.1f, 0.7f), new Vector3(0.02f, 0.2f, 0.12f), Mat("Prop_Brass", new Color(0.7f, 0.55f, 0.25f)));
                Deco(go.transform, "Lift_Button", PrimitiveType.Sphere, c + new Vector3(0.28f, 0.1f, 0.7f), new Vector3(0.05f, 0.05f, 0.05f), Mat("Prop_RedButton", new Color(0.7f, 0.1f, 0.08f)));
                Label3D(go.transform, "Lift_Sign", "LIFT", c + new Vector3(0.31f, 0.65f, 0f), Vector3.right, 0.09f, new Color(0.93f, 0.88f, 0.76f));
            }
            var spot = Marker(parent, "KitchenLift_Spot", floorPos + new Vector3(1.2f, 0.05f, 0f), 90f);
            liftSpots[key] = (go, spot);
        }

        static void LinkShortcuts()
        {
            var g = liftSpots["ground"];
            var u = liftSpots["upper"];
            AddShortcut(g.obj, "Ride the kitchen lift up", u.spot, HH.GameFlags.PowerOn, "The kitchen lift won't move. No power.");
            AddShortcut(u.obj, "Ride the kitchen lift down", g.spot, HH.GameFlags.PowerOn, "The kitchen lift won't move. No power.");
        }

        static void AddShortcut(GameObject go, string label, Transform dest, string flag, string msg)
        {
            var s = go.GetComponent<HH.Shortcut>();
            if (!s) s = go.AddComponent<HH.Shortcut>();
            s.label = label; s.destination = dest; s.requiredFlag = flag; s.lockedMessage = msg;
        }

        static GameObject Blocker(Transform parent, string name, Vector3 pos, Vector3 size, string msg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = size;
            var trig = go.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = size + new Vector3(1.2f, 0f, 1.2f);
            go.AddComponent<HH.Blocker>().message = msg;
            return go;
        }

        static void CreakyBoards(Transform parent, float y, params (Vector3 pos, float yaw)[] boards)
        {
            foreach (var (pos, yaw) in boards)
            {
                var root = new GameObject("CreakyBoard");
                root.transform.SetParent(parent, false);
                root.transform.SetPositionAndRotation(new Vector3(pos.x, y, pos.z), Quaternion.Euler(0f, yaw, 0f));
                var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = "Plank";
                Object.DestroyImmediate(plank.GetComponent<Collider>());
                plank.transform.SetParent(root.transform, false);
                plank.transform.localPosition = new Vector3(0f, 0.004f, 0f);
                plank.transform.localScale = new Vector3(1.1f, 0.008f, 0.3f);
                plank.GetComponent<Renderer>().sharedMaterial = Mat("Floor_CreakyBoard", new Color(0.31f, 0.23f, 0.16f));
                var trigger = root.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0f, 0.4f, 0f);
                trigger.size = new Vector3(1.1f, 0.8f, 0.45f);
                root.AddComponent<HH.CreakyBoard>();
            }
        }

        // ================================================================ lighting
        static void SetupLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.065f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.03f);
            RenderSettings.fogDensity = 0.04f;
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.62f, 0.85f);
            moon.intensity = 0.25f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
        }

        static Light RoomLight(Transform parent, string name, Vector3 pos, float intensity, float range = 9f, bool needsPower = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = intensity;
            l.color = new Color(1f, 0.82f, 0.6f);
            l.shadows = LightShadows.None;
            // after the fuses only the corner lamps light up: powered room lights stay off for good
            if (needsPower) go.SetActive(false);
            return l;
        }

        // ================================================================ geometry helpers
        struct Gap
        {
            public float at, width, bottom, top;
            public bool window;
        }

        static Gap Opening(float at, float width = DoorW, float top = DoorH) => new Gap { at = at, width = width, bottom = 0f, top = top };
        static Gap Win(float at, float width = 1.2f, float bottom = 1.0f) => new Gap { at = at, width = width, bottom = bottom, top = 2.5f, window = true };

        static void Wall(Transform parent, string name, float ax, float az, float bx, float bz, float y0, Material mat, params Gap[] gaps)
            => Wall(parent, name, ax, az, bx, bz, y0, mat, RoomH, gaps);

        static void Wall(Transform parent, string name, float ax, float az, float bx, float bz, float y0, Material mat, float h, params Gap[] gaps)
        {
            var w = Child(parent, name);
            bool alongX = Mathf.Abs(bz - az) < 0.001f;
            float s = alongX ? Mathf.Min(ax, bx) : Mathf.Min(az, bz);
            float e = alongX ? Mathf.Max(ax, bx) : Mathf.Max(az, bz);
            float fixedC = alongX ? az : ax;
            float cur = s;
            int i = 0;
            foreach (var g in gaps.OrderBy(g => g.at))
            {
                float gs = g.at - g.width / 2f, ge = g.at + g.width / 2f;
                if (gs > cur) Seg(w, $"Seg{i++}", alongX, fixedC, cur, gs, y0, h, mat);
                if (g.bottom > 0f) Seg(w, $"Sill{i++}", alongX, fixedC, gs, ge, y0, g.bottom, mat);
                if (h > g.top) Seg(w, $"Lintel{i++}", alongX, fixedC, gs, ge, y0 + g.top, h - g.top, mat);
                if (g.window) WindowPane(w, alongX, fixedC, (gs + ge) / 2f, g.width, y0 + g.bottom, y0 + g.top);
                cur = ge;
            }
            if (cur < e) Seg(w, $"Seg{i}", alongX, fixedC, cur, e, y0, h, mat);
        }

        /// <summary>Window: invisible glass collider + a dark wooden frame with a cross.</summary>
        static void WindowPane(Transform parent, bool alongX, float fixedC, float c, float width, float y0, float y1)
        {
            var win = Child(parent, "Window");
            var center = alongX ? new Vector3(c, (y0 + y1) / 2f, fixedC) : new Vector3(fixedC, (y0 + y1) / 2f, c);
            win.position = center;
            win.rotation = alongX ? Quaternion.identity : Quaternion.Euler(0, 90f, 0);
            var glass = new GameObject("Glass");
            glass.transform.SetParent(win, false);
            glass.AddComponent<BoxCollider>().size = new Vector3(width, y1 - y0, 0.05f);
            var fm = Mat("Window_Frame", new Color(0.12f, 0.1f, 0.09f));
            float hgt = y1 - y0, t = 0.06f;
            LocalBox(win, "FrameT", new Vector3(0, hgt / 2 - t / 2, 0), new Vector3(width, t, 0.08f), fm, false);
            LocalBox(win, "FrameB", new Vector3(0, -hgt / 2 + t / 2, 0), new Vector3(width, t, 0.08f), fm, false);
            LocalBox(win, "FrameL", new Vector3(-width / 2 + t / 2, 0, 0), new Vector3(t, hgt, 0.08f), fm, false);
            LocalBox(win, "FrameR", new Vector3(width / 2 - t / 2, 0, 0), new Vector3(t, hgt, 0.08f), fm, false);
            LocalBox(win, "CrossV", Vector3.zero, new Vector3(0.04f, hgt, 0.05f), fm, false);
            LocalBox(win, "CrossH", Vector3.zero, new Vector3(width, 0.04f, 0.05f), fm, false);
        }

        static void Seg(Transform parent, string name, bool alongX, float fixedC, float from, float to, float y0, float h, Material mat)
        {
            float len = to - from, c = (from + to) / 2f;
            var pos = alongX ? new Vector3(c, y0 + h / 2f, fixedC) : new Vector3(fixedC, y0 + h / 2f, c);
            var size = alongX ? new Vector3(len, h, WallT) : new Vector3(WallT, h, len);
            Box(parent, name, pos, size, mat);
        }

        static void Floor(Transform p, string name, float x0, float x1, float z0, float z1, float y, Material m, params Rect[] holes)
        {
            var pieces = new List<Rect> { Rect.MinMaxRect(x0, z0, x1, z1) };
            foreach (var h in holes)
            {
                var next = new List<Rect>();
                foreach (var r in pieces) next.AddRange(Subtract(r, h));
                pieces = next;
            }
            int i = 0;
            foreach (var r in pieces)
                Box(p, pieces.Count == 1 ? name : $"{name}_{i++}", new Vector3(r.center.x, y - Slab / 2f, r.center.y), new Vector3(r.width, Slab, r.height), m);
        }

        static IEnumerable<Rect> Subtract(Rect r, Rect h)
        {
            if (!r.Overlaps(h)) { yield return r; yield break; }
            float hx0 = Mathf.Max(r.xMin, h.xMin), hx1 = Mathf.Min(r.xMax, h.xMax);
            float hz0 = Mathf.Max(r.yMin, h.yMin), hz1 = Mathf.Min(r.yMax, h.yMax);
            if (hz0 > r.yMin) yield return Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, hz0);
            if (hz1 < r.yMax) yield return Rect.MinMaxRect(r.xMin, hz1, r.xMax, r.yMax);
            if (hx0 > r.xMin) yield return Rect.MinMaxRect(r.xMin, hz0, hx0, hz1);
            if (hx1 < r.xMax) yield return Rect.MinMaxRect(hx1, hz0, r.xMax, hz1);
        }

        static void Stairs(Transform parent, string name, Vector3 bottom, Vector3 dir, float width, float rise, Material mat)
        {
            int steps = Mathf.RoundToInt(rise / 0.25f);
            float run = 0.3f, stepH = rise / steps, length = steps * run;
            var r = Child(parent, name);
            var across = Vector3.Cross(Vector3.up, dir).normalized;
            for (int i = 0; i < steps; i++)
            {
                float hgt = (i + 1) * stepH;
                var go = Box(r, $"Step{i}", bottom + dir * ((i + 0.5f) * run) + Vector3.up * (hgt / 2f), Vector3.one, mat, false);
                go.transform.rotation = Quaternion.LookRotation(dir);
                go.transform.localScale = new Vector3(width, hgt, run);
            }
            var ramp = new GameObject("Ramp");
            ramp.transform.SetParent(r, false);
            var slope = dir * length + Vector3.up * rise;
            ramp.transform.rotation = Quaternion.LookRotation(slope.normalized, Vector3.Cross(slope, across).normalized);
            ramp.transform.position = bottom + slope / 2f - ramp.transform.up * 0.05f;
            ramp.AddComponent<BoxCollider>().size = new Vector3(width, 0.1f, slope.magnitude + 0.2f);
            GameObjectUtility.SetStaticEditorFlags(ramp, StaticEditorFlags.BatchingStatic);
        }

        static void RoofSlope(Transform parent, string name, Vector3 low, Vector3 high, float width, Vector3 ridgeAxis, Material mat)
        {
            var dir = high - low;
            var fwd = dir.normalized;
            var up = Vector3.Cross(fwd, ridgeAxis).normalized;
            if (up.y < 0f) up = -up;
            var go = Box(parent, name, (low + high) / 2f, Vector3.one, mat);
            go.transform.rotation = Quaternion.LookRotation(fwd, up);
            go.transform.localScale = new Vector3(width, 0.2f, dir.magnitude + 0.15f);
        }

        /// <summary>Triangular gable wall (a,b on the eave line, c = apex), extruded along 'normal' by the wall thickness.</summary>
        static void Gable(Transform parent, string name, Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Material mat)
        {
            var n = normal.normalized * (WallT / 2f);
            Vector3[] v = { a - n, b - n, c - n, a + n, b + n, c + n };
            int[][] faces = { new[] { 0, 2, 1 }, new[] { 3, 4, 5 }, new[] { 0, 1, 4, 3 }, new[] { 1, 2, 5, 4 }, new[] { 2, 0, 3, 5 } };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            foreach (var fc in faces)
            {
                int start = verts.Count;
                foreach (var idx in fc) verts.Add(v[idx]);
                tris.AddRange(new[] { start, start + 1, start + 2 });
                if (fc.Length == 4) tris.AddRange(new[] { start, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            // make it double sided by adding flipped triangles
            var all = mesh.triangles.ToList();
            var flipped = new List<int>();
            for (int i = 0; i < all.Count; i += 3) flipped.AddRange(new[] { all[i], all[i + 2], all[i + 1] });
            mesh.SetTriangles(all.Concat(flipped).ToList(), 0);
            string path = $"{MeshDir}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        struct DoorRec { public string name; public Vector3 gap; public bool alongX; public float w, h; }
        struct ZoneRec { public string name; public float x0, x1, z0, z1, y, h; }
        static readonly List<DoorRec> doorRecs = new List<DoorRec>();
        static readonly List<ZoneRec> zoneRecs = new List<ZoneRec>();

        static HH.Door MakeDoor(Transform parent, string name, Vector3 gapCenter, bool wallAlongX, float width, float height, Material mat)
        {
            doorRecs.Add(new DoorRec { name = name, gap = gapCenter, alongX = wallAlongX, w = width, h = height });
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            if (wallAlongX) pivot.transform.SetPositionAndRotation(gapCenter + new Vector3(-width / 2f, 0, 0), Quaternion.identity);
            else pivot.transform.SetPositionAndRotation(gapCenter + new Vector3(0, 0, -width / 2f), Quaternion.Euler(0, -90f, 0));
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.transform.SetParent(pivot.transform, false);
            panel.transform.localPosition = new Vector3(width / 2f, height / 2f, 0);
            panel.transform.localScale = new Vector3(width - 0.03f, height - 0.02f, 0.06f);
            panel.GetComponent<Renderer>().sharedMaterial = mat;
            var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob.name = "Knob";
            Object.DestroyImmediate(knob.GetComponent<Collider>());
            knob.transform.SetParent(pivot.transform, false);
            knob.transform.localPosition = new Vector3(width - 0.12f, 1.0f, 0);
            knob.transform.localScale = new Vector3(0.07f, 0.07f, 0.14f);
            knob.GetComponent<Renderer>().sharedMaterial = Mat("Door_Knob", new Color(0.6f, 0.5f, 0.25f));
            var door = pivot.AddComponent<HH.Door>();
            door.openAngle = 95f;
            door.doorName = "door";
            return door;
        }

        static void Zone(Transform parent, string roomName, float x0, float x1, float z0, float z1, float y, float h = RoomH)
        {
            zoneRecs.Add(new ZoneRec { name = roomName, x0 = x0, x1 = x1, z0 = z0, z1 = z1, y = y, h = h });
            var go = new GameObject("Zone_" + roomName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((x0 + x1) / 2f, y + h / 2f, (z0 + z1) / 2f);
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(x1 - x0, h, z1 - z0);
            go.layer = 2;
            go.AddComponent<HH.RoomZone>().roomName = roomName;
        }

        // ===================================================================== Day 3: puzzles 1-5
        static Material textMatUI, textMatHand;
        static TextMesh Label3D(Transform parent, string name, string text, Vector3 pos, Vector3 facing, float height, Color color, bool hand = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 up = Mathf.Abs(Vector3.Dot(facing.normalized, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-facing, up));
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.Load<Font>(hand ? "Fonts/Inter-Regular" : "Fonts/SpecialElite-Regular");
            tm.font = font; tm.fontStyle = hand ? FontStyle.Bold : FontStyle.Normal; tm.text = text; tm.fontSize = 100; tm.characterSize = height * 0.1f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = color;
            ref Material m = ref (hand ? ref textMatHand : ref textMatUI);
            string path = $"Assets/_Project/Materials/Text3D_{(hand ? "Inter" : "UI")}.mat";
            if (!m) m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("HH/Text3D")) { mainTexture = font.material.mainTexture };
                AssetDatabase.CreateAsset(m, path);
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return tm;
        }

        static GameObject Find(string name) { var g = GameObject.Find(name); if (!g) Debug.LogError("[HHBuilder] missing " + name); return g; }

        /// <summary>Drawer in a desk/piano: LootBox root with a sliding front.</summary>
        static HH.LootBox Drawer(Transform parent, string name, Vector3 front, Vector3 outward, float width, string itemId, string itemName, string msg, string boxName)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(front, Quaternion.LookRotation(outward));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, 0.08f); col.size = new Vector3(width, 0.16f, 0.22f);
            var d = new GameObject("Drawer").transform;
            d.SetParent(root, false);
            var face = GameObject.CreatePrimitive(PrimitiveType.Cube); face.name = "Face";
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(d, false); face.transform.localPosition = new Vector3(0f, 0f, 0.0f); face.transform.localScale = new Vector3(width, 0.13f, 0.03f);
            face.GetComponent<Renderer>().sharedMaterial = PropWood;
            var tray = GameObject.CreatePrimitive(PrimitiveType.Cube); tray.name = "Tray";
            Object.DestroyImmediate(tray.GetComponent<Collider>());
            tray.transform.SetParent(d, false); tray.transform.localPosition = new Vector3(0f, -0.03f, -0.15f); tray.transform.localScale = new Vector3(width - 0.04f, 0.06f, 0.28f);
            tray.GetComponent<Renderer>().sharedMaterial = PropWood;
            var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere); knob.name = "Knob";
            Object.DestroyImmediate(knob.GetComponent<Collider>());
            knob.transform.SetParent(d, false); knob.transform.localPosition = new Vector3(0f, 0f, 0.025f); knob.transform.localScale = Vector3.one * 0.035f;
            knob.GetComponent<Renderer>().sharedMaterial = Mat("Door_Knob", new Color(0.6f, 0.5f, 0.25f));
            var box = root.gameObject.AddComponent<HH.LootBox>();
            box.boxName = boxName; box.itemId = itemId; box.itemName = itemName; box.foundMessage = msg;
            box.lid = d; box.lidSlide = new Vector3(0f, 0f, 0.25f);
            return box;
        }

        static void PhotoFrame(Transform parent, string name, Vector3 wallPoint, Vector3 normal, string digit, string mark)
        {
            var rot = Quaternion.LookRotation(normal);
            var frame = Box(parent, name, wallPoint + normal * 0.03f, Vector3.one, Frame);
            frame.transform.rotation = rot; frame.transform.localScale = new Vector3(0.6f, 0.5f, 0.06f);
            var photo = Box(parent, name + "_Photo", wallPoint + normal * 0.062f, Vector3.one, Mat("Prop_PhotoPaper", new Color(0.62f, 0.58f, 0.5f)), false);
            photo.transform.rotation = rot; photo.transform.localScale = new Vector3(0.5f, 0.4f, 0.005f);
            Label3D(frame.transform.parent, name + "_Digit", digit, wallPoint + normal * 0.07f + Vector3.up * 0.03f, normal, 0.22f, new Color(0.15f, 0.1f, 0.08f), true);
            Label3D(frame.transform.parent, name + "_Mark", mark, wallPoint + normal * 0.07f + Vector3.up * -0.15f, normal, 0.06f, new Color(0.2f, 0.15f, 0.1f));
        }

        static void BuildPuzzles1to5(Transform items)
        {
            var root = Child(items, "Puzzles_1to5");

            // ---------- 1. Fuse box (basement storage) + 3 fuses
            var fb = Find("PuzzleSpot_FuseBox");
            if (fb)
            {
                var fuse = fb.AddComponent<HH.FuseBox>();
                for (int i = 0; i < 3; i++)
                    fuse.slots[i] = Box(fb.transform.parent, $"FuseSlot_{i + 1}", new Vector3(23.73f, B + 1.6f, 10.3f + i * 0.2f), new Vector3(0.03f, 0.18f, 0.09f), Mat("Prop_FuseSlot", new Color(0.05f, 0.05f, 0.05f)), false).GetComponent<Renderer>();
            }
            Drawer(root, "Study_DeskDrawer", new Vector3(20.7f, G + 0.62f, 12.98f), Vector3.back, 0.6f, "", "", "", "desk drawer");
            Box(root, "Study_SideCabinet", new Vector3(23.6f, G + 0.4f, 11.7f), new Vector3(0.6f, 0.8f, 0.6f), Mat("Prop_Walnut", new Color(0.18f, 0.11f, 0.07f)));
            ModelPickup(root, "Fuse_StudyCabinet", HH.FuseBox.FuseId, "Fuse", "A fuse, left on the little cabinet.", new Vector3(23.6f, G + 0.81f, 11.7f), true);
            {   // upstairs bathroom wall cabinet (east wall), door hinges outward
                var cab = new GameObject("Fuse_BathroomCabinet").transform; cab.SetParent(root, false);
                cab.position = new Vector3(3.79f, U + 1.45f, 11.5f);
                var col = cab.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(0.24f, 0.55f, 0.5f);
                var white = Mat("Prop_Porcelain", new Color(0.75f, 0.75f, 0.72f));
                Box(cab, "Body", cab.position, new Vector3(0.2f, 0.5f, 0.46f), white, false);
                var hinge = new GameObject("Door").transform; hinge.SetParent(cab, false);
                hinge.position = new Vector3(3.68f, U + 1.45f, 11.27f);
                Box(hinge, "Panel", new Vector3(3.68f, U + 1.45f, 11.5f), new Vector3(0.02f, 0.48f, 0.45f), white, false);
                var lb = cab.gameObject.AddComponent<HH.LootBox>();
                lb.boxName = "bathroom cabinet"; lb.itemId = HH.FuseBox.FuseId; lb.itemName = "Fuse"; lb.stackable = true;
                lb.foundMessage = "Behind the old medicine bottles: a fuse."; lb.lid = hinge; lb.lidOpenEuler = new Vector3(0f, -100f, 0f);
            }
            KeyTin(root, "Fuse_MudroomToolbox", new Vector3(7.55f, G + 0.9f, 23.55f), HH.FuseBox.FuseId, "Fuse",
                "Under the rusty screws: a fuse.", "toolbox", Mat("Prop_Toolbox", new Color(0.45f, 0.1f, 0.08f))).stackable = true;

            // ---------- 2. Portraits (living room, west wall) + family photo (Grandma's room, above the bed)
            var pp = new GameObject("PortraitPuzzle").AddComponent<HH.PortraitPuzzle>();
            pp.transform.SetParent(root, false); pp.transform.position = new Vector3(1f, G + 1.5f, 4f);
            pp.portraits = new HH.Portrait[4];
            int[] start = { 1, 3, 0, 2 };
            float[] pzs = { 1.5f, 2.7f, 5.3f, 6.5f };
            var dark = Mat("Prop_Silhouette", new Color(0.06f, 0.05f, 0.05f));
            for (int i = 0; i < 4; i++)
            {
                var frame = Find($"PuzzleSpot_Portrait_{i + 1}");
                var paint = Box(root, $"Portrait_{i + 1}_Paint", new Vector3(0.2f, G + 1.9f, pzs[i]), new Vector3(0.02f, 0.72f, 0.57f), Mat("Prop_Paint", Color.gray), false);
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere); head.name = "Head"; Object.DestroyImmediate(head.GetComponent<Collider>());
                head.transform.SetParent(paint.transform.parent, false); head.transform.position = new Vector3(0.215f, G + 2.02f, pzs[i]); head.transform.localScale = new Vector3(0.02f, 0.19f, 0.16f);
                head.GetComponent<Renderer>().sharedMaterial = dark;
                Box(root, "Shoulders", new Vector3(0.215f, G + 1.75f, pzs[i]), new Vector3(0.01f, 0.2f, 0.36f), dark, false);
                var por = frame.AddComponent<HH.Portrait>();
                por.puzzle = pp; por.paint = paint.GetComponent<Renderer>(); por.startIndex = start[i];
                pp.portraits[i] = por;
            }
            {   // family photo on the inner wall (Grandma/Sitting, x = 6): yellow, red, blue, green from left to right as you face it
                Box(root, "FamilyPhoto_Frame", new Vector3(5.88f, U + 1.55f, 3.0f), new Vector3(0.04f, 0.45f, 0.8f), Frame);
                Box(root, "FamilyPhoto_Paper", new Vector3(5.855f, U + 1.55f, 3.0f), new Vector3(0.01f, 0.37f, 0.7f), Mat("Prop_PhotoPaper", new Color(0.62f, 0.58f, 0.5f)), false);
                string[] fam = { "yellow", "red", "blue", "green" };
                for (int i = 0; i < 4; i++)
                {
                    float z = 3.0f + 0.24f - i * 0.16f;   // facing +x, left is +z
                    var bodyCol = Mat("Prop_Family_" + fam[i], HH.PuzzleColors.Of(fam[i]));
                    Box(root, $"Family_{fam[i]}_Body", new Vector3(5.845f, U + 1.5f, z), new Vector3(0.01f, 0.16f, 0.1f), bodyCol, false);
                    var h = GameObject.CreatePrimitive(PrimitiveType.Sphere); h.name = $"Family_{fam[i]}_Head"; Object.DestroyImmediate(h.GetComponent<Collider>());
                    h.transform.SetParent(root, false); h.transform.position = new Vector3(5.845f, U + 1.63f, z); h.transform.localScale = new Vector3(0.01f, 0.07f, 0.06f);
                    h.GetComponent<Renderer>().sharedMaterial = Mat("Prop_Skin", new Color(0.55f, 0.45f, 0.38f));
                }
            }

            // ---------- 3. Library: grandfather clock + coloured books; clues: newspaper (foyer) + numbered book stack (study desk)
            var lp = new GameObject("LibraryPuzzle").AddComponent<HH.LibraryPuzzle>();
            lp.transform.SetParent(root, false); lp.transform.position = new Vector3(21.5f, G + 1.3f, 7.2f);
            {
                var clockGo = Find("PuzzleSpot_GrandfatherClock");
                Vector3 c = new Vector3(15.5f, G + 1.85f, 0.69f);
                var face = GameObject.CreatePrimitive(PrimitiveType.Cylinder); face.name = "Clock_Face"; Object.DestroyImmediate(face.GetComponent<Collider>());
                face.transform.SetParent(root, false); face.transform.SetPositionAndRotation(c, Quaternion.Euler(90f, 0f, 0f)); face.transform.localScale = new Vector3(0.5f, 0.005f, 0.5f);
                face.GetComponent<Renderer>().sharedMaterial = Mat("Prop_ClockFace", new Color(0.8f, 0.77f, 0.68f));
                var ink = Mat("Prop_Ink", new Color(0.05f, 0.04f, 0.03f));
                for (int k = 0; k < 12; k++)
                {
                    float a = k * 30f * Mathf.Deg2Rad;
                    var tick = Box(root, "Clock_Tick", c + new Vector3(-Mathf.Sin(a) * 0.205f, Mathf.Cos(a) * 0.205f, 0.008f), new Vector3(0.012f, k == 0 ? 0.05f : 0.03f, 0.004f), ink, false);
                    tick.transform.rotation = Quaternion.Euler(0f, 0f, k * 30f);
                }
                var minute = Box(root, "Clock_MinuteHand", c + new Vector3(0f, 0.09f, 0.012f), new Vector3(0.014f, 0.18f, 0.004f), ink, false);
                var pivot = new GameObject("Clock_HourHand").transform; pivot.SetParent(root, false); pivot.SetPositionAndRotation(c + new Vector3(0f, 0f, 0.016f), Quaternion.identity);
                Box(pivot, "Hand", c + new Vector3(0f, 0.06f, 0.016f), new Vector3(0.026f, 0.12f, 0.004f), ink, false);
                var gc = clockGo.AddComponent<HH.GrandfatherClock>();
                gc.hourHand = pivot;
                lp.clock = gc;
            }
            {
                string[] cols = { "green", "blue", "white", "red", "purple", "yellow" };
                lp.books = new HH.PullBook[cols.Length];
                for (int i = 0; i < cols.Length; i++)
                {
                    var b = Box(root, $"Book_{cols[i]}", new Vector3(15.56f, G + 1.27f, 2.9f + i * 0.6f), new Vector3(0.22f, 0.3f, 0.07f), Mat("Prop_Book_" + cols[i], HH.PuzzleColors.Of(cols[i])));
                    b.GetComponent<BoxCollider>().size = new Vector3(1f, 1f, 2f);
                    var pb = b.AddComponent<HH.PullBook>(); pb.colorName = cols[i]; pb.pullDirection = Vector3.right;
                    lp.books[i] = pb;
                }
                // Clue: numbered stack on the study desk (1 = top)
                string[] stack = { "yellow", "red", "blue" };   // bottom to top -> numbers 3, 2, 1
                for (int i = 0; i < 3; i++)
                {
                    float y = G + 0.83f + i * 0.06f;
                    Box(root, $"StudyStack_{stack[i]}", new Vector3(21.5f, y, 13.45f), new Vector3(0.32f, 0.06f, 0.22f), Mat("Prop_Book_" + stack[i], HH.PuzzleColors.Of(stack[i])), false);
                    Label3D(root, $"StudyStack_{stack[i]}_No", (3 - i).ToString(), new Vector3(21.5f, y, 13.335f), Vector3.back, 0.05f, new Color(0.92f, 0.9f, 0.82f));
                }
                // Clue: newspaper on the foyer table, a drawn clock stopped at 7
                Box(root, "Newspaper", new Vector3(9.95f, G + 0.803f, 6.55f), new Vector3(0.42f, 0.004f, 0.55f), Mat("Prop_Newspaper", new Color(0.72f, 0.7f, 0.64f)), false);
                var ink = Mat("Prop_Ink", new Color(0.05f, 0.04f, 0.03f));
                var nc = new Vector3(9.95f, G + 0.806f, 6.62f);
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); disc.name = "Newspaper_Clock"; Object.DestroyImmediate(disc.GetComponent<Collider>());
                disc.transform.SetParent(root, false); disc.transform.position = nc; disc.transform.localScale = new Vector3(0.2f, 0.001f, 0.2f);
                disc.GetComponent<Renderer>().sharedMaterial = Mat("Prop_ClockFace", new Color(0.8f, 0.77f, 0.68f));
                Vector3 h7 = new Vector3(-0.5f, 0f, -0.866f);
                var hh = Box(root, "Newspaper_HourHand", nc + h7 * 0.04f + Vector3.up * 0.002f, new Vector3(0.012f, 0.002f, 0.08f), ink, false); hh.transform.rotation = Quaternion.LookRotation(h7);
                Box(root, "Newspaper_MinuteHand", nc + Vector3.forward * 0.055f + Vector3.up * 0.002f, new Vector3(0.008f, 0.002f, 0.11f), ink, false);
                Label3D(root, "Newspaper_Time", "7:00", new Vector3(9.95f, G + 0.809f, 6.42f), Vector3.up, 0.06f, new Color(0.08f, 0.06f, 0.05f));
            }

            // ---------- 4. Piano (music room): stickered keys + hidden drawer; clue: 4 numbered drawings (child's room)
            var pz = new GameObject("PianoPuzzle").AddComponent<HH.PianoPuzzle>();
            pz.transform.SetParent(root, false); pz.transform.position = new Vector3(20.2f, U + 0.8f, 1f);
            {
                Box(root, "Piano_KeyBed", new Vector3(20.2f, U + 0.78f, 1.02f), new Vector3(1.5f, 0.06f, 0.26f), Mat("Prop_Piano", new Color(0.08f, 0.06f, 0.05f)), false);
                string[] notes = { "c", "d", "e", "f", "g", "a", "b" };
                string[] cols = { "red", "orange", "yellow", "green", "blue", "purple", "white" };
                var ivory = Mat("Prop_Ivory", new Color(0.85f, 0.83f, 0.76f));
                for (int i = 0; i < 7; i++)
                {
                    float x = 20.2f + (i - 3) * 0.2f;
                    var key = Box(root, $"PianoKey_{notes[i]}", new Vector3(x, U + 0.82f, 1.03f), new Vector3(0.18f, 0.03f, 0.22f), ivory);
                    Box(root, $"PianoSticker_{notes[i]}", new Vector3(x, U + 0.837f, 1.07f), new Vector3(0.1f, 0.004f, 0.08f), Mat("Prop_Sticker_" + cols[i], HH.PuzzleColors.Of(cols[i])), false);
                    var pk = key.AddComponent<HH.PianoKey>(); pk.note = notes[i]; pk.colorName = cols[i];
                }
                var drawer = Drawer(root, "Piano_HiddenDrawer", new Vector3(20.2f, U + 0.55f, 0.92f), Vector3.forward, 0.6f, "keycard", "Keycard", "A plastic keycard. The estate gate has a card reader.", "hidden drawer");
                drawer.requiredFlag = HH.PianoPuzzle.SolvedFlag;
                drawer.lid.localPosition = new Vector3(0f, 0f, -0.04f);   // flush with the piano until revealed
                // drawings: numbers 1-4 from left to right as you face them; each has one big coloured note
                string[] mel = { "yellow", "blue", "red", "purple" };
                for (int n = 0; n < 4; n++)
                {
                    float z = 12.9f - n * 1.0f;
                    var blob = GameObject.CreatePrimitive(PrimitiveType.Cylinder); blob.name = $"Drawing_{n + 1}_Note"; Object.DestroyImmediate(blob.GetComponent<Collider>());
                    blob.transform.SetParent(root, false); blob.transform.SetPositionAndRotation(new Vector3(20.332f, U + 1.56f, z), Quaternion.Euler(0f, 0f, 90f));
                    blob.transform.localScale = new Vector3(0.22f, 0.002f, 0.22f);
                    blob.GetComponent<Renderer>().sharedMaterial = Mat("Prop_Crayon_" + mel[n], HH.PuzzleColors.Of(mel[n]));
                    var stem = Box(root, $"Drawing_{n + 1}_Stem", new Vector3(20.331f, U + 1.62f, z + 0.1f), new Vector3(0.002f, 0.26f, 0.02f), Mat("Prop_Crayon_" + mel[n], HH.PuzzleColors.Of(mel[n])), false);
                    Label3D(root, $"Drawing_{n + 1}_No", (n + 1).ToString(), new Vector3(20.33f, U + 1.33f, z), Vector3.left, 0.1f, new Color(0.15f, 0.12f, 0.1f), true);
                }
            }

            // ---------- 5. Safe (master bedroom) with 3 dials; digits on photo frames I (master), II (sitting room), III (Grandma's room)
            {
                var safeGo = Find("PuzzleSpot_Safe");
                var sl = safeGo.AddComponent<HH.SafeLock>();
                var door = new GameObject("Safe_Door").transform; door.SetParent(root, false);
                door.SetPositionAndRotation(new Vector3(9.13f, U + 0.5f, 19.63f), Quaternion.identity);
                Box(door, "Panel", new Vector3(9.13f, U + 0.5f, 20f), new Vector3(0.03f, 0.9f, 0.72f), Mat("Prop_SafeDoor", new Color(0.18f, 0.19f, 0.2f)), false);
                sl.door = door;
                sl.dials = new HH.SafeDial[3];
                for (int i = 0; i < 3; i++)
                {
                    float z = 19.8f + i * 0.2f;
                    var dial = GameObject.CreatePrimitive(PrimitiveType.Cylinder); dial.name = $"Safe_Dial_{i + 1}";
                    Object.DestroyImmediate(dial.GetComponent<Collider>());
                    dial.transform.SetParent(door, false); dial.transform.SetPositionAndRotation(new Vector3(9.1f, U + 0.65f, z), Quaternion.Euler(0f, 0f, 90f));
                    dial.transform.localScale = new Vector3(0.13f, 0.02f, 0.13f);
                    dial.GetComponent<Renderer>().sharedMaterial = Metal;
                    var bc = dial.AddComponent<BoxCollider>(); bc.size = new Vector3(1.2f, 4f, 1.2f);
                    var sd = dial.AddComponent<HH.SafeDial>(); sd.safeLock = sl; sd.index = i;
                    sd.label = Label3D(door, $"Safe_Dial_{i + 1}_Digit", "0", new Vector3(9.077f, U + 0.65f, z), Vector3.left, 0.07f, new Color(0.9f, 0.88f, 0.8f));
                    sl.dials[i] = sd;
                }
                PhotoFrame(root, "PhotoFrame_I_Master", new Vector3(1.6f, U + 1.8f, 14.12f), Vector3.forward, "4", "I");
                var oldFrame = GameObject.Find("PuzzleSpot_PhotoFrame_1"); if (oldFrame) Object.DestroyImmediate(oldFrame);
                PhotoFrame(root, "PhotoFrame_II_Sitting", new Vector3(12.9f, U + 1.6f, 3.4f), Vector3.left, "7", "II");
                PhotoFrame(root, "PhotoFrame_III_Grandma", new Vector3(1.0f, U + 1.6f, 6.3f), Vector3.back, "2", "III");
            }

            DistinctLooks(root);
        }

        // ===================================================================== Day 4: puzzles 6-9, attic, relic, endings
        static Transform BigItem(Transform parent, string name, Vector3 pos, float yaw, string id, string display, string msg, Vector3 holdOffset, Vector3 holdEuler, Vector3 colliderSize, Vector3 colliderCenter)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var col = root.gameObject.AddComponent<BoxCollider>(); col.size = colliderSize; col.center = colliderCenter;
            var p = root.gameObject.AddComponent<HH.ItemPickup>();
            p.itemId = id; p.displayName = display; p.pickupMessage = msg; p.handheld = true;
            p.holdOffset = holdOffset; p.holdEuler = holdEuler;
            return root;
        }

        static GameObject LPart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Material m, Vector3 localEuler = default)
        {
            var g = GameObject.CreatePrimitive(type); g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos; g.transform.localScale = scale; g.transform.localEulerAngles = localEuler;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static void BuildPuzzles6to9(Transform items)
        {
            var root = Child(items, "Puzzles_6to9");
            var brass = Mat("Prop_Brass", new Color(0.7f, 0.55f, 0.25f));
            var black = Mat("Prop_Black", new Color(0.05f, 0.05f, 0.05f));
            var ink = Mat("Prop_Ink", new Color(0.05f, 0.04f, 0.03f));
            var paperMat = Mat("Prop_Paper", new Color(0.8f, 0.78f, 0.7f));

            // ---------- 7. Greenhouse: watering can (mudroom), rain barrel, 6 planters (4 with number tags I-IV)
            {
                var green = Mat("Prop_CanGreen", new Color(0.18f, 0.32f, 0.2f));
                var can = BigItem(root, "Pickup_WateringCan", new Vector3(9.2f, B + 0.9f, 7.0f), 30f, HH.WateringCan.Id, "Watering can",
                    "A watering can. Empty. Big enough to need a hand.", new Vector3(0.4f, -0.62f, 0.85f), new Vector3(0f, -90f, 0f), new Vector3(0.5f, 0.4f, 0.3f), new Vector3(0f, 0.17f, 0f));
                LPart(can, "Body", PrimitiveType.Cylinder, new Vector3(0f, 0.13f, 0f), new Vector3(0.24f, 0.13f, 0.24f), green);
                LPart(can, "Spout", PrimitiveType.Cylinder, new Vector3(0.2f, 0.2f, 0f), new Vector3(0.04f, 0.14f, 0.04f), green, new Vector3(0f, 0f, -55f));
                LPart(can, "Rose", PrimitiveType.Cylinder, new Vector3(0.31f, 0.28f, 0f), new Vector3(0.07f, 0.015f, 0.07f), green, new Vector3(0f, 0f, -55f));
                LPart(can, "Handle", PrimitiveType.Cube, new Vector3(-0.04f, 0.31f, 0f), new Vector3(0.22f, 0.025f, 0.03f), green);
                can.gameObject.AddComponent<HH.WateringCan>();

                var barrel = new GameObject("RainBarrel").transform; barrel.SetParent(root, false); barrel.position = new Vector3(31f, G, 28.45f);
                barrel.gameObject.AddComponent<BoxCollider>().center = new Vector3(0f, 0.5f, 0f);
                barrel.GetComponent<BoxCollider>().size = new Vector3(0.8f, 1f, 0.8f);
                LPart(barrel, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.75f, 0.45f, 0.75f), Mat("Prop_Barrel", new Color(0.3f, 0.21f, 0.13f)));
                LPart(barrel, "Water", PrimitiveType.Cylinder, new Vector3(0f, 0.91f, 0f), new Vector3(0.68f, 0.005f, 0.68f), Mat("Prop_BlackWater", new Color(0.03f, 0.05f, 0.06f)));
                barrel.gameObject.AddComponent<HH.WaterBarrel>();

                // planter index -> tag (mark, digit). Code read I-II-III-IV = 5-2-9-6
                var tags = new Dictionary<int, (string mark, string digit)> { { 1, ("III", "9") }, { 3, ("I", "5") }, { 4, ("IV", "6") }, { 5, ("II", "2") } };
                var stem = Mat("Prop_Stem", new Color(0.18f, 0.35f, 0.12f));
                string[] petals = { "red", "yellow", "white", "purple", "orange", "blue" };
                var wood = Mat("Prop_TagWood", new Color(0.55f, 0.42f, 0.27f));
                for (int i = 0; i < 6; i++)
                {
                    float px = 26f + 1.5f + (i % 3) * 3.5f, pz = i < 3 ? 24f + 2.2f : 32f - 1.3f;
                    Vector3 front = i < 3 ? Vector3.forward : Vector3.back;   // towards the middle walkway
                    var pl = Find($"PuzzleSpot_Planter_{i + 1}");
                    var plant = new GameObject($"Plant_{i + 1}").transform; plant.SetParent(root, false); plant.position = new Vector3(px, G + 0.8f, pz);
                    for (int k = 0; k < 3; k++)
                    {
                        float ox = (k - 1) * 0.4f;
                        LPart(plant, "Stem", PrimitiveType.Cylinder, new Vector3(ox, 0.35f, 0f), new Vector3(0.03f, 0.35f, 0.03f), stem);
                        LPart(plant, "Leaf", PrimitiveType.Sphere, new Vector3(ox + 0.07f, 0.35f, 0f), new Vector3(0.14f, 0.03f, 0.07f), stem, new Vector3(0f, 0f, 25f));
                        LPart(plant, "Flower", PrimitiveType.Sphere, new Vector3(ox, 0.72f, 0f), new Vector3(0.13f, 0.09f, 0.13f), Mat("Prop_Petal_" + petals[i], HH.PuzzleColors.Of(petals[i])));
                    }
                    GameObject tagGo = null;
                    if (tags.TryGetValue(i, out var tg))
                    {
                        tagGo = new GameObject($"PlantTag_{i + 1}");
                        tagGo.transform.SetParent(root, false);
                        Vector3 tp = new Vector3(px + 0.45f, G + 0.8f, pz) + front * 0.3f;
                        Box(tagGo.transform, "Stake", tp + Vector3.up * 0.12f, new Vector3(0.02f, 0.24f, 0.02f), wood, false);
                        var board = Box(tagGo.transform, "Board", tp + Vector3.up * 0.28f, new Vector3(0.16f, 0.13f, 0.012f), wood, false);
                        board.transform.rotation = Quaternion.LookRotation(front);
                        Label3D(tagGo.transform, "Mark", tg.mark, tp + Vector3.up * 0.315f + front * 0.008f, front, 0.035f, new Color(0.12f, 0.08f, 0.05f));
                        Label3D(tagGo.transform, "Digit", tg.digit, tp + Vector3.up * 0.26f + front * 0.008f, front, 0.07f, new Color(0.12f, 0.08f, 0.05f), true);
                    }
                    var p = pl.AddComponent<HH.Planter>();
                    p.plant = plant; p.tag = tagGo;
                }
            }

            // ---------- 6. Shed padlock (4 wheels) on the shed door; bolt cutters inside on the workbench
            {
                var lockRoot = new GameObject("Shed_Padlock").transform; lockRoot.SetParent(root, false); lockRoot.position = new Vector3(-7.1f, G + 1.15f, -11.1f);
                var cl = lockRoot.gameObject.AddComponent<HH.CodeLock>();
                cl.code = new[] { 5, 2, 9, 6 }; cl.flagOnSolve = HH.GameFlags.ShedUnlocked; cl.hideOnSolve = lockRoot.gameObject;
                cl.solvedMessage = "The padlock springs open and drops into the grass.";
                Box(lockRoot, "Body", lockRoot.position, new Vector3(0.46f, 0.2f, 0.06f), brass, false);
                Box(lockRoot, "Shackle_L", lockRoot.position + new Vector3(-0.15f, 0.17f, 0.01f), new Vector3(0.03f, 0.16f, 0.03f), Metal, false);
                Box(lockRoot, "Shackle_R", lockRoot.position + new Vector3(0.15f, 0.17f, 0.01f), new Vector3(0.03f, 0.16f, 0.03f), Metal, false);
                Box(lockRoot, "Shackle_T", lockRoot.position + new Vector3(0f, 0.25f, 0.01f), new Vector3(0.33f, 0.03f, 0.03f), Metal, false);
                cl.dials = new HH.CodeDial[4];
                for (int i = 0; i < 4; i++)
                {
                    var wpos = lockRoot.position + new Vector3(-0.165f + i * 0.11f, -0.01f, -0.04f);
                    var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder); wheel.name = $"Wheel_{i + 1}";
                    Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    wheel.transform.SetParent(lockRoot, false); wheel.transform.SetPositionAndRotation(wpos, Quaternion.Euler(0f, 0f, 90f));
                    wheel.transform.localScale = new Vector3(0.09f, 0.04f, 0.09f);
                    wheel.GetComponent<Renderer>().sharedMaterial = Metal;
                    var bc = wheel.AddComponent<BoxCollider>(); bc.size = new Vector3(1.3f, 1.2f, 1.3f);
                    var d = wheel.AddComponent<HH.CodeDial>(); d.codeLock = cl; d.index = i; d.what = "wheel";
                    d.label = Label3D(lockRoot, $"Wheel_{i + 1}_Digit", "0", wpos + new Vector3(0f, 0f, -0.047f), Vector3.back, 0.05f, new Color(0.95f, 0.92f, 0.85f));
                    cl.dials[i] = d;
                }
                var red = Mat("Prop_RedGrip", new Color(0.55f, 0.08f, 0.06f));
                var bolt = BigItem(root, "Pickup_BoltCutters", new Vector3(-7.4f, G + 0.92f, -6.7f), 0f, "bolt_cutters", "Bolt cutters",
                    "Bolt cutters. Heavy. They take my free hand.", new Vector3(0.3f, -0.38f, 0.55f), new Vector3(10f, -90f, 0f), new Vector3(0.75f, 0.12f, 0.2f), new Vector3(0f, 0.03f, 0f));
                LPart(bolt, "Grip_A", PrimitiveType.Cylinder, new Vector3(-0.15f, 0.03f, 0.04f), new Vector3(0.035f, 0.2f, 0.035f), red, new Vector3(0f, 6f, 90f));
                LPart(bolt, "Grip_B", PrimitiveType.Cylinder, new Vector3(-0.15f, 0.03f, -0.04f), new Vector3(0.035f, 0.2f, 0.035f), red, new Vector3(0f, -6f, 90f));
                LPart(bolt, "Arm_A", PrimitiveType.Cube, new Vector3(0.12f, 0.03f, 0.02f), new Vector3(0.22f, 0.025f, 0.02f), Metal);
                LPart(bolt, "Arm_B", PrimitiveType.Cube, new Vector3(0.12f, 0.03f, -0.02f), new Vector3(0.22f, 0.025f, 0.02f), Metal);
                LPart(bolt, "Jaws", PrimitiveType.Cube, new Vector3(0.27f, 0.03f, 0f), new Vector3(0.09f, 0.04f, 0.05f), Metal);
            }

            // ---------- 8. Boiler valves (3) with gauges; clue chart in storage
            {
                var bv = new GameObject("BoilerValves").AddComponent<HH.BoilerValves>();
                bv.transform.SetParent(root, false); bv.transform.position = new Vector3(17.2f, B + 1.3f, 1f);
                bv.target = new[] { 3, 1, 4 };
                bv.valves = new HH.Valve[3];
                var red = Mat("Prop_Valve", new Color(0.5f, 0.15f, 0.1f));
                var face = Mat("Prop_ClockFace", new Color(0.8f, 0.77f, 0.68f));
                float[] xs = { 18.4f, 17.2f, 16f };   // valve 1 is the left one as you face the wall
                for (int i = 0; i < 3; i++)
                {
                    float x = xs[i];
                    var spot = Find($"PuzzleSpot_Valve_{3 - i}");
                    spot.GetComponent<Renderer>().sharedMaterial = Metal;
                    var wheel = new GameObject($"Valve_{i + 1}_Wheel").transform; wheel.SetParent(root, false); wheel.position = new Vector3(x, B + 1.3f, 0.36f);
                    LPart(wheel, "Rim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.36f, 0.015f, 0.36f), red, new Vector3(90f, 0f, 0f));
                    for (int k = 0; k < 3; k++) LPart(wheel, "Spoke", PrimitiveType.Cube, Vector3.zero, new Vector3(0.34f, 0.03f, 0.02f), red, new Vector3(0f, 0f, k * 60f));
                    LPart(wheel, "Hub", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.07f, 0.03f, 0.07f), Metal, new Vector3(90f, 0f, 0f));
                    Vector3 gc = new Vector3(x, B + 1.95f, 0.13f);
                    Deco(root, $"Gauge_{i + 1}_Face", PrimitiveType.Cylinder, gc, new Vector3(0.26f, 0.01f, 0.26f), face, new Vector3(90f, 0f, 0f));
                    Deco(root, $"Gauge_{i + 1}_Rim", PrimitiveType.Cylinder, gc - Vector3.forward * 0.004f, new Vector3(0.29f, 0.008f, 0.29f), brass, new Vector3(90f, 0f, 0f));
                    for (int s = 0; s <= 4; s++)
                    {
                        var dir = Quaternion.Euler(0f, 0f, -90f + s * 45f) * Vector3.up;
                        Label3D(root, $"Gauge_{i + 1}_N{s}", s.ToString(), gc + dir * 0.095f + Vector3.forward * 0.012f, Vector3.forward, 0.03f, new Color(0.1f, 0.08f, 0.06f));
                    }
                    var needle = new GameObject($"Gauge_{i + 1}_Needle").transform; needle.SetParent(root, false); needle.position = gc + Vector3.forward * 0.014f;
                    LPart(needle, "Hand", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0.012f, 0.08f, 0.004f), Mat("Prop_RedKnob", new Color(0.6f, 0.08f, 0.06f)));
                    Box(root, $"Valve_{i + 1}_Plate", new Vector3(x, B + 0.95f, 0.12f), new Vector3(0.14f, 0.1f, 0.01f), brass, false);
                    Label3D(root, $"Valve_{i + 1}_No", (i + 1).ToString(), new Vector3(x, B + 0.95f, 0.13f), Vector3.forward, 0.06f, new Color(0.1f, 0.08f, 0.05f));
                    var v = spot.AddComponent<HH.Valve>();
                    v.boiler = bv; v.wheel = wheel; v.needle = needle; v.startSetting = 0;
                    var vc = spot.GetComponent<BoxCollider>(); vc.size = new Vector3(1.1f, 1.1f, 2.6f); vc.center = new Vector3(0f, 0f, 0.4f);
                    bv.valves[i] = v;
                }
                // chart on the storage wall: three gauges with the right needle positions
                Vector3 cc = new Vector3(20.6f, B + 1.6f, 8.11f);
                Box(root, "GaugeChart_Paper", cc, new Vector3(0.95f, 0.5f, 0.01f), paperMat, false);
                Label3D(root, "GaugeChart_Title", "PRESSURE", cc + new Vector3(0f, 0.19f, 0.008f), Vector3.forward, 0.05f, new Color(0.1f, 0.08f, 0.06f));
                int[] tgt = { 3, 1, 4 };
                for (int i = 0; i < 3; i++)
                {
                    Vector3 c = cc + new Vector3(0.3f - i * 0.3f, -0.02f, 0.008f);   // facing +z: left = +x
                    Deco(root, "Chart_Gauge", PrimitiveType.Cylinder, c, new Vector3(0.2f, 0.002f, 0.2f), face, new Vector3(90f, 0f, 0f));
                    var dir = Quaternion.Euler(0f, 0f, -90f + tgt[i] * 45f) * Vector3.up;
                    var hand = Deco(root, "Chart_Needle", PrimitiveType.Cube, c + dir * 0.045f + Vector3.forward * 0.004f, new Vector3(0.012f, 0.09f, 0.002f), ink);
                    hand.transform.rotation = Quaternion.Euler(0f, 0f, -90f + tgt[i] * 45f);
                    Label3D(root, "Chart_No", (i + 1).ToString(), c + new Vector3(0f, -0.15f, 0.002f), Vector3.forward, 0.05f, new Color(0.1f, 0.08f, 0.06f), true);
                }
            }

            // ---------- 9. Estate gate: 3 locks (gate key, chain + bolt cutters, keycard + power) -> escape ending
            {
                var gl = new GameObject("GateLocks").AddComponent<HH.GateLocks>();
                gl.transform.SetParent(root, false); gl.transform.position = new Vector3(12f, 1.5f, WallZ0);
                var left = Find("Gate_Left").GetComponent<HH.Door>(); var right = Find("Gate_Right").GetComponent<HH.Door>();
                foreach (var d in new[] { left, right }) { d.requiredItemId = ""; d.isLocked = true; }
                gl.leaves = new[] { left, right };
                var keyPlate = Find("Lock_KeyPlate"); var chain = Find("Lock_Chain"); var pad = Find("Lock_Padlock");
                var reader = Find("Lock_CardReader"); var led = Find("Lock_CardReader_Light");
                keyPlate.transform.SetParent(left.transform, true);
                keyPlate.AddComponent<BoxCollider>().size = new Vector3(1.6f, 1.2f, 4f);
                var kp = keyPlate.AddComponent<HH.GateLockPart>(); kp.kind = HH.GateLockPart.Kind.KeyLock; kp.gate = gl;
                chain.AddComponent<BoxCollider>().size = new Vector3(1f, 2.5f, 4f);
                var cp = chain.AddComponent<HH.GateLockPart>(); cp.kind = HH.GateLockPart.Kind.Chain; cp.gate = gl; cp.hideWhenOpen = new[] { chain, pad };
                reader.AddComponent<BoxCollider>().size = new Vector3(1.4f, 1.2f, 2f);
                var rp = reader.AddComponent<HH.GateLockPart>(); rp.kind = HH.GateLockPart.Kind.CardReader; rp.gate = gl; rp.led = led.GetComponent<Renderer>();
                gl.parts = new[] { kp, cp, rp };
                var esc = new GameObject("EscapeTrigger"); esc.transform.SetParent(root, false); esc.transform.position = new Vector3(12f, 0f, WallZ0 - 0.7f);
                esc.AddComponent<HH.EscapeTrigger>();
            }

            // ---------- Attic: the hatch is padlocked; the chaser carries the key (Day 5). Relic on the pedestal.
            {
                var up = Find("AtticLadder").GetComponent<HH.Shortcut>();
                up.requiredItemId = "attic_key";
                up.lockedMessage = "The attic hatch is padlocked. A rusty red lock.";
                Box(root, "AtticHatch_Padlock", new Vector3(15.1f, A - 0.25f, 11.4f), new Vector3(0.1f, 0.12f, 0.05f), Mat("Prop_Rust", new Color(0.45f, 0.2f, 0.12f)), false);

                var relic = BigItem(root, "Pickup_Relic", new Vector3(20f, A + 1.0f, 7f), 0f, "relic", "The relic",
                    "A heavy old cup, cold as ice. It belongs somewhere far below.", new Vector3(0.28f, -0.42f, 0.55f), Vector3.zero, new Vector3(0.3f, 0.4f, 0.3f), new Vector3(0f, 0.18f, 0f));
                var rp = Resources.Load<GameObject>("ItemModels/relic");
                if (rp)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(rp, relic);
                    var rs = m.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    m.transform.position += Vector3.up * (relic.position.y - b.min.y);
                }
                var altarGo = Find("PuzzleSpot_ShrineAltar");
                var altar = altarGo.AddComponent<HH.ShrineAltar>();
                var spot = new GameObject("RelicSpot").transform; spot.SetParent(root, false); spot.position = new Vector3(4f, B + 1.2f, 0.6f);
                altar.relicSpot = spot;
                Deco(root, "Altar_CandleL", PrimitiveType.Cylinder, new Vector3(3.2f, B + 1.3f, 0.6f), new Vector3(0.06f, 0.1f, 0.06f), Mat("Prop_Wax", new Color(0.85f, 0.82f, 0.7f)));
                Deco(root, "Altar_CandleR", PrimitiveType.Cylinder, new Vector3(4.8f, B + 1.3f, 0.6f), new Vector3(0.06f, 0.1f, 0.06f), Mat("Prop_Wax", new Color(0.85f, 0.82f, 0.7f)));
            }
        }

        /// <summary>The two dancers for the true-ending cinematic: the chaser by his armchair, the crawler in the drained cellar.</summary>
        static void EndingActors(Transform items)
        {
            var root = Child(items, "EndingActors");
            Actor(root, "Chaser", "ChaserDance", new Vector3(8.6f, U, 2.9f), 200f, 1.0f, 0, 3.0f, 1.9f, 1.3f);
            Actor(root, "Crawler", "CrawlerDance", new Vector3(4f, B, 8f), 180f, 0.8f, 1, 2.4f, 1.4f, 0.8f);
        }

        static void Actor(Transform parent, string folder, string controller, Vector3 pos, float yaw, float scale, int order, float radius, float height, float look)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(MixamoSetup.BasePath(folder));
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{MixamoSetup.AnimDir}/{controller}.controller");
            if (!src || !ctrl) { Debug.LogError("[HHBuilder] ending actor missing: " + folder); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.name = "EndingActor_" + folder;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            var anim = GetOrAdd<Animator>(go);
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var a = go.AddComponent<HH.EndingActor>();
            a.order = order; a.radius = radius; a.height = height; a.lookHeight = look;
            go.SetActive(false);
        }

        // ===================================================================== Day 5: enemies + NavMesh
        static Transform Bone(Animator a, HumanBodyBones b, string fallback)
        {
            Transform t = null;
            try { t = a.GetBoneTransform(b); } catch { }
            if (!t) foreach (var x in a.GetComponentsInChildren<Transform>()) if (x.name.EndsWith(fallback)) { t = x; break; }
            return t;
        }

        static GameObject EnemyRig(Transform parent, string folder, string controller, Vector3 pos, float yaw, float scale, float radius, float height)
        {
            var go = new GameObject(folder);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(MixamoSetup.BasePath(folder));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity; model.transform.localScale = Vector3.one * scale;
            var anim = GetOrAdd<Animator>(model);
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{MixamoSetup.AnimDir}/{controller}.controller");
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = radius; agent.height = height; agent.speed = 1.5f; agent.angularSpeed = 420f; agent.acceleration = 10f;
            agent.stoppingDistance = 0.3f; agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.areaMask = NavMesh.AllAreas & ~(1 << 2);   // never the cellar stairs
            var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0f, height / 2f, 0f); cap.height = height; cap.radius = radius;
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            return go;
        }

        static void Enemies(Transform items)
        {
            var root = Child(items, "Enemies");
            // the tall one: starts on the upper floor
            var ch = EnemyRig(root, "Chaser", "ChaserAI", new Vector3(11f, U, 7.6f), 90f, 1.0f, 0.4f, 2.0f);
            ch.GetComponent<NavMeshAgent>().radius = 0.3f;
            var chaser = ch.AddComponent<HH.Chaser>();
            if (MixamoSetup.Computed.TryGetValue("ChaserAI/Run", out var crun)) chaser.runSpeed = crun;
            if (MixamoSetup.Computed.TryGetValue("ChaserAI/Walk", out var cwalk)) chaser.walkSpeed = cwalk;
            chaser.anim = ch.GetComponentInChildren<Animator>();
            chaser.sleepSpot = GameObject.Find("Chaser_SleepSpot")?.transform;
            chaser.handBone = Bone(chaser.anim, HumanBodyBones.RightHand, "RightHand");
            chaser.beltBone = Bone(chaser.anim, HumanBodyBones.Hips, "Hips");
            chaser.waypoints = new[]
            {
                new Vector3(4.5f, G, 5f), new Vector3(11.5f, G, 4f), new Vector3(6.5f, G, 12.8f), new Vector3(16f, G, 9.6f), new Vector3(21f, G, 9.6f),
                new Vector3(22f, G, 12.5f), new Vector3(7f, G, 16f), new Vector3(7f, G, 22f),
                new Vector3(3f, U, 7.5f), new Vector3(11f, U, 7.5f), new Vector3(19f, U, 7.6f), new Vector3(3f, U, 2.5f), new Vector3(10f, U, 3f),
                new Vector3(10f, U, 11.5f), new Vector3(18.5f, U, 11f), new Vector3(6f, U, 18f), new Vector3(7f, U, 12f), new Vector3(14f, U, 11.5f),
                new Vector3(12f, G, -8f), new Vector3(4f, G, -10f), new Vector3(20f, G, -10f), new Vector3(31f, G, 21f), new Vector3(8f, G, 30f),
                new Vector3(-7.5f, G, -13f), new Vector3(-5f, G, 8f), new Vector3(35f, G, 5f)
            };
            // the thing below: starts in the basement storage room
            var cr = EnemyRig(root, "Crawler", "CrawlerAI", new Vector3(10.8f, B, 4.6f), 0f, 0.8f, 0.35f, 0.9f);
            cr.GetComponent<NavMeshAgent>().radius = 0.3f;
            var crawler = cr.AddComponent<HH.Crawler>();
            if (MixamoSetup.Computed.TryGetValue("CrawlerAI/Crawl", out var ccrawl)) crawler.crawlSpeed = ccrawl;
            if (MixamoSetup.Computed.TryGetValue("CrawlerAI/Run", out var crush)) crawler.rushSpeed = crush;
            crawler.anim = cr.GetComponentInChildren<Animator>();
            crawler.sleepSpot = Marker(root, "Crawler_SleepSpot", new Vector3(8.6f, B + 0.05f, 22.8f), 180f);
            crawler.waypoints = new[]   // patrol route, in order
            {
                new Vector3(19.5f, B, 9.6f),   // storage
                new Vector3(18.5f, B, 6.6f),   // through the door into the boiler room
                new Vector3(16.5f, B, 2.6f),   // past the valves
                new Vector3(12.2f, B, 3.0f),   // coal room
                new Vector3(11.2f, B, 7.7f),   // laundry
                new Vector3(9.2f, B, 10.6f),   // laundry, past the sheets
                new Vector3(9.0f, B, 16.0f),   // wine cellar door
                new Vector3(4.0f, B, 17.8f),   // first aisle
                new Vector3(4.0f, B, 20.2f),   // second aisle
                new Vector3(8.6f, B, 22.6f),   // back corner
                new Vector3(9.0f, B, 15.5f),   // out again
                new Vector3(9.2f, B, 10.6f),   // laundry
                new Vector3(15.0f, B, 10.0f),  // back into storage
            };
        }

        static T GetOrAdd<T>(GameObject g) where T : Component { var c = g.GetComponent<T>(); return c ? c : g.AddComponent<T>(); }

        static void IgnoreForNav(GameObject g)
        {
            var m = GetOrAdd<NavMeshModifier>(g);
            m.ignoreFromBuild = true;
        }

        /// <summary>One walkable mesh for both enemies. Moving things are left out; locked doors and the flood carve it at run time.</summary>
        static void BakeNavMesh()
        {
            foreach (var d in Object.FindObjectsByType<HH.Door>(FindObjectsInactive.Include))
            {
                IgnoreForNav(d.gameObject);
                var panel = d.transform.Find("Panel");
                var ob = GetOrAdd<NavMeshObstacle>(d.gameObject);
                ob.shape = NavMeshObstacleShape.Box; ob.carving = true;
                if (panel) { ob.center = panel.localPosition; ob.size = new Vector3(Mathf.Abs(panel.localScale.x), Mathf.Abs(panel.localScale.y), 0.4f); }
                ob.enabled = d.isLocked;
            }
            foreach (var b in Object.FindObjectsByType<HH.Blocker>(FindObjectsInactive.Include))
            {
                IgnoreForNav(b.gameObject);
                var ob = GetOrAdd<NavMeshObstacle>(b.gameObject);
                ob.shape = NavMeshObstacleShape.Box; ob.carving = true; ob.center = Vector3.zero; ob.size = Vector3.one;
            }
            foreach (var p in Object.FindObjectsByType<HH.ItemPickup>(FindObjectsInactive.Include)) IgnoreForNav(p.gameObject);
            foreach (var p in Object.FindObjectsByType<HH.NotePickup>(FindObjectsInactive.Include)) IgnoreForNav(p.gameObject);
            foreach (var p in Object.FindObjectsByType<HH.LootBox>(FindObjectsInactive.Include)) IgnoreForNav(p.gameObject);
            foreach (var p in Object.FindObjectsByType<HH.Chaser>(FindObjectsInactive.Include)) IgnoreForNav(p.gameObject);
            foreach (var p in Object.FindObjectsByType<HH.Crawler>(FindObjectsInactive.Include)) IgnoreForNav(p.gameObject);
            var player = Object.FindAnyObjectByType<HH.PlayerController>(); if (player) IgnoreForNav(player.gameObject);

            // enemy size for the bake: 0.3 m radius, so 1.0-1.3 m doorways stay open (the default 0.5 m closes them)
            var nav = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
            nav.FindProperty("m_Settings.Array.data[0].agentRadius").floatValue = 0.3f;
            nav.FindProperty("m_Settings.Array.data[0].agentHeight").floatValue = 1.8f;
            nav.FindProperty("m_Settings.Array.data[0].agentClimb").floatValue = 0.45f;
            nav.ApplyModifiedPropertiesWithoutUndo();

            var go = new GameObject("NavMesh");
            // the cellar stairs are "area 2": neither enemy may use them (the chaser never goes down, the crawler never comes up)
            var stairs = new GameObject("NoEnemies_CellarStairs"); stairs.transform.SetParent(go.transform, false);
            var vol = stairs.AddComponent<NavMeshModifierVolume>();
            vol.center = new Vector3(17f, -2f, 12.55f); vol.size = new Vector3(6.4f, 4.6f, 2.5f); vol.area = 2;
            var surf = go.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.All;
            surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = ~(1 << 2);
            surf.overrideVoxelSize = true; surf.voxelSize = 0.08f;
            surf.BuildNavMesh();
            string path = "Assets/_Project/Scenes/HorrorHouse_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surf.navMeshData, path);
            Debug.Log("[HH] NavMesh baked");
        }

        // ===================================================================== outside dressing, garden hut, corner lamps
        const string NatureDir = "Assets/_Project/ThirdParty/Quaternius_Nature";

        static GameObject Nature(Transform parent, string model, Vector3 pos, float yaw, float scale, float trunkRadius = 0f)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{NatureDir}/{model}.fbx");
            if (!src) { Debug.LogError("[HHBuilder] missing nature model " + model); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);   // Blender FBX: Z-up
            go.transform.localScale *= scale;
            // the pack's texture files were not in the download: give each part a plain colour by its material name
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] ? mats[i].name : "";
                    mats[i] = n.Contains("Bark") ? Mat("Nature_Bark", new Color(0.2f, 0.15f, 0.11f))
                            : n.Contains("Pine") || (n.Contains("Leaves") && model.StartsWith("Pine")) ? Mat("Nature_PineLeaves", new Color(0.09f, 0.18f, 0.11f))
                            : n.Contains("Leaves") ? Mat("Nature_Leaves", new Color(0.13f, 0.23f, 0.1f))
                            : n.Contains("Rock") ? Mat("Nature_Rock", new Color(0.33f, 0.32f, 0.31f))
                            : n.Contains("Flower") ? Mat(i == 0 && mats.Length > 1 ? "Nature_Leaves" : "Nature_Flowers", i == 0 && mats.Length > 1 ? new Color(0.13f, 0.23f, 0.1f) : new Color(0.55f, 0.2f, 0.35f))
                            : Mat("Nature_Grass", new Color(0.17f, 0.28f, 0.12f));
                }
                r.sharedMaterials = mats;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            if (trunkRadius > 0f)
            {
                var trunk = new GameObject("Trunk"); trunk.transform.SetParent(parent, false); trunk.transform.position = pos + Vector3.up * 1.5f;
                var cc = trunk.AddComponent<CapsuleCollider>(); cc.radius = trunkRadius; cc.height = 3f;
            }
            return go;
        }

        /// <summary>True where nothing may be planted: house, porch, path, greenhouse, shed, well, hut, gate.</summary>
        static bool Blocked(float x, float z, float m)
        {
            bool In(float x0, float x1, float z0, float z1) => x > x0 - m && x < x1 + m && z > z0 - m && z < z1 + m;
            return In(-1f, 25f, -4f, 25f) || In(9.5f, 14.5f, -18f, -3f) || In(25f, 37f, 23f, 33f) || In(-11f, -4f, -12f, -5f)
                || In(-10.5f, -5.5f, 9.5f, 14.5f) || In(-13.5f, -8.5f, 0.5f, 5.5f) || In(8f, 16f, -18.5f, -14f)
                || x < WallX0 + 1f || x > WallX1 - 1f || z < WallZ0 + 1f || z > WallZ1 - 1f;
        }

        static void OutsideDressing(Transform p)
        {
            var root = Child(p, "Garden");
            var rng = new System.Random(2026);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            string Pick(params string[] s) => s[rng.Next(s.Length)];

            // trees: mostly near the boundary wall, a few in the open
            for (int i = 0, placed = 0; i < 400 && placed < 30; i++)
            {
                float x = R(WallX0 + 2f, WallX1 - 2f), z = R(WallZ0 + 2f, WallZ1 - 2f);
                float toWall = Mathf.Min(x - WallX0, WallX1 - x, z - WallZ0, WallZ1 - z);
                if (Blocked(x, z, 3f) || (toWall > 7f && rng.NextDouble() > 0.15)) continue;
                bool pine = rng.NextDouble() < 0.3;
                Nature(root, pine ? Pick("PineTree_1", "PineTree_3") : Pick("DeadTree_1", "DeadTree_2", "DeadTree_3", "DeadTree_6"), new Vector3(x, G, z), R(0f, 360f), R(0.9f, 1.3f), 0.35f);
                placed++;
            }
            for (int i = 0, placed = 0; i < 300 && placed < 18; i++)
            {
                float x = R(WallX0, WallX1), z = R(WallZ0, WallZ1);
                if (Blocked(x, z, 1.5f)) continue;
                Nature(root, Pick("Rock_1", "Rock_2", "Rock_3"), new Vector3(x, G - 0.05f, z), R(0f, 360f), R(0.5f, 1.3f));
                placed++;
            }
            for (int i = 0, placed = 0; i < 600 && placed < 32; i++)
            {
                float x = R(WallX0, WallX1), z = R(WallZ0, WallZ1);
                if (Blocked(x, z, 1f)) continue;
                Nature(root, Pick("Bush", "Bush_Small", "Bush_Flowers"), new Vector3(x, G, z), R(0f, 360f), R(0.8f, 1.3f));
                placed++;
            }
            for (int i = 0, placed = 0; i < 1500 && placed < 230; i++)
            {
                float x = R(WallX0, WallX1), z = R(WallZ0, WallZ1);
                if (Blocked(x, z, 0.3f)) continue;
                Nature(root, Pick("Grass_Large", "Grass_Small", "Grass_Small"), new Vector3(x, G, z), R(0f, 360f), R(0.8f, 1.5f));
                placed++;
            }
            // flower beds along the front of the house
            for (float x = 0.6f; x < 24f; x += R(0.8f, 1.6f))
            {
                if (x > 5.5f && x < 18.5f) continue;   // porch
                Nature(root, Pick("Flower_2_Clump", "Flower_3_Clump", "Plant_1"), new Vector3(x, G, R(-1.2f, -0.6f)), R(0f, 360f), R(0.7f, 1.1f));
            }
            // the straight path: stone edging, bushes and grass on both sides
            var edge = Mat("Path_Edge", new Color(0.35f, 0.33f, 0.3f));
            Box(root, "PathEdge_W", new Vector3(10.85f, G + 0.05f, -10.8f), new Vector3(0.18f, 0.12f, 14.4f), edge, false);
            Box(root, "PathEdge_E", new Vector3(13.15f, G + 0.05f, -10.8f), new Vector3(0.18f, 0.12f, 14.4f), edge, false);
            for (float z = -16.5f; z < -3.5f; z += 2.2f)
            {
                Nature(root, Pick("Bush_Small", "Bush_Flowers", "Bush_Small"), new Vector3(9.6f, G, z + R(-0.3f, 0.3f)), R(0f, 360f), R(0.7f, 1f));
                if (Mathf.Abs(z + 7f) > 1f && Mathf.Abs(z + 13f) > 1f)
                    Nature(root, Pick("Bush_Small", "Bush_Flowers", "Bush_Small"), new Vector3(14.6f, G, z + 1.1f + R(-0.3f, 0.3f)), R(0f, 360f), R(0.7f, 1f));
                for (int k = 0; k < 3; k++)
                {
                    Nature(root, "Grass_Small", new Vector3(R(10.2f, 10.7f), G, z + R(0f, 2.2f)), R(0f, 360f), R(0.8f, 1.2f));
                    Nature(root, "Grass_Small", new Vector3(R(13.3f, 13.8f), G, z + R(0f, 2.2f)), R(0f, 360f), R(0.8f, 1.2f));
                }
            }
            // the road outside the gate (where the escape leads)
            var road = Mat("Road_Asphalt", new Color(0.2f, 0.2f, 0.21f));
            Box(root, "Road", new Vector3(13f, G + 0.012f, -22f), new Vector3(106f, 0.04f, 5f), road, false);
            Box(root, "Road_Driveway", new Vector3(12f, G + 0.01f, -19.2f), new Vector3(3.2f, 0.04f, 2.6f), Mat("Path_Stone", new Color(0.3f, 0.3f, 0.3f)), false);
            var line = Mat("Road_Line", new Color(0.65f, 0.62f, 0.5f));
            for (float x = -38f; x < 64f; x += 4f) Box(root, "Road_Line", new Vector3(x, G + 0.035f, -22f), new Vector3(1.6f, 0.005f, 0.12f), line, false);
            // two lamps on the front corners of the house (always on, need no power)
            foreach (var x in new[] { 0.2f, 23.8f })
            {
                var lamp = new GameObject("HouseCornerLamp"); lamp.transform.SetParent(root, false);
                lamp.transform.SetPositionAndRotation(new Vector3(x, 3.1f, -0.35f), Quaternion.Euler(70f, 180f, 0f));
                var l = lamp.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 75f; l.range = 9f; l.intensity = 2.2f; l.color = new Color(1f, 0.78f, 0.5f); l.shadows = LightShadows.None;
                lamp.AddComponent<HH.FlickerLight>();
                Deco(root, "HouseCornerLamp_Bulb", PrimitiveType.Sphere, new Vector3(x, 3.1f, -0.2f), Vector3.one * 0.16f, LampGlow());
                Deco(root, "HouseCornerLamp_Arm", PrimitiveType.Cube, new Vector3(x, 3.22f, -0.12f), new Vector3(0.05f, 0.05f, 0.25f), Metal);
            }
        }

        static Material LampGlow()
        {
            var m = Mat("Lamp_Glow", new Color(1f, 0.85f, 0.55f));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(2.2f, 1.6f, 0.8f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }

        /// <summary>Small garden hut west of the house: a safe room with a hiding cupboard and a lantern that is always lit.</summary>
        static void GardenHut(Transform p)
        {
            var hut = Child(p, "GardenHut");
            var planks = Mat("Shed_Planks", new Color(0.26f, 0.2f, 0.15f));
            float x0 = -12.8f, x1 = -9.2f, z0 = 1.2f, z1 = 4.8f;
            Floor(hut, "Floor_Hut", x0, x1, z0, z1, G + 0.02f, planks);
            Wall(hut, "Hut_W", x0, z0, x0, z1, G, planks, 2.6f);
            Wall(hut, "Hut_E", x1, z0, x1, z1, G, planks, 2.6f, Opening(3f, 1.1f, 2.2f));
            Wall(hut, "Hut_S", x0 - 0.1f, z0, x1 + 0.1f, z0, G, planks, 2.6f);
            Wall(hut, "Hut_N", x0 - 0.1f, z1, x1 + 0.1f, z1, G, planks, 2.6f);
            Box(hut, "Hut_Roof", new Vector3((x0 + x1) / 2f, G + 2.72f, (z0 + z1) / 2f), new Vector3(4.3f, 0.15f, 4.3f), Mat("Roof_Tiles", new Color(0.18f, 0.12f, 0.11f)));
            Wardrobe(hut, "Hide_Hut", new Vector3(-12.45f, G, 2.2f), 90f, "Hide in the hut cupboard");
            Box(hut, "Hut_Bench", new Vector3(-10.2f, G + 0.25f, 4.4f), new Vector3(1.6f, 0.5f, 0.5f), PropWood);
            var lantern = new GameObject("Hut_Lantern"); lantern.transform.SetParent(hut, false); lantern.transform.position = new Vector3(-11f, G + 2.2f, 3f);
            var l = lantern.AddComponent<Light>(); l.type = LightType.Point; l.range = 5f; l.intensity = 1.4f; l.color = new Color(1f, 0.75f, 0.45f); l.shadows = LightShadows.None;
            lantern.AddComponent<HH.FlickerLight>().strength = 0.2f;
            Deco(hut, "Hut_LanternGlass", PrimitiveType.Cylinder, new Vector3(-11f, G + 2.2f, 3f), new Vector3(0.14f, 0.1f, 0.14f), LampGlow());
            SafeRoom(hut, "SafeRoom_Hut", x0, x1, z0, z1, G);
            Zone(hut, "Garden hut", x0, x1, z0, z1, G, 2.6f);
        }

        /// <summary>Old lamps in corners of the house: always on, some flicker. They break up the darkness.</summary>
        static void CornerLamps(Transform items)
        {
            var root = Child(items, "CornerLamps");
            var spots = new (Vector3 pos, Color c)[]
            {
                (new Vector3(14.6f, G + 2.9f, 7.6f), new Color(1f, 0.75f, 0.45f)),   // foyer
                (new Vector3(0.4f, G + 2.9f, 0.4f), new Color(1f, 0.72f, 0.42f)),    // living room
                (new Vector3(0.4f, G + 2.9f, 13.6f), new Color(1f, 0.72f, 0.42f)),   // dining room
                (new Vector3(16f, G + 2.9f, 7.6f), new Color(1f, 0.78f, 0.5f)),      // library
                (new Vector3(23.6f, G + 2.9f, 9.6f), new Color(1f, 0.7f, 0.4f)),     // ground corridor
                (new Vector3(0.4f, U + 2.9f, 7.4f), new Color(1f, 0.72f, 0.45f)),    // upper corridor west
                (new Vector3(21.6f, U + 2.9f, 7.4f), new Color(1f, 0.72f, 0.45f)),   // upper corridor east
                (new Vector3(0.4f, U + 2.9f, 20.6f), new Color(1f, 0.7f, 0.5f)),     // master bedroom
                (new Vector3(13.4f, B + 2.9f, 13.6f), new Color(0.9f, 0.55f, 0.35f)),// basement storage
                (new Vector3(13.4f, B + 2.9f, 0.4f), new Color(0.95f, 0.45f, 0.3f)), // boiler room
                (new Vector3(9.6f, B + 2.9f, 23.6f), new Color(0.9f, 0.55f, 0.35f)), // wine cellar
            };
            foreach (var (pos, c) in spots)
            {
                var go = new GameObject("CornerLamp"); go.transform.SetParent(root, false); go.transform.position = pos;
                bool basement = pos.y < G - 1f;
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = basement ? 4f : 5.5f; l.intensity = basement ? 0.45f : 1.1f; l.color = c; l.shadows = LightShadows.None;
                go.AddComponent<HH.FlickerLight>();
                var bulb = Deco(root, "CornerLamp_Bulb", PrimitiveType.Sphere, pos, Vector3.one * 0.12f, LampGlow());
                go.AddComponent<HH.PoweredLight>().glow = bulb;   // off until the fuses are in
            }
        }

        // ===================================================================== distinct looks for every puzzle object
        static GameObject Deco(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static void HideRenderer(string name) { var g = GameObject.Find(name); if (g && g.TryGetComponent<Renderer>(out var r)) r.enabled = false; }

        static GameObject KitModel(Transform parent, string path, string name, Vector3 floorCenter, float targetWidth, float yaw, Material[] remap = null, System.Func<string, Material> byName = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!src) { Debug.LogError("[HHBuilder] missing " + path); return null; }
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src, root);
            var rs = inst.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float s = targetWidth / Mathf.Max(0.001f, b.size.x);
            inst.transform.localScale *= s;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            root.SetPositionAndRotation(floorCenter, Quaternion.Euler(0f, yaw, 0f));
            if (byName != null)
                foreach (var r in rs)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) { var m = byName(mats[i] ? mats[i].name : ""); if (m) mats[i] = m; }
                    r.sharedMaterials = mats;
                }
            else if (remap != null)
                foreach (var r in rs)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = remap[Mathf.Min(i, remap.Length - 1)];
                    r.sharedMaterials = mats;
                }
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return root.gameObject;
        }

        static void DistinctLooks(Transform root)
        {
            var looks = Child(root, "Looks");
            var brass = Mat("Prop_Brass", new Color(0.7f, 0.55f, 0.25f));
            var black = Mat("Prop_Black", new Color(0.05f, 0.05f, 0.05f));

            // Fuse box: grey metal cabinet with yellow/black hazard stripes and a big lever
            {
                var hazardY = Mat("Prop_HazardYellow", new Color(0.85f, 0.7f, 0.1f));
                for (int i = 0; i < 6; i++)
                    Deco(looks, "Fuse_Hazard", PrimitiveType.Cube, new Vector3(23.73f, B + 2.12f, 10.22f + i * 0.11f), new Vector3(0.02f, 0.08f, 0.055f), i % 2 == 0 ? hazardY : black, new Vector3(45f, 0f, 0f));
                Deco(looks, "Fuse_LeverBase", PrimitiveType.Cube, new Vector3(23.72f, B + 1.3f, 10.5f), new Vector3(0.04f, 0.12f, 0.12f), Metal);
                Deco(looks, "Fuse_Lever", PrimitiveType.Cylinder, new Vector3(23.66f, B + 1.36f, 10.5f), new Vector3(0.025f, 0.09f, 0.025f), Metal, new Vector3(0f, 0f, 60f));
                Deco(looks, "Fuse_LeverKnob", PrimitiveType.Sphere, new Vector3(23.58f, B + 1.41f, 10.5f), Vector3.one * 0.06f, Mat("Prop_RedKnob", new Color(0.6f, 0.08f, 0.06f)));
            }
            // Safe: dark green paint, brass handle wheel, hinges, feet
            {
                var green = Mat("Prop_SafeGreen", new Color(0.12f, 0.22f, 0.16f));
                var safe = GameObject.Find("PuzzleSpot_Safe"); if (safe) safe.GetComponent<Renderer>().sharedMaterial = green;
                var door = GameObject.Find("Safe_Door");
                if (door)
                {
                    door.transform.Find("Panel").GetComponent<Renderer>().sharedMaterial = green;
                    var wheel = Deco(door.transform, "Safe_Wheel", PrimitiveType.Cylinder, new Vector3(9.1f, U + 0.36f, 20.05f), new Vector3(0.16f, 0.01f, 0.16f), brass, new Vector3(0f, 0f, 90f));
                    for (int k = 0; k < 3; k++)
                        Deco(door.transform, "Safe_Spoke", PrimitiveType.Cube, new Vector3(9.09f, U + 0.36f, 20.05f), new Vector3(0.012f, 0.2f, 0.015f), brass, new Vector3(k * 60f, 0f, 0f));
                    Deco(door.transform, "Safe_Plate", PrimitiveType.Cube, new Vector3(9.11f, U + 0.86f, 20f), new Vector3(0.005f, 0.06f, 0.3f), brass);
                }
                foreach (var hz in new[] { 19.7f, 20.3f }) Deco(looks, "Safe_Hinge", PrimitiveType.Cylinder, new Vector3(9.13f, U + 0.5f + (hz - 20f), 19.62f), new Vector3(0.03f, 0.06f, 0.03f), black);
                foreach (var fx in new[] { 9.25f, 9.75f }) foreach (var fz in new[] { 19.7f, 20.3f })
                    Deco(looks, "Safe_Foot", PrimitiveType.Cube, new Vector3(fx, U + 0.02f, fz), new Vector3(0.08f, 0.04f, 0.08f), black);
            }
            // Grandfather clock: dark mahogany, crown on top, pendulum window, plinth
            {
                var mahog = Mat("Prop_Mahogany", new Color(0.22f, 0.09f, 0.05f));
                var clock = GameObject.Find("PuzzleSpot_GrandfatherClock"); if (clock) clock.GetComponent<Renderer>().sharedMaterial = mahog;
                Deco(looks, "Clock_Crown", PrimitiveType.Cube, new Vector3(15.5f, G + 2.38f, 0.47f), new Vector3(0.8f, 0.14f, 0.5f), mahog);
                Deco(looks, "Clock_CrownTop", PrimitiveType.Cylinder, new Vector3(15.5f, G + 2.47f, 0.47f), new Vector3(0.5f, 0.04f, 0.12f), mahog, new Vector3(90f, 0f, 0f));
                Deco(looks, "Clock_Plinth", PrimitiveType.Cube, new Vector3(15.5f, G + 0.08f, 0.47f), new Vector3(0.8f, 0.16f, 0.5f), mahog);
                Deco(looks, "Clock_Window", PrimitiveType.Cube, new Vector3(15.5f, G + 0.95f, 0.677f), new Vector3(0.36f, 0.85f, 0.01f), black);
                Deco(looks, "Clock_PendulumRod", PrimitiveType.Cube, new Vector3(15.5f, G + 1.05f, 0.685f), new Vector3(0.015f, 0.55f, 0.005f), brass);
                Deco(looks, "Clock_PendulumBob", PrimitiveType.Cylinder, new Vector3(15.5f, G + 0.74f, 0.688f), new Vector3(0.13f, 0.005f, 0.13f), brass, new Vector3(90f, 0f, 0f));
            }
            // Weapon cabinet: barred door, so the poker can be seen inside (an invisible panel still blocks reaching in)
            {
                var door = GameObject.Find("Door_WeaponCabinet");
                if (door)
                {
                    var panel = door.transform.Find("Panel");
                    panel.GetComponent<Renderer>().enabled = false;
                    var p = panel.position; var sc = panel.localScale;
                    Deco(door.transform, "Rail_Top", PrimitiveType.Cube, p + Vector3.up * (sc.y / 2f - 0.06f), new Vector3(sc.x, 0.12f, 0.05f), PropWood);
                    Deco(door.transform, "Rail_Bottom", PrimitiveType.Cube, p - Vector3.up * (sc.y / 2f - 0.15f), new Vector3(sc.x, 0.3f, 0.05f), PropWood);
                    Deco(door.transform, "Rail_Left", PrimitiveType.Cube, p - Vector3.right * (sc.x / 2f - 0.05f), new Vector3(0.1f, sc.y, 0.05f), PropWood);
                    Deco(door.transform, "Rail_Right", PrimitiveType.Cube, p + Vector3.right * (sc.x / 2f - 0.05f), new Vector3(0.1f, sc.y, 0.05f), PropWood);
                    for (int k = -2; k <= 2; k++)
                        Deco(door.transform, "Bar", PrimitiveType.Cylinder, p + Vector3.right * (k * 0.14f) + Vector3.up * 0.09f, new Vector3(0.018f, (sc.y - 0.42f) / 2f, 0.018f), black);
                    Deco(door.transform, "Lock", PrimitiveType.Cube, p + Vector3.right * (sc.x / 2f - 0.05f) + Vector3.forward * -0.035f, new Vector3(0.06f, 0.09f, 0.03f), brass);
                }
            }
            // Bathroom cabinet: mirror door with a red cross
            {
                var cabDoor = GameObject.Find("Fuse_BathroomCabinet/Door");
                if (cabDoor)
                {
                    Deco(cabDoor.transform, "Mirror", PrimitiveType.Cube, new Vector3(3.666f, U + 1.45f, 11.5f), new Vector3(0.005f, 0.4f, 0.37f), Mat("Prop_Mirror", new Color(0.55f, 0.6f, 0.62f)));
                    var red = Mat("Prop_RedCross", new Color(0.7f, 0.08f, 0.06f));
                    Deco(cabDoor.transform, "Cross_V", PrimitiveType.Cube, new Vector3(3.662f, U + 1.57f, 11.5f), new Vector3(0.004f, 0.09f, 0.03f), red);
                    Deco(cabDoor.transform, "Cross_H", PrimitiveType.Cube, new Vector3(3.662f, U + 1.57f, 11.5f), new Vector3(0.004f, 0.03f, 0.09f), red);
                }
            }
            // Toolbox: handle on the lid
            {
                var lid = GameObject.Find("Fuse_MudroomToolbox/Lid");
                if (lid) Deco(lid.transform, "Handle", PrimitiveType.Cube, new Vector3(7.55f, G + 1.1f, 23.55f), new Vector3(0.22f, 0.025f, 0.03f), black);
            }
            // Study desk: legs and a dark top
            {
                var desk = GameObject.Find("Study_Desk");
                if (desk) desk.GetComponent<Renderer>().sharedMaterial = Mat("Prop_Walnut", new Color(0.18f, 0.11f, 0.07f));
            }
            // His food bowl: a big dented metal pot (Quaternius, CC0)
            {
                HideRenderer("Chaser_FoodBowl");
                KitModel(looks, ItemModelBuilder.Kit + "/Models/Pot_1.fbx", "Chaser_FoodBowl_Model", new Vector3(0.9f, G, 13.2f), 0.62f, 0f,
                    new[] { ItemModelBuilder.TrimMat("M_Pot_Dark", "T_Trim_Metal", new Color(0.45f, 0.42f, 0.4f), 0.35f, 0.8f) });
            }
            // Piano: real model (v_freshlybaked, Sketchfab, CC-BY 4.0), the stickered keys stay in front
            {
                HideRenderer("PuzzleSpot_Piano");
                var pb = Mat("Prop_PianoBlack", new Color(0.06f, 0.05f, 0.05f));
                var felt = Mat("Prop_PianoFelt", new Color(0.45f, 0.08f, 0.07f)); var ivory = Mat("Prop_Ivory", new Color(0.85f, 0.83f, 0.76f));
                KitModel(looks, "Assets/_Project/ThirdParty/Sketchfab_Piano/piano.fbx", "Piano_Model", new Vector3(20.2f, U, 0.5f), 1.6f, 0f, null,
                    n => n.StartsWith("red") ? felt : n.StartsWith("white") ? ivory : n.StartsWith("gold") ? brass : pb);
            }
        }

        // ===================================================================== True ending (harder): shrine door with 3 locks
        // Chain: fuses (power) + valve wheel (storeroom) + valves -> cellar drains
        //        portraits -> clock & books -> secret stairs: crank handle;  bucket (wine cellar) + crank -> well winch -> WELL key
        //        watering can (laundry) + rain barrel -> 6 planters -> potting table drawer: GREENHOUSE key; tags -> shed code -> SHED key
        //        attic key (from the chaser) -> attic: relic.  3 keys -> shrine door -> relic on the altar.
        static void BuildTrueEnding(Transform items)
        {
            var root = Child(items, "TrueEnding");
            var iron = Mat("Prop_Iron", new Color(0.16f, 0.16f, 0.17f));
            var brass = Mat("Prop_Brass", new Color(0.7f, 0.55f, 0.25f));

            // --- Shrine door: locked by 3 locks (GREENHOUSE, SHED, WELL)
            var shrineDoor = GameObject.Find("Door_Shrine").GetComponent<HH.Door>();
            shrineDoor.isLocked = true;
            shrineDoor.lockedMessage = "Three iron locks hold the shrine door shut: GREENHOUSE, SHED and WELL.";
            var locksGo = new GameObject("ShrineLocks"); locksGo.transform.SetParent(root, false); locksGo.transform.position = new Vector3(4f, B + 1.3f, 3.2f);
            var locks = locksGo.AddComponent<HH.GateLocks>();
            locks.isGate = false;
            locks.leaves = new[] { shrineDoor };
            locks.openMessage = "The last lock falls. The shrine door creaks open.";
            locks.openSound = "gate_open";
            var defs = new[] {
                ("greenhouse_key", "Greenhouse key", "GREENHOUSE", new Color(0.25f, 0.45f, 0.25f), 1.7f),
                ("shed_key", "Shed key", "SHED", new Color(0.45f, 0.3f, 0.18f), 1.3f),
                ("well_key", "Well key", "WELL", new Color(0.25f, 0.35f, 0.5f), 0.9f) };
            var parts = new List<HH.GateLockPart>();
            foreach (var (id, nm, mark, col, h) in defs)
            {
                var pg = new GameObject("ShrineLock_" + mark); pg.transform.SetParent(locksGo.transform, false);
                Vector3 c = new Vector3(4.25f, B + h, 3.13f);
                pg.transform.position = c;
                var bc = pg.AddComponent<BoxCollider>(); bc.size = new Vector3(0.42f, 0.3f, 0.2f);
                Box(pg.transform, "Plate", c, new Vector3(0.34f, 0.24f, 0.05f), iron, false);
                Box(pg.transform, "Band", c + new Vector3(0f, 0.08f, 0.027f), new Vector3(0.34f, 0.06f, 0.005f), Mat("Lock_" + mark, col), false);
                Box(pg.transform, "Keyhole", c + new Vector3(0f, -0.04f, 0.028f), new Vector3(0.025f, 0.06f, 0.005f), Mat("Black", Color.black), false);
                Box(pg.transform, "Hasp", c + new Vector3(-0.24f, 0f, 0f), new Vector3(0.16f, 0.05f, 0.04f), iron, false);
                Label3D(pg.transform, "Mark", mark, c + new Vector3(0f, 0.08f, 0.032f), Vector3.forward, 0.035f, new Color(0.95f, 0.92f, 0.85f));
                var part = pg.AddComponent<HH.GateLockPart>();
                part.kind = HH.GateLockPart.Kind.Item; part.gate = locks;
                part.itemId = id; part.itemName = nm; part.lockName = mark; part.lockedInFreedom = true;
                part.hideWhenOpen = new[] { pg };
                parts.Add(part);
            }
            locks.parts = parts.ToArray();

            // --- GREENHOUSE key: potting table drawer, opens when all 6 plants have grown
            var table = new GameObject("PottingTable").transform; table.SetParent(root, false); table.position = new Vector3(26.55f, G, 28f);
            Box(table, "Top", new Vector3(26.55f, G + 0.86f, 28f), new Vector3(0.8f, 0.08f, 1.8f), PropWood);
            foreach (var lz in new[] { -0.8f, 0.8f }) foreach (var lx in new[] { -0.32f, 0.32f })
                Box(table, "Leg", new Vector3(26.55f + lx, G + 0.41f, 28f + lz), new Vector3(0.07f, 0.82f, 0.07f), PropWood, false);
            Box(table, "DrawerBody", new Vector3(26.55f, G + 0.72f, 28f), new Vector3(0.74f, 0.2f, 0.8f), PropWood, false);
            Cylinder(table, "Pot_A", new Vector3(26.5f, G + 0.98f, 27.4f), new Vector3(0.22f, 0.1f, 0.22f), Mat("Prop_Terracotta", new Color(0.55f, 0.3f, 0.2f)));
            Cylinder(table, "Pot_B", new Vector3(26.6f, G + 0.98f, 28.7f), new Vector3(0.18f, 0.08f, 0.18f), Mat("Prop_Terracotta", new Color(0.55f, 0.3f, 0.2f)));
            var drawer = Drawer(root, "GreenhouseDrawer", new Vector3(26.95f, G + 0.72f, 28f), Vector3.right, 0.6f,
                "greenhouse_key", "Greenhouse key", "The drawer slides open. A green-brass key: GREENHOUSE.", "potting table drawer");
            drawer.requiredFlag = HH.GameFlags.PlantsGrown;
            drawer.lockedPrompt = "The potting table drawer is jammed shut.";

            // --- SHED key: rusty toolbox on the shed workbench (behind the 4-number padlock)
            KeyTin(root, "ShedToolbox", new Vector3(-8.7f, G + 0.9f, -6.6f), "shed_key", "Shed key",
                "Under the rags in the toolbox: an iron key stamped SHED.", "rusty toolbox", Mat("Prop_RustBox", new Color(0.45f, 0.22f, 0.12f)));

            // --- WELL key: the well winch. Crank handle at the top of the secret stairs, bucket in the wine cellar.
            ModelPickup(root, "Pickup_CrankHandle", HH.WellWinch.CrankId, "Crank handle", "A bent iron crank handle. It fits a winch.", new Vector3(23.6f, U + 0.01f, 1.25f), false);
            var w = new GameObject("WellWinch").transform; w.SetParent(root, false);
            w.SetPositionAndRotation(new Vector3(-8f, G + 1.9f, 12f), Quaternion.identity);
            var wc = w.gameObject.AddComponent<BoxCollider>(); wc.center = new Vector3(0f, -0.2f, 1.35f); wc.size = new Vector3(1.0f, 1.3f, 0.8f);
            var drum = LPart(w, "Drum", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.26f, 1.45f, 0.26f), PropWood, new Vector3(90f, 0f, 0f)).transform;
            var crank = new GameObject("CrankVisual"); crank.transform.SetParent(w, false);
            LPart(crank.transform, "Arm", PrimitiveType.Cube, new Vector3(0f, -0.16f, 1.68f), new Vector3(0.05f, 0.34f, 0.05f), iron);
            LPart(crank.transform, "Grip", PrimitiveType.Cylinder, new Vector3(0f, -0.32f, 1.78f), new Vector3(0.05f, 0.1f, 0.05f), PropWood, new Vector3(90f, 0f, 0f));
            var bucketV = new GameObject("BucketVisual"); bucketV.transform.SetParent(w, false); bucketV.transform.localPosition = new Vector3(0f, -0.65f, 0f);
            LPart(bucketV.transform, "Body", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), Metal);
            LPart(bucketV.transform, "Rope", PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(0.02f, 0.24f, 0.02f), Mat("Prop_Rope", new Color(0.5f, 0.42f, 0.3f)));
            var keySpot = Marker(w, "WellKeySpot", new Vector3(-6.72f, G + 1.03f, 12f), 0f);
            var winch = w.gameObject.AddComponent<HH.WellWinch>();
            winch.crankVisual = crank; winch.bucketVisual = bucketV; winch.drum = drum; winch.keySpot = keySpot;
            HideRenderer("Well_Bucket");

            // bucket: wine cellar, against the north wall
            var bucket = BigItem(root, "Pickup_Bucket", new Vector3(6.0f, B, 23.4f), 0f, HH.WellWinch.BucketId, "Bucket",
                "An old tin bucket. It takes my hand.", new Vector3(0.35f, -0.5f, 0.6f), new Vector3(0f, 0f, 0f), new Vector3(0.4f, 0.4f, 0.4f), new Vector3(0f, 0.18f, 0f));
            LPart(bucket, "Body", PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0f), new Vector3(0.32f, 0.16f, 0.32f), Metal);
            LPart(bucket, "Rim", PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.34f, 0.01f, 0.34f), iron);
            LPart(bucket, "Handle", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(0.32f, 0.02f, 0.02f), iron);
            LPart(bucket, "HandleL", PrimitiveType.Cube, new Vector3(-0.16f, 0.37f, 0f), new Vector3(0.02f, 0.1f, 0.02f), iron);
            LPart(bucket, "HandleR", PrimitiveType.Cube, new Vector3(0.16f, 0.37f, 0f), new Vector3(0.02f, 0.1f, 0.02f), iron);

            // --- the middle boiler valve has lost its wheel: it is on a crate in the upstairs storeroom
            var boiler = Object.FindFirstObjectByType<HH.BoilerValves>();
            if (boiler && boiler.valves.Length > 1) boiler.valves[1].missingWheel = true;
            Box(root, "Storeroom_Crate", new Vector3(23.3f, U + 0.35f, 13.3f), new Vector3(0.8f, 0.7f, 0.8f), PropWood);
            ModelPickup(root, "Pickup_ValveWheel", HH.Valve.WheelId, "Valve wheel", "A red iron valve wheel. One of the boiler valves is missing one.", new Vector3(23.3f, U + 0.71f, 13.3f), false);

            // --- screwdriver (near the start) + two covers screwed shut
            ModelPickup(root, "Pickup_Screwdriver", HH.ScrewCover.ToolId, "Screwdriver", "A screwdriver. Some things here are screwed shut.", new Vector3(5.55f, G + 0.81f, 16.85f), false);
            var screwMat = Mat("Prop_Screw", new Color(0.6f, 0.6f, 0.62f));
            HH.ScrewCover MakeCover(string name, string what, Vector3 c, Vector3 size, Material m, Vector3[] screwOffsets, string flag, Vector3 lift, string done)
            {
                var g = Box(root, name, c, size, m);
                var sc = g.AddComponent<HH.ScrewCover>();
                sc.what = what; sc.flagOnOpen = flag; sc.liftTo = lift; sc.doneMessage = done;
                var list = new List<Transform>();
                foreach (var o in screwOffsets)
                {
                    var sg = Deco(g.transform, "Screw", PrimitiveType.Cylinder, c + o, new Vector3(0.035f, 0.012f, 0.035f), screwMat);
                    list.Add(sg.transform);
                }
                sc.screws = list.ToArray();
                return sc;
            }
            float ky = U + 0.9f;
            MakeCover("Piano_KeyCover", "key cover", new Vector3(20.2f, ky, 1.05f), new Vector3(1.55f, 0.04f, 0.34f), Mat("Prop_PianoBlack", new Color(0.06f, 0.05f, 0.05f)),
                new[] { new Vector3(-0.7f, 0.025f, -0.12f), new Vector3(0.7f, 0.025f, -0.12f), new Vector3(-0.7f, 0.025f, 0.12f), new Vector3(0.7f, 0.025f, 0.12f) },
                "", new Vector3(0f, 0.35f, -0.2f), "The key cover comes off. The keys underneath have coloured stickers.");
            var lid = MakeCover("Well_Lid", "well lid", new Vector3(-8f, G + 1.04f, 12f), new Vector3(2.75f, 0.05f, 2.75f), Mat("Prop_LidWood", new Color(0.3f, 0.22f, 0.14f)),
                new[] { new Vector3(1.15f, 0.03f, 0f), new Vector3(-1.15f, 0.03f, 0f), new Vector3(0f, 0.03f, 1.15f), new Vector3(0f, 0.03f, -1.15f) },
                HH.GameFlags.WellOpen, new Vector3(0f, 0.5f, 0f), "The lid comes off the well. Cold air rises from below.");
            foreach (var bz in new[] { -0.6f, 0f, 0.6f })
                Deco(lid.transform, "Lid_Plank", PrimitiveType.Cube, new Vector3(-8f, G + 1.068f, 12f + bz), new Vector3(2.7f, 0.006f, 0.04f), Mat("Black", Color.black));

            // the safe: dark inside and the gate key lying in the opening once it opens
            Physics.SyncTransforms();
            var safe = Object.FindFirstObjectByType<HH.SafeLock>();
            if (safe)
            {
                var sb = safe.GetComponent<Collider>().bounds;
                var inside = Box(root, "Safe_Interior", new Vector3(sb.min.x - 0.004f, sb.center.y, sb.center.z), new Vector3(0.008f, sb.size.y * 0.75f, sb.size.z * 0.75f), Mat("Black", Color.black), false);
                inside.SetActive(false);
                safe.interior = inside;
                safe.keySpot = Marker(root, "Safe_KeySpot", new Vector3(sb.min.x - 0.05f, sb.min.y + sb.size.y * 0.3f, sb.center.z), 90f);
            }

            // --- study: a hole in the floor down to the basement storage (loud: both enemies hear it)
            {
                var hole = new GameObject("StudyHole"); hole.transform.SetParent(root, false);
                hole.transform.position = new Vector3(20.65f, G - 0.25f, 11.6f);
                var tc = hole.AddComponent<BoxCollider>(); tc.isTrigger = true; tc.size = new Vector3(0.95f, 0.4f, 0.85f);
                hole.layer = 2;
                hole.AddComponent<HH.FloorHole>();
                var split = Mat("Prop_SplitWood", new Color(0.3f, 0.21f, 0.13f));
                var rim = new GameObject("StudyHole_Rim"); rim.transform.SetParent(root, false); rim.transform.position = new Vector3(20.65f, G, 11.6f);
                Box(rim.transform, "Plank_N", new Vector3(20.6f, G + 0.015f, 12.1f), new Vector3(1.1f, 0.03f, 0.12f), split).transform.rotation = Quaternion.Euler(0f, 6f, 4f);
                Box(rim.transform, "Plank_E", new Vector3(21.2f, G + 0.015f, 11.6f), new Vector3(0.12f, 0.03f, 0.95f), split).transform.rotation = Quaternion.Euler(-5f, -4f, 0f);
                Deco(rim.transform, "Splinter_A", PrimitiveType.Cube, new Vector3(20.5f, G - 0.05f, 12.02f), new Vector3(0.35f, 0.03f, 0.08f), split, new Vector3(0f, 20f, -25f));
                Deco(rim.transform, "Splinter_B", PrimitiveType.Cube, new Vector3(21.1f, G - 0.06f, 11.4f), new Vector3(0.08f, 0.03f, 0.3f), split, new Vector3(30f, 10f, 0f));
                var pi = rim.AddComponent<HH.PuzzleInfo>(); pi.title = "BROKEN FLOOR"; pi.hint = "A drop into the basement. It will be loud.";
            }

            // --- cellar stairs: a low crawl space (too low for the tall one; crouch to go down)
            {
                var low = Mat("Prop_CrawlBoards", new Color(0.2f, 0.15f, 0.1f));
                float rise = 4f, run = 4.8f, clear = 1.4f;
                float ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
                float len = Mathf.Sqrt(rise * rise + run * run);
                var crawl = new GameObject("CrawlSpace"); crawl.transform.SetParent(root, false); crawl.transform.position = new Vector3(17f, B + 2f, 12.55f);
                var lid2 = Box(crawl.transform, "Crawl_Ceiling", new Vector3(17f, B + rise / 2f + clear + 0.05f, 12.55f), new Vector3(len, 0.1f, 2.35f), low);
                lid2.transform.rotation = Quaternion.Euler(0f, 0f, -ang);
                Box(crawl.transform, "Crawl_HeaderTop", new Vector3(14.55f, G + clear + (RoomH - clear) / 2f, 12.55f), new Vector3(0.1f, RoomH - clear, 2.35f), low);
                Box(crawl.transform, "Crawl_HeaderBottom", new Vector3(19.45f, B + clear + (RoomH - clear) / 2f, 12.55f), new Vector3(0.1f, RoomH - clear, 2.35f), low);
                for (float bx = 15.2f; bx < 19.2f; bx += 0.8f)
                {
                    float yy = B + (19.4f - bx) / run * rise + clear - 0.04f;
                    Deco(crawl.transform, "Crawl_Beam", PrimitiveType.Cube, new Vector3(bx, yy, 12.55f), new Vector3(0.1f, 0.08f, 2.3f), Mat("Prop_LiftFrame", new Color(0.24f, 0.16f, 0.1f)));
                }
                var cpi = crawl.AddComponent<HH.PuzzleInfo>(); cpi.title = "CRAWL SPACE"; cpi.hint = "Too low to walk. Crouch (C) to go down.";
            }

            // --- notes that point the way (placeholder texts in notes.txt)
            NoteProp(items, "shrine_locks", new Vector3(9.4f, U + 0.61f, 12.0f), 15f, true);
            NoteProp(items, "well_winch", new Vector3(10.5f, B + 0.01f, 2.6f), 40f, false);
        }

        // ===================================================================== room signs above doors + floating puzzle labels
        static readonly string[] NoSign = { "Door_WeaponCabinet", "Gate_Left", "Gate_Right", "Door_SecretPanel" };

        static string RoomAt(Vector3 p)
        {
            foreach (var z in zoneRecs)
                if (p.x > z.x0 && p.x < z.x1 && p.z > z.z0 && p.z < z.z1 && p.y > z.y - 0.2f && p.y < z.y + z.h) return z.name;
            return null;
        }

        static void SignsAndLabels()
        {
            var root = Child(null, "Signs");
            var plaque = Mat("Sign_Plaque", new Color(0.13f, 0.09f, 0.06f));
            var ink = new Color(0.93f, 0.88f, 0.76f);
            foreach (var d in doorRecs)
            {
                if (System.Array.IndexOf(NoSign, d.name) >= 0) continue;
                Vector3 n = d.alongX ? Vector3.forward : Vector3.right;
                Vector3 along = d.alongX ? Vector3.right : Vector3.forward;
                for (int s = -1; s <= 1; s += 2)
                {
                    // the sign on this side names the room behind the door
                    string here = RoomAt(d.gap + n * (s * 0.9f) + Vector3.up * 1.2f);
                    string there = RoomAt(d.gap - n * (s * 0.9f) + Vector3.up * 1.2f);
                    if (there == null || there == here) continue;
                    string text = there.ToUpper();
                    float w = Mathf.Max(0.8f, text.Length * 0.085f + 0.2f);
                    Vector3 c = d.gap + Vector3.up * (d.h + 0.2f) + n * (s * 0.115f);
                    var b = Box(root, "Sign_" + d.name, c, new Vector3(1f, 0.2f, 1f), plaque, false);
                    b.transform.rotation = Quaternion.LookRotation(n * s);
                    b.transform.localScale = new Vector3(w, 0.2f, 0.025f);
                    Label3D(root, "SignText_" + d.name, text, c + n * (s * 0.016f), n * s, 0.1f, ink);
                }
            }

            // what each puzzle is: shown under the crosshair while looking at it (no floating labels)
            void Info(string title, string hint, params string[] names)
            {
                foreach (var n in names)
                {
                    var go = GameObject.Find(n);
                    if (!go) { Debug.LogWarning("[HHBuilder] no info target " + n); continue; }
                    var pi = GetOrAdd<HH.PuzzleInfo>(go); pi.title = title; pi.hint = hint;
                }
            }
            string[] Many(string prefix, params string[] keys) { var l = new List<string>(); foreach (var k in keys) l.Add(prefix + k); return l.ToArray(); }
            Info("FUSE BOX", "Three fuses are missing.", "PuzzleSpot_FuseBox");
            Info("GRANDFATHER CLOCK", "Turn the hands to the right hour.", "PuzzleSpot_GrandfatherClock");
            Info("COLOURED BOOKS", "Pull them out in the right order.", Many("Book_", "red", "yellow", "green", "blue", "purple", "white"));
            Info("PORTRAIT", "Turn each one to the right colour.", Many("PuzzleSpot_Portrait_", "1", "2", "3", "4"));
            Info("PIANO", "Play the right melody.", Many("PianoKey_", "c", "d", "e", "f", "g", "a", "b"));
            Info("SAFE", "Three dials. The numbers hide in photo frames.", "PuzzleSpot_Safe", "Safe_Dial_1", "Safe_Dial_2", "Safe_Dial_3");
            Info("PHOTO FRAME", "Something is written on it.", "PhotoFrame_I_Master", "PhotoFrame_II_Sitting", "PhotoFrame_III_Grandma");
            Info("WEAPON CABINET", "Locked. It needs its own small key.", "Door_WeaponCabinet");
            Info("VICE BENCH", "Clamps a bent poker straight again.", "ViceBench");
            Info("FOOD BOWL", "His meal. Something could be mixed in.", "Chaser_FoodBowl");
            Info("PLANTER", "Dry soil. It needs water.", Many("PuzzleSpot_Planter_", "1", "2", "3", "4", "5", "6"));
            Info("BARREL FULL OF WATER", "Fill a watering can here.", "RainBarrel");
            Info("POTTING TABLE", "The drawer is stuck until the plants grow.", "GreenhouseDrawer", "PottingTable");
            Info("PADLOCK", "Four number wheels.", "Shed_Padlock", "Wheel_1", "Wheel_2", "Wheel_3", "Wheel_4");
            Info("BOILER VALVE", "Match each gauge to the chart.", Many("PuzzleSpot_Valve_", "1", "2", "3"));
            Info("PRESSURE CHART", "The right gauge for each valve.", "GaugeChart_Paper");
            Info("GATE LOCK", "Three locks: key, chain and card.", "Lock_KeyPlate", "Lock_Chain", "Lock_CardReader");
            Info("SHRINE LOCK", "One key for each lock.", "ShrineLock_GREENHOUSE", "ShrineLock_SHED", "ShrineLock_WELL");
            Info("SHRINE ALTAR", "Something belongs on it.", "PuzzleSpot_ShrineAltar");
            Info("WELL WINCH", "Winds a bucket down into the well.", "WellWinch");
            Info("WELL LID", "Screwed shut.", "Well_Lid");
            Info("PIANO COVER", "Screwed shut over the keys.", "Piano_KeyCover");
            Info("PEDESTAL", "Something old stands on it.", "PuzzleSpot_RelicPedestal");
            Info("KITCHEN LIFT", "Rides between the kitchen and the master bedroom.", "KitchenLift");
        }

        /// <summary>Locked glass-less cabinet: wooden box with a hinged door that needs the weapon key.</summary>
        static void WeaponCabinet(Transform parent, Vector3 c)
        {
            var root = new GameObject("WeaponCabinet").transform;
            root.SetParent(parent, false);
            const float w = 1.0f, h = 1.9f, d = 0.46f;
            float front = c.z - d / 2f;
            Box(root, "Back", new Vector3(c.x, c.y + h / 2f, c.z + d / 2f - 0.02f), new Vector3(w, h, 0.04f), PropWood);
            Box(root, "Side_L", new Vector3(c.x - w / 2f + 0.02f, c.y + h / 2f, c.z), new Vector3(0.04f, h, d), PropWood);
            Box(root, "Side_R", new Vector3(c.x + w / 2f - 0.02f, c.y + h / 2f, c.z), new Vector3(0.04f, h, d), PropWood);
            Box(root, "Top", new Vector3(c.x, c.y + h - 0.02f, c.z), new Vector3(w, 0.04f, d), PropWood);
            Box(root, "Bottom", new Vector3(c.x, c.y + 0.06f, c.z), new Vector3(w, 0.12f, d), PropWood);
            Box(root, "Rack", new Vector3(c.x, c.y + 1.45f, c.z + 0.12f), new Vector3(w - 0.1f, 0.05f, 0.08f), Metal, false);
            var door = MakeDoor(root, "Door_WeaponCabinet", new Vector3(c.x, c.y + 0.12f, front - 0.01f), true, w - 0.08f, h - 0.16f, PropWood);
            door.doorName = "the weapon cabinet";
            door.isLocked = true;
            door.requiredItemId = "weapon_key";
            door.lockedMessage = "The cabinet is locked. Something long and metal leans inside.";
            door.fixedSwing = true;
            door.openAngle = 105f;
            door.speed = 3f;
        }

        /// <summary>Small tin box with a hinged lid; E opens it and gives the item.</summary>
        static HH.LootBox KeyTin(Transform parent, string name, Vector3 pos, string itemId, string itemName, string msg, string boxName = "old tin", Material boxMat = null)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.09f, 0f); col.size = new Vector3(0.42f, 0.2f, 0.3f);
            var tin = boxMat ? boxMat : Mat("Prop_Tin", new Color(0.35f, 0.3f, 0.22f));
            Box(root, "Base", pos + new Vector3(0f, 0.07f, 0f), new Vector3(0.38f, 0.14f, 0.26f), tin, false);
            var lid = new GameObject("Lid").transform;
            lid.SetParent(root, false);
            lid.position = pos + new Vector3(0f, 0.145f, 0.13f);   // hinge at the back edge
            Box(lid, "LidPanel", lid.position + new Vector3(0f, 0.01f, -0.13f), new Vector3(0.4f, 0.03f, 0.27f), tin, false);
            var box = root.gameObject.AddComponent<HH.LootBox>();
            box.boxName = boxName;
            box.itemId = itemId; box.itemName = itemName; box.foundMessage = msg;
            box.lid = lid;
            return box;
        }

        /// <summary>Workbench with a vice: clamp the bent poker here, it straightens one hit every 2.5 minutes.</summary>
        static void ViceBench(Transform parent, Vector3 pos)
        {
            var root = new GameObject("ViceBench").transform;
            root.SetParent(parent, false);
            root.position = pos;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f); col.size = new Vector3(1.8f, 1.0f, 0.8f);
            Box(root, "Top", pos + new Vector3(0f, 0.86f, 0f), new Vector3(1.8f, 0.08f, 0.8f), PropWood, false);
            foreach (var lx in new[] { -0.8f, 0.8f }) foreach (var lz in new[] { -0.32f, 0.32f })
                Box(root, "Leg", pos + new Vector3(lx, 0.41f, lz), new Vector3(0.08f, 0.82f, 0.08f), PropWood, false);
            Box(root, "Shelf", pos + new Vector3(0f, 0.25f, 0f), new Vector3(1.7f, 0.04f, 0.7f), PropWood, false);
            Box(root, "Vice_Body", pos + new Vector3(0.55f, 1.0f, -0.25f), new Vector3(0.28f, 0.2f, 0.22f), Metal, false);
            Box(root, "Vice_Jaw", pos + new Vector3(0.55f, 1.0f, -0.42f), new Vector3(0.28f, 0.16f, 0.06f), Metal, false);
            Box(root, "Vice_Handle", pos + new Vector3(0.55f, 0.98f, -0.55f), new Vector3(0.36f, 0.025f, 0.025f), Metal, false);
            var slot = new GameObject("PokerSlot").transform;
            slot.SetParent(root, false);
            slot.position = pos + new Vector3(0.1f, 1.04f, -0.3f);
            slot.rotation = Quaternion.Euler(0f, 0f, 90f);
            var bench = root.gameObject.AddComponent<HH.RepairBench>();
            bench.slot = slot;
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static GameObject LocalBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static Transform Marker(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            return t;
        }

        static Transform LocalMarker(Transform parent, string name, Vector3 localPos, float localYaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(0, localYaw, 0);
            return t;
        }

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            if (parent) t.SetParent(parent, false);
            return t;
        }

        // ================================================================ assets
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        static Material Mat(string name, Color color)
        {
            if (matCache.TryGetValue(name, out var cached) && cached) return cached;
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(m);
            matCache[name] = m;
            return m;
        }

        static void EnsureFolders()
        {
            matCache.Clear();
            foreach (var d in new[] { Root, Root + "/Scenes", Root + "/Materials", MatDir, MeshDir })
            {
                if (AssetDatabase.IsValidFolder(d)) continue;
                AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
            }
        }
    }
}
