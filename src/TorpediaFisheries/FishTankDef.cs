using System.Xml.Serialization;
using Torpedia;
using TorpediaML;

namespace TorpediaFisheries;

/// <summary>
/// The XML tag &lt;FishTank&gt;: a powered store for live fish and their bait that breeds them.
/// </summary>
public sealed class FishTankDef : RefrigeratorDef
{
    internal static ModSaveData SaveData = null!;

    internal static ModSetting<float> BreedSpeed = null!;

    internal static ModSetting<int> FilletsPerFish = null!;

    /// <summary>
    /// The most living fish one tank holds. A tank keeps them as one stack, so the stack size caps it too.
    /// </summary>
    [XmlAttribute("MaxFish")]
    public int MaxFish;

    /// <summary>
    /// Game hours for one birth with two fish in the tank.
    /// </summary>
    [XmlAttribute("BreedHours")]
    public float BreedHours;

    public override Thing ToInstance() => new FishTank(this);
}
