using System.Numerics;

class Program
{
    static void Main()
    {
        var prefabs = new List<MapPrefabElement>
        {
            new MapPrefabElement { Name = "RoomA", PrefabPath = "prefabs/room0.obj", Probability = 1f, RotationAngle = 0f,
                EntryPosition = new Vector3(0, 0, 0), ExitPosition = new Vector3(0, 0, 6) },
        };

        var map = MapGenerator.GenerateMap(prefabs, 3, 3);
        Console.WriteLine("Map generated");
        map.RenderConsole();
    }
}
