using sophieBeautyApi.Models;

namespace sophieBeautyApi.ServiceInterfaces
{
    public interface ICustomerReviewServiceInterface
    {
        Task<IEnumerable<CustomerReview>> getAll();
        Task<IEnumerable<CustomerReview>> getEnabled();
        Task<CustomerReview> create(CustomerReview newReview);
        Task<CustomerReview?> getById(string id);
        Task<CustomerReview?> updateStatus(string id, bool isEnabled);
        Task<bool> deleteById(string id);
    }

}