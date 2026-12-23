namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>How saving a form went.</summary>
public enum SaveResult
{
    /// <summary>Everything is saved.</summary>
    Saved,

    /// <summary>The item was deleted in the meantime, so it can't be saved any more.</summary>
    Gone,

    /// <summary>Nothing is saved. It can be tried again.</summary>
    Failed
}
