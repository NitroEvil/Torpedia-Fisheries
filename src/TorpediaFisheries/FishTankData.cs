using System.Xml.Serialization;

namespace TorpediaFisheries;

/// <summary>
/// What a fish tank keeps in the player's save.
/// </summary>
public sealed class FishTankData
{
    [XmlAttribute("KeepCount")]
    public int KeepCount;

    [XmlAttribute("KeepBait")]
    public int KeepBait;

    [XmlAttribute("BreedProgress")]
    public float BreedProgress;
}
