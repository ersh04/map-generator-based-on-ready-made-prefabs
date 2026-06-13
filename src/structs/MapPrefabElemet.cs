using System.Numerics;

public struct MapPrefabElement
{
    public string Name { get; set; }
    public string PrefabPath { get; set; }
    public float Probability { get; set; }
    public Vector3 EntryPosition { get; set; }
    public Vector3 ExitPosition { get; set; }
    public float RotationAngle { get; set; }
    // Rotation (degrees, around Y axis) actually applied to this room when placed on the map
    public float AppliedRotation { get; set; }
    // Calculate size based on entry and exit positions
    public Vector3 Size => new Vector3(ExitPosition.X - EntryPosition.X,
                                        ExitPosition.Y - EntryPosition.Y,
                                        ExitPosition.Z - EntryPosition.Z);
}