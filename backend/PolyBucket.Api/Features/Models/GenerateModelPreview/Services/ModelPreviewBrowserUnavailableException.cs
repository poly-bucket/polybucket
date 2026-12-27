namespace PolyBucket.Api.Features.Models.GenerateModelPreview.Services;

public sealed class ModelPreviewBrowserUnavailableException : Exception
{
    public ModelPreviewBrowserUnavailableException(string message) : base(message)
    {
    }
}