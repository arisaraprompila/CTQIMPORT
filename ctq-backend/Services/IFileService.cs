using CtqApi.Models;

namespace CtqApi.Services;

public interface IFileService
{
    Task<object> PreviewFileAsync(Stream fileStream, string fileName);
    Task<UploadHistory> ProcessUploadAsync(Stream fileStream, string fileName, string uploadedBy);
}
