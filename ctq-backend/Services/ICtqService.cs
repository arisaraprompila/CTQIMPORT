using CtqApi.Models.DTOs;

namespace CtqApi.Services;

public interface ICtqService
{
    Task<List<CtqRiskDto>> GetAllRisksAsync();
    Task<CtqRiskDetailDto?> GetRiskByIdAsync(long id);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync();
    Task<List<UploadHistoryDto>> GetUploadHistoryAsync();
    Task<UploadHistoryDto?> GetUploadHistoryByIdAsync(int id);
    Task<bool> DeleteUploadHistoryAsync(int id);
}
