using System.Numerics;

public static class MapGenerator
{
    private static readonly Random _rng = new Random();

    public static Map GenerateMap(List<MapPrefabElement> prefabElements, int minRoomCount, int maxRoomCount)
    {
        var map = new Map(new Dictionary<Vector3, MapPrefabElement>());

        if (prefabElements == null || prefabElements.Count == 0)
            return map;

        var roomCount = _rng.Next(minRoomCount, maxRoomCount + 1);

        // start position (can be changed later)
        var currentPos = new Vector3(0f, 0f, 0f);

        for (int i = 0; i < roomCount; i++)
        {
            var prefab = GetRandomPrefab(prefabElements);

            map.SetRoom(currentPos.X, currentPos.Y, currentPos.Z, prefab);

            float step = prefab.SizeZ;;

            currentPos = new Vector3(currentPos.X, currentPos.Y, currentPos.Z + step);
        }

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

    private static (int, int) CountPositionAfterRotation(MapPrefabElement prefab, float rotationAngle,
        Vector3 rotationCenter)
    {
        if (rotationAngle == 0f || rotationAngle == 360f) // No rotation, return original position
        {
            return ((int)rotationCenter.X, (int)rotationCenter.Y);
        }

        var entryPosition = prefab.EntryPosition;
        // Convert the rotation angle from degrees to radians for the trigonometric functions
        double angleRad = rotationAngle * Math.PI / 180.0;

        double cos = Math.Cos(angleRad);
        double sin = Math.Sin(angleRad);

        int minX = int.MaxValue;
        int minY = int.MaxValue;

        double dx = entryPosition.X - rotationCenter.X;
        double dy = entryPosition.Y - rotationCenter.Y;
        double dz = entryPosition.Z - rotationCenter.Z;

        // Rotate the point using the rotation matrix and return the center to its place
        int rotatedX = (int)Math.Round(rotationCenter.X + (dx * cos - dy * sin));
        int rotatedY = (int)Math.Round(rotationCenter.Y + (dx * sin + dy * cos));
        int rotatedZ = (int)Math.Round(rotationCenter.Z + dz);

        // Update the global minimums among all rotated points
        if (rotatedX < minX) minX = rotatedX;
        if (rotatedY < minY) minY = rotatedY;

        // Return the new minimum X and Y coordinates of the rotated prefab
        return (minX, minY);
    }

}