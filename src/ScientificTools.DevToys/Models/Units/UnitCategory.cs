namespace ScientificTools.Models.Units;

/// <summary>
/// Families of units that can be converted into each other.
/// The declaration order is the display order of the category selector.
/// </summary>
public enum UnitCategory
{
    /// <summary>Bits, bytes and their decimal (SI) and binary (IEC) multiples. Default category.</summary>
    DataStorage,

    /// <summary>Bits or bytes per second.</summary>
    DataTransferRate,

    /// <summary>Mass / weight.</summary>
    Mass,

    /// <summary>Volume / capacity.</summary>
    Volume,

    /// <summary>Speed.</summary>
    Speed,

    /// <summary>Length / distance.</summary>
    Length,

    /// <summary>Temperature (affine conversions: a scale factor and an offset).</summary>
    Temperature,

    /// <summary>Duration.</summary>
    Time,
}
