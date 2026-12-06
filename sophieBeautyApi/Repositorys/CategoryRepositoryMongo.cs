using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;

namespace sophieBeautyApi.Repositorys
{
    public class CategoryRepositoryMongo : ICategoryRepository
    {
        private readonly IMongoCollection<category> categoryTable;

        public CategoryRepositoryMongo(IMongoDatabase database)
        {
            categoryTable = database.GetCollection<category>("categories");
        }

        public async Task<List<category>> GetAllAsync()
        {
            var categories = await categoryTable.Find(c => true).ToListAsync();
            return categories;
        }

        public async Task<category> CreateAsync(category c)
        {
            await categoryTable.InsertOneAsync(c);
            return c;
        }

        public async Task<bool> DeleteAsync(string categoryId)
        {
            var result = await categoryTable.DeleteOneAsync(c => c.Id == categoryId);
            return result.DeletedCount == 1;
        }
    }
}
