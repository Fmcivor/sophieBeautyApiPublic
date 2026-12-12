using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;

namespace sophieBeautyApi.Repositorys
{
    public class CustomerReviewRepoMongo : ICustomerReviewRepo
    {
        private readonly IMongoCollection<CustomerReview> _customerReviewTable;

        public CustomerReviewRepoMongo(IMongoDatabase database)
        {
            _customerReviewTable = database.GetCollection<CustomerReview>("customerReviews");
        }

        public async Task<IEnumerable<CustomerReview>> GetEnabledAsync()
        {
            var enabledReviews = await _customerReviewTable.Find(cr => cr.isEnabled).ToListAsync();
            return enabledReviews;
        }

        public async Task<CustomerReview> CreateAsync(CustomerReview newReview)
        {

            await _customerReviewTable.InsertOneAsync(newReview);
            return newReview;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _customerReviewTable.DeleteOneAsync(review => review.id == id);
            return result.DeletedCount > 0;
        }

        public async Task<IEnumerable<CustomerReview>> GetAllAsync()
        {
            var reviews = await _customerReviewTable.Find(cr => true).ToListAsync();
            return reviews;
        }

        public async Task<CustomerReview?> GetByIdAsync(string id)
        {
            var review = await _customerReviewTable.Find(cr => cr.id == id).FirstOrDefaultAsync();
            return review;
        }

        public async Task<CustomerReview?> UpdateStatusAsync(string id, bool isEnabled)
        {
            var update = Builders<CustomerReview>.Update.Set(cr => cr.isEnabled, isEnabled);
            var result = await _customerReviewTable.UpdateOneAsync(cr => cr.id == id, update);

            if (result.ModifiedCount > 0)
            {
                return await GetByIdAsync(id);
            }

            return null;
        }
    }
}