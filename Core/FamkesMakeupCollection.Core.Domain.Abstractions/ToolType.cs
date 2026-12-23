namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>What kind of tool it is.</summary>
public enum ToolType
{
    /// <summary>A face, eye, lip or brow brush, or a set of them.</summary>
    Brush,

    /// <summary>A blending sponge, powder puff or other soft applicator.</summary>
    SpongeOrPuff,

    /// <summary>An eyelash curler, or its spare pads.</summary>
    LashCurler,

    /// <summary>Tweezers, brow scissors, a sharpener, a nail file.</summary>
    TweezersOrScissors,

    /// <summary>A hand, table or lighted mirror.</summary>
    Mirror,

    /// <summary>Brush soap, a cleaning mat, a drying rack.</summary>
    Cleaner,

    /// <summary>A bag, organiser, drawer or empty palette.</summary>
    Storage,

    /// <summary>Anything with a plug or battery, such as a nail lamp or cleansing brush.</summary>
    Device,

    /// <summary>Anything else.</summary>
    Other
}
