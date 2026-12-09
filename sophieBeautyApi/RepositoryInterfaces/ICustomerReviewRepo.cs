using sophieBeautyApi.Models;

namespace sophieBeautyApi.RepositoryInterfaces
{
    public interface ICustomerReviewRepo
    {
        Task<IEnumerable<CustomerReview>> GetAllAsync();
        Task<CustomerReview> CreateAsync(CustomerReview newReview);
        Task<CustomerReview?> GetByIdAsync(string id);
        Task<bool> DeleteAsync(string id);
    }
}