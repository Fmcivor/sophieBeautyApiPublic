using sophieBeautyApi.Models;

namespace sophieBeautyApi.RepositoryInterfaces
{
    public interface ICustomerReviewRepo
    {
        Task<IEnumerable<CustomerReview>> GetAllAsync();
        Task<IEnumerable<CustomerReview>> GetEnabledAsync();
        Task<CustomerReview> CreateAsync(CustomerReview newReview);
        Task<CustomerReview?> GetByIdAsync(string id);
        Task<CustomerReview?> UpdateStatusAsync(string id, bool isEnabled);
        Task<bool> DeleteAsync(string id);
    }
}