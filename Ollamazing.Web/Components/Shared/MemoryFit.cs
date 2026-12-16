using System.Globalization;
using Microsoft.FluentUI.AspNetCore.Components;
using Ollamazing.Server.Status;
using Ollamazing.Web.Catalog;

namespace Ollamazing.Web.Components.Shared;

/// <summary>How a downloadable tag compares with the memory Ollama runs models in, as a badge colour, a word and the share it needs.</summary>
public sealed record MemoryFit(BadgeColor Color, string Label, string Hint)
{
    /// <summary>Share of the inference memory up to which a tag runs comfortably, leaving room for the context and the system.</summary>
    private const double ComfortableMemoryShare = 0.7;

    /// <summary>Compares a tag with the memory Ollama runs models in; null for cloud tags or when the hardware is unknown.</summary>
    public static MemoryFit? Of(CatalogTag tag, ServerStatus status)
    {
        // Cloud tags have no weights to hold in memory.
        if (tag.SizeBytes is not { } sizeBytes)
            return null;

        // The budget is the VRAM with a GPU and the RAM without; unknown hardware gives no verdict.
        bool onGpu = status.HasGpu;
        if (status.InferenceMemoryBytes is not { } budget)
            return null;

        // Fraction of the inference memory that the weights alone occupy.
        double memoryShare = (double)sizeBytes / budget;

        // The share is phrased once in the percentage format that the tooltip shows.
        string sharePercent = memoryShare.ToString("P0", CultureInfo.InvariantCulture);

        // The kind of memory depends on whether Ollama runs the models on a GPU.
        string memoryPhrase = onGpu ? "VRAM of the GPU running Ollama" : "RAM of the machine running Ollama";

        // The size tooltip puts the badge in figures, so the user sees how close to the limit the tag is.
        string hint = $"Needs about {sharePercent} of the {Display.Bytes(budget)} of {memoryPhrase}";

        // The share of memory decides the verdict; anything above the whole memory does not fit.
        return memoryShare switch
        {
            // Room is left for the context window and for everything else running.
            <= ComfortableMemoryShare => new MemoryFit(BadgeColor.Success, "fits", hint),
            // It loads, but a long context or other applications may push it out of memory.
            <= 1 => new MemoryFit(BadgeColor.Warning, "tight", hint),
            // Part of the layers spill onto the CPU, much slower than on the GPU: a real problem, not just a margin warning like "tight".
            _ when onGpu => new MemoryFit(BadgeColor.Danger, "CPU offload", hint),
            // The weights alone exceed the memory the model would run in.
            _ => new MemoryFit(BadgeColor.Danger, "too large", hint)
        };
    }
}
