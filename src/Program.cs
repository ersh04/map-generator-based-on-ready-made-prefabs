using System.Numerics;

class Program
{
    static void Main()
    {
        var prefabs = new List<MapPrefabElement>
        {
            new MapPrefabElement { Name = "StartRoom", PrefabPath = "prefabs/room_0.obj", Probability = 0f, RotationAngle = 0f,
                EntryPosition = new Vector3(0, 0, 0), ExitPosition = ConvertFromBlockbench(new Vector3(2f/16f, 0, 88f/16f)) },

            new MapPrefabElement { Name = "RoomB", PrefabPath = "prefabs/room_1.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = new Vector3(0, 0, 0), ExitPosition = ConvertFromBlockbench(new Vector3(3, 0, 3)) },
            new MapPrefabElement { Name = "RoomC", PrefabPath = "prefabs/room_2.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = new Vector3(0, 0, 0), ExitPosition = ConvertFromBlockbench(new Vector3(-3, 0, 3)) },

            new MapPrefabElement { Name = "EndRoom", PrefabPath = "prefabs/room_0.obj", Probability = 0f, RotationAngle = 0f,
                EntryPosition = new Vector3(0, 0, 0), ExitPosition = ConvertFromBlockbench(new Vector3(2f, 0, 88f)) },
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
