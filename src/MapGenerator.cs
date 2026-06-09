using System.Numerics;

public static class MapGenerator
{
    private static readonly Random _rng = new Random();

    public static Map GenerateMap(List<MapPrefabElement> prefabElements, int minRoomCount, int maxRoomCount)
    {
        var map = new Map(new Dictionary<(int x, int y), MapPrefabElement>());

        var roomCount = _rng.Next(minRoomCount, maxRoomCount + 1);
        Vector2 generalPositon = new Vector2(0, 0);
        
        float generalRotationAngle = 0f;

        for (int i = 0; i < roomCount; i++)
        {
            var prefab = GetRandomPrefab(prefabElements);
            generalPositon.X += prefab.EntryPositions.Min(p => p.Item1);
            generalPositon.Y += prefab.EntryPositions.Min(p => p.Item2);
            map.SetRoom((int)generalPositon.X, (int)generalPositon.Y, prefab);

            if (i < 1) // Don't rotate the first room
            {
                var rotationCenter = generalPositon;
                var newPosition = CountPositionAfterRotation(prefab, generalRotationAngle, rotationCenter);
                generalPositon.X += newPosition.Item1 - rotationCenter.X;
                generalPositon.Y += newPosition.Item2 - rotationCenter.Y;
            }
            generalRotationAngle += prefab.RotationAngle; // Increment the rotation angle for the next room
            
            generalPositon.X += prefab.ExitPositions.Max(p => p.Item1) + Map.RoomWidth; // Move to the right for the next room
            generalPositon.Y += prefab.ExitPositions.Max(p => p.Item2) + Map.RoomHeight; // Move down for the next room
        }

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
        Vector2 rotationCenter)
    {
        // Convert the rotation angle from degrees to radians for the trigonometric functions
        double angleRad = rotationAngle * Math.PI / 180.0;

        double cos = Math.Cos(angleRad);
        double sin = Math.Sin(angleRad);

        int minX = int.MaxValue;
        int minY = int.MaxValue;

        // Iterate through all prefab points and rotate each one
        foreach (var point in prefab.EntryPositions)
        {
            // Calculate the offset of the point relative to the rotation center
            double dx = point.Item1 - rotationCenter.X;
            double dy = point.Item2 - rotationCenter.Y;

            // Rotate the point using the rotation matrix and return the center to its place
            int rotatedX = (int)Math.Round(rotationCenter.X + (dx * cos - dy * sin));
            int rotatedY = (int)Math.Round(rotationCenter.Y + (dx * sin + dy * cos));

            // Update the global minimums among all rotated points
            if (rotatedX < minX) minX = rotatedX;
            if (rotatedY < minY) minY = rotatedY;
        }

        // Return the new minimum X and Y coordinates of the rotated prefab
        return (minX, minY);
    }

}