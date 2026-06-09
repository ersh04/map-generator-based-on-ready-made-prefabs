public struct MapPrefabElement
{
    public string Name { get; set; }
    public string PrefabPath { get; set; }
    public float Probability { get; set; }
    public (float, float)[] EntryPositions { get; set; }
    public (float, float)[] ExitPositions { get; set; }
    public float RotationAngle { get; set; }
}