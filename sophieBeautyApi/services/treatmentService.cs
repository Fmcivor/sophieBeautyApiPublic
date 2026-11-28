using Microsoft.AspNetCore.Http.HttpResults;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.Repositorys;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.services
{
    public class treatmentService: ITreatmentService 
    {
        

        private readonly ITreatmentRepository _treatmentRepository;
        private readonly ICategoryService _categoryService;
        private readonly ILogger<treatmentService> _logger;

        public treatmentService(ITreatmentRepository treatmentRepo, ICategoryService categoryService, ILogger<treatmentService> logger)
        {
            _treatmentRepository = treatmentRepo;
            _categoryService = categoryService;
            _logger = logger;
        }

        public async Task<IEnumerable<treatment>> getAll()
        {
            var treatments = await _treatmentRepository.GetAllAsync();

            return treatments;
        }

        public async Task<treatment> create(treatment newTreatment)
        {

            _logger.LogInformation("Validating new treatment data.");

            var categories = await _categoryService.getAll();
            if (!categories.Any(c => c.name.ToLower() == newTreatment.type.ToLower()))
            {
                _logger.LogWarning("Invalid category: {Category}", newTreatment.type);
                throw new ArgumentException($"Invalid category: {newTreatment.type}");
            }

            var treatments = await _treatmentRepository.GetAllAsync();
            if (treatments.Any(t => t.name.ToLower() == newTreatment.name.ToLower()))
            {
                _logger.LogWarning("Duplicate treatment: {Name}", newTreatment.name);
                throw new ArgumentException($"Duplicate treatment: {newTreatment.name}");
            }
            
            _logger.LogInformation("Creating new treatment: {Name}", newTreatment.name);
            await _treatmentRepository.CreateAsync(newTreatment);

            return newTreatment;
        }

        public async Task<treatment?> getById(string id)
        {
            _logger.LogInformation("Fetching treatment by ID: {Id}", id);
            return await _treatmentRepository.GetByIdAsync(id);
        }

        public async Task<bool> update(treatment updatedTreatment)
        {
            _logger.LogInformation("Updating treatment: {Id}", updatedTreatment.Id);

            var treatments = await _treatmentRepository.GetAllAsync();
            var categories = await _categoryService.getAll();

            if (treatments.Any(t => t.name.ToLower() == updatedTreatment.name.ToLower()))
            {
                _logger.LogWarning("Duplicate treatment name: {Name}", updatedTreatment.name);
                throw new ArgumentException($"Duplicate treatment name: {updatedTreatment.name}");
            }

            if (!categories.Any(c => c.name.ToLower() == updatedTreatment.type.ToLower()))
            {
                _logger.LogWarning("Invalid category: {Category}", updatedTreatment.type);
                throw new ArgumentException($"Invalid category: {updatedTreatment.type}");
            }
            

            var result = await _treatmentRepository.UpdateAsync(updatedTreatment);
            return result;
        }

        public async Task<bool> delete(string id)
        {
            _logger.LogInformation("Deleting treatment: {Id}", id);
            var result = await _treatmentRepository.DeleteAsync(id);
            return result;
        }
    
        public async Task<IEnumerable<treatment>> getListByIds(List<string> ids)
        {
            _logger.LogInformation("Fetching treatments by IDs: {Ids}", string.Join(", ", ids));
            var treatments = await _treatmentRepository.GetListByIdsAsync(ids);
            return treatments;
        }
    
    }
}