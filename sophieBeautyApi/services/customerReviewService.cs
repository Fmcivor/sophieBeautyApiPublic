
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.services
{
    public class customerReviewService : ICustomerReviewServiceInterface
    {

        private readonly ICustomerReviewRepo _customerReviewRepo;
        private readonly ILogger<customerReviewService> _logger;
        public customerReviewService(ICustomerReviewRepo customerReviewRepo, ILogger<customerReviewService> logger)
        {
            _customerReviewRepo = customerReviewRepo;
            _logger = logger;
        }




        public Task<IEnumerable<CustomerReview>> getAll()
        {
            return _customerReviewRepo.GetAllAsync();
        }

        public Task<CustomerReview> create(CustomerReview newReview)
        {
            return _customerReviewRepo.CreateAsync(newReview);
        }

        public Task<CustomerReview?> getById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("ID cannot be null or empty.", nameof(id));
            }

            return _customerReviewRepo.GetByIdAsync(id);
        }

        public Task<CustomerReview?> updateStatus(string id, bool isEnabled)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("ID cannot be null or empty.", nameof(id));
            }

            return _customerReviewRepo.UpdateStatusAsync(id, isEnabled);
        }

        public Task<bool> deleteById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("ID cannot be null or empty.", nameof(id));
            }

            return _customerReviewRepo.DeleteAsync(id);
        }

        public async Task<IEnumerable<CustomerReview>> getEnabled()
        {
            var allReviews = await _customerReviewRepo.GetEnabledAsync();
            return allReviews;
        }
    }
}