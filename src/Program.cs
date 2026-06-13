using System.Numerics;

class Program
{
    static void Main()
    {
        var prefabs = new List<MapPrefabElement>
        {
            new MapPrefabElement { Name = "StartRoom", PrefabPath = "prefabs/room_start.obj", Probability = 0f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(2, 0, 0)),
                ExitPosition = ConvertFromBlockbench(new Vector3(2, 0, 90)) },

            new MapPrefabElement { Name = "Room_1", PrefabPath = "prefabs/room_1.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(2, 0, -8)),
                ExitPosition = ConvertFromBlockbench(new Vector3(48, 0, 44)) },

            new MapPrefabElement { Name = "Room_2", PrefabPath = "prefabs/room_2.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(-2, 0, -8)),
                ExitPosition = ConvertFromBlockbench(new Vector3(-48, 0, 44)) },

            new MapPrefabElement { Name = "Room_3", PrefabPath = "prefabs/room_3.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(2, 0, -8)),
                ExitPosition = ConvertFromBlockbench(new Vector3(-68, 0, 56)) },

            new MapPrefabElement { Name = "Room_4", PrefabPath = "prefabs/room_4.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(-2, 0, -8)),
                ExitPosition = ConvertFromBlockbench(new Vector3(68, 0, 56)) },

            new MapPrefabElement { Name = "Room_5", PrefabPath = "prefabs/room_5.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(2, 0, -8)),
                ExitPosition = ConvertFromBlockbench(new Vector3(2, 0, 90)) },

            new MapPrefabElement { Name = "Room_6", PrefabPath = "prefabs/room_6.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(-54, 0, -120)),
                ExitPosition = ConvertFromBlockbench(new Vector3(-2, 0, 8)) },

            new MapPrefabElement { Name = "Room_7", PrefabPath = "prefabs/room_7.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(54, 0, -120)),
                ExitPosition = ConvertFromBlockbench(new Vector3(2, 0, 8)) },

            new MapPrefabElement { Name = "Room_8", PrefabPath = "prefabs/room_8.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(28, 0, -120)),
                ExitPosition = ConvertFromBlockbench(new Vector3(28, 0, 8)) },

            new MapPrefabElement { Name = "Room_9", PrefabPath = "prefabs/room_9.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(2, 0, -120)),
                ExitPosition = ConvertFromBlockbench(new Vector3(28, 0, 8)) },

            new MapPrefabElement { Name = "Room_11", PrefabPath = "prefabs/room_11.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(78, 0, -88)),
                ExitPosition = ConvertFromBlockbench(new Vector3(2, 0, 8)) },

            new MapPrefabElement { Name = "Room_12", PrefabPath = "prefabs/room_12.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(-78, 0, -88)),
                ExitPosition = ConvertFromBlockbench(new Vector3(-2, 0, 8)) },

            new MapPrefabElement { Name = "EndRoom", PrefabPath = "prefabs/room_end.obj", Probability = 0f, RotationAngle = 0f,
                EntryPosition = ConvertFromBlockbench(new Vector3(2, 0, 0)),
                ExitPosition = ConvertFromBlockbench(new Vector3(2, 0, 126)) },
        };

        Vector3 ConvertFromBlockbench(Vector3 p)
        {
            return new Vector3(
                p.X / 16f,
                p.Y / 16f,
                p.Z / 16f
            );
        }

        var map = MapGenerator.GenerateMap(prefabs, 5, 7);
        Console.WriteLine("Map generated");
        map.RenderConsole();
    }
}
