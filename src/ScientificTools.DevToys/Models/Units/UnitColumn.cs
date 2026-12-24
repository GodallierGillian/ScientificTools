namespace ScientificTools.Models.Units;

/// <summary>
/// Column in which a unit is displayed in the result grid.
/// For data units the columns separate the decimal (SI, 1000ⁿ) and binary (IEC, 1024ⁿ) multiples,
/// which avoids any ambiguity between e.g. MB and MiB. For physical units they separate metric
/// units from imperial / US / nautical ones.
/// </summary>
public enum UnitColumn
{
    /// <summary>Left column: SI base 10 for data units, metric for physical units.</summary>
    Primary,

    /// <summary>Right column: IEC base 2 for data units, imperial / US / nautical for physical units.</summary>
    Secondary,
}
