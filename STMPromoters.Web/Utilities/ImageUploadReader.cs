using Microsoft.AspNetCore.Http;

namespace STMPromoters.Web.Utilities;

public static class ImageUploadReader
{
    public static void Validate(IFormFile file, long maxBytes, ISet<string> allowedContentTypes)
    {
        if (file.Length <= 0)
            throw new InvalidDataException("The uploaded image is empty.");
        if (file.Length > maxBytes)
            throw new InvalidDataException($"Each image must be {maxBytes / 1024 / 1024} MB or smaller.");
        if (!allowedContentTypes.Contains(file.ContentType))
            throw new InvalidDataException("Only JPEG, PNG, and WebP images are allowed.");
    }

    public static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var data = GC.AllocateUninitializedArray<byte>(checked((int)file.Length));
        await using var input = file.OpenReadStream();
        await input.ReadExactlyAsync(data, cancellationToken);
        return data;
    }
}
