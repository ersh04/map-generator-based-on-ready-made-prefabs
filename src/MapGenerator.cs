using System.Numerics;

public static class MapGenerator
{
    private static readonly Random _rng = new Random();

    private const string START_ROOM_NAME = "StartRoom";
    private const string END_ROOM_NAME = "EndRoom";

    public static Map GenerateMap(List<MapPrefabElement> prefabElements, int minRoomCount, int maxRoomCount)
    {
        var map = new Map(new Dictionary<Vector3, MapPrefabElement>());

        if (prefabElements == null || prefabElements.Count == 0)
            return map;

        var roomCount = _rng.Next(minRoomCount, maxRoomCount + 1);

        // start position (can be changed later)
        var currentPos = new Vector3(0f, 0f, 0f);

        var startPrefab = prefabElements.FirstOrDefault(p => p.Name == START_ROOM_NAME);
        map.SetRoom(currentPos.X, currentPos.Y, currentPos.Z, startPrefab);
        currentPos += startPrefab.Size;

        for (int i = 1; i < roomCount - 1; i++)
        {
            var prefab = GetRandomPrefab(prefabElements);

            map.SetRoom(currentPos.X, currentPos.Y, currentPos.Z, prefab);

            currentPos = CountPositionAfterRotation(
                            prefab,
                            prefab.RotationAngle,
                            new Vector3(currentPos.X, currentPos.Y, currentPos.Z) + prefab.Size
                        );
        }

        var endPrefab = prefabElements.FirstOrDefault(p => p.Name == END_ROOM_NAME);
        map.SetRoom(currentPos.X, currentPos.Y, currentPos.Z, endPrefab);
        currentPos += endPrefab.Size;

        map.Export("output.obj");
        return map;
    }

    private static MapPrefabElement GetRandomPrefab(List<MapPrefabElement> prefabElements)
    {
        float totalProbability = prefabElements.Sum(p => p.Probability);
        float randomValue = (float)(_rng.NextDouble() * totalProbability);

        float cumulativeProbability = 0f;
        foreach (var prefab in prefabElements)
        {
            cumulativeProbability += prefab.Probability;
            if (randomValue <= cumulativeProbability)
            {
                return prefab;
            }
        }

        return prefabElements.Last();
    }

    private static Vector3 CountPositionAfterRotation(
        MapPrefabElement prefab,
        float rotationAngle,
        Vector3 point)
    {
        if (rotationAngle % 360f == 0f)
            return point;

        double angleRad = rotationAngle * Math.PI / 180.0;

        double cos = Math.Cos(angleRad);
        double sin = Math.Sin(angleRad);

        var entry = prefab.EntryPosition;

        double dx = point.X - entry.X;
        double dy = point.Y - entry.Y;
        double dz = point.Z - entry.Z;

        float rotatedX = (float)(entry.X + dx * cos - dy * sin);
        float rotatedY = (float)(entry.Y + dx * sin + dy * cos);
        float rotatedZ = (float)(entry.Z + dz);

        return new Vector3(
            MathF.Round(rotatedX),
            MathF.Round(rotatedY),
            MathF.Round(rotatedZ)
        );
    }

}