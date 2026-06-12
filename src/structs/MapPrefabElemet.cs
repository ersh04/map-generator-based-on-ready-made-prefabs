using System.Numerics;

public struct MapPrefabElement
{
    public string Name { get; set; }
    public string PrefabPath { get; set; }
    public float Probability { get; set; }
    public Vector3 EntryPosition { get; set; }
    public Vector3 ExitPosition { get; set; }
    public float RotationAngle { get; set; }
    // Calculate size based on entry and exit positions
    public float SizeX => ExitPosition.X - EntryPosition.X;
    public float SizeZ => ExitPosition.Z - EntryPosition.Z;
}