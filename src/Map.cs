public class Map
{
    private Dictionary<(int x, int y), MapPrefabElement> _rooms;
    public const int RoomWidth = 3;
    public const int RoomHeight = 3;
    
    public Map(Dictionary<(int x, int y), MapPrefabElement> rooms)
    {
        _rooms = rooms;
        ConvertToObj(_rooms, "output.obj");
    }

    public static bool ConvertToObj(Dictionary<(int x, int y), MapPrefabElement> rooms, string outputPath)
    {
        try
        {
            using (var w = new StreamWriter(outputPath))
            {
                int width = rooms.Keys.Max(k => k.x) + 1;
                int height = rooms.Keys.Max(k => k.y) + 1;
                var vertexIndices = new Dictionary<(float x, float y, float z), int>();
                var faces = new List<(int a, int b, int c, int d)>();

                w.WriteLine("# maze");
                w.WriteLine("o maze");

                foreach (var room in rooms)
                {
                    int x0 = room.Key.x;
                    int y0 = room.Key.y;
                    int x1 = room.Key.x + RoomWidth;
                    int y1 = room.Key.y + RoomHeight;

                    int v000 = AddObjVertex(w, vertexIndices, x0, 0, y0);
                    int v100 = AddObjVertex(w, vertexIndices, x1, 0, y0);
                    int v110 = AddObjVertex(w, vertexIndices, x1, 0, y1);
                    int v010 = AddObjVertex(w, vertexIndices, x0, 0, y1);
                    int v001 = AddObjVertex(w, vertexIndices, x0, RoomHeight, y0);
                    int v101 = AddObjVertex(w, vertexIndices, x1, RoomHeight, y0);
                    int v111 = AddObjVertex(w, vertexIndices, x1, RoomHeight, y1);
                    int v011 = AddObjVertex(w, vertexIndices, x0, RoomHeight, y1);

                    faces.Add((v010, v110, v100, v000));
                    faces.Add((v001, v101, v111, v011));

                    faces.Add((v000, v001, v011, v010));
                    faces.Add((v100, v110, v111, v101));
                    faces.Add((v000, v100, v101, v001));
                    faces.Add((v010, v011, v111, v110));
                }

                foreach (var face in faces)
                {
                    w.WriteLine($"f {face.a} {face.b} {face.c} {face.d}");
                }

                return true;
            }
        }
        catch
        {
            return false;
        }
    }

    private static int AddObjVertex(StreamWriter w, Dictionary<(float x, float y, float z), int> vertexIndices, float x, float y, float z)
    {
        var key = (x, y, z);
        if (vertexIndices.TryGetValue(key, out int existingIndex))
        {
            return existingIndex;
        }

        int index = vertexIndices.Count + 1;
        vertexIndices[key] = index;
        w.WriteLine($"v {x} {y} {z}");
        return index;
    }
    
    public void SetRoom(int x, int y, MapPrefabElement prefab)
    {
        _rooms[(x, y)] = prefab;
    }
}