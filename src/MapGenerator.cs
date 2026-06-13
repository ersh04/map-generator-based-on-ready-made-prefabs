using System.Numerics;

public static class MapGenerator
{
    private static readonly Random _rng = new Random();

    private const string START_ROOM_NAME = "StartRoom";
    private const string END_ROOM_NAME = "EndRoom";

    /// <summary>
    /// Generates a map by placing prefabs in a sequence, starting with the StartRoom and
    /// ending with the EndRoom. The number of rooms in between is randomly determined within the specified range.
    /// </summary>
    public static Map GenerateMap(List<MapPrefabElement> prefabElements, int minRoomCount, int maxRoomCount)
    {
        var map = new Map(new Dictionary<Vector3, MapPrefabElement>());

        if (prefabElements == null || prefabElements.Count == 0)
            return map;

        var roomCount = _rng.Next(minRoomCount, maxRoomCount + 1);

        var startPrefab = prefabElements.FirstOrDefault(p => p.Name == START_ROOM_NAME);
        var endPrefab = prefabElements.FirstOrDefault(p => p.Name == END_ROOM_NAME);

        var roomPrefabs = prefabElements
            .Where(p => p.Name != START_ROOM_NAME && 
                        p.Name != END_ROOM_NAME && 
                        p.Probability > 0)
            .ToList();

        if (roomPrefabs.Count == 0)
            return map;

        float currentAngle = 0f;
        Vector3 currentExit = startPrefab.EntryPosition;

        void Place(MapPrefabElement prefab)
        {
            var placed = prefab;
            placed.AppliedRotation = currentAngle;

            var offset = currentExit - Map.RotateY(prefab.EntryPosition, currentAngle);
            map.SetRoom(offset.X, offset.Y, offset.Z, placed);

            currentExit = Map.RotateY(prefab.ExitPosition, currentAngle) + offset;
            currentAngle += prefab.RotationAngle;
        }

        Place(startPrefab);

        for (int i = 1; i < roomCount - 1; i++)
        {
            Place(GetRandomPrefab(roomPrefabs));
        }

        Place(endPrefab);

        map.Export("output.obj");
        return map;
    }

    /// <summary>
    /// Selects a random prefab from the list based on their probabilities.
    /// </summary>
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
}