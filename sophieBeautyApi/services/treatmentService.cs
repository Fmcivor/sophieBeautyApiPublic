using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using MongoDB.Bson;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.Repositorys;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.services
{
    public class treatmentService : ITreatmentService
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
            validateAndNormalizeTreatment(newTreatment);

            _logger.LogInformation("Validating new treatment data.");

            var categories = await _categoryService.getAll();
            if (!categories.Any(c => string.Equals(c.name?.Trim(), newTreatment.type, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("Invalid category: {Category}", newTreatment.type);
                throw new ArgumentException($"Invalid category: {newTreatment.type}");
            }

            var treatments = await _treatmentRepository.GetAllAsync();
            if (treatments.Any(t => string.Equals(t.name?.Trim(), newTreatment.name, StringComparison.OrdinalIgnoreCase)))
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
            validateAndNormalizeTreatment(updatedTreatment);

            if (string.IsNullOrWhiteSpace(updatedTreatment.Id) || !ObjectId.TryParse(updatedTreatment.Id, out _))
            {
                throw new ArgumentException("A valid treatment ID is required.");
            }

            _logger.LogInformation("Updating treatment: {Id}", updatedTreatment.Id);

            var treatments = await _treatmentRepository.GetAllAsync();
            if (!treatments.Any(t => string.Equals(t.Id, updatedTreatment.Id, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            if (treatments.Any(t =>
                    !string.Equals(t.Id, updatedTreatment.Id, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(t.name?.Trim(), updatedTreatment.name, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("Duplicate treatment name: {Name}", updatedTreatment.name);
                throw new ArgumentException($"Duplicate treatment name: {updatedTreatment.name}");
            }

            var categories = await _categoryService.getAll();
            if (!categories.Any(c => string.Equals(c.name?.Trim(), updatedTreatment.type, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("Invalid category: {Category}", updatedTreatment.type);
                throw new ArgumentException($"Invalid category: {updatedTreatment.type}");
            }


            var result = await _treatmentRepository.UpdateAsync(updatedTreatment);
            return result;
        }

        private static void validateAndNormalizeTreatment(treatment treatment)
        {
            treatment.name = treatment.name?.Trim() ?? string.Empty;
            treatment.type = treatment.type?.Trim() ?? string.Empty;
            treatment.description = treatment.description?.Trim() ?? string.Empty;

            var validationResults = new List<ValidationResult>();
            if (!Validator.TryValidateObject(
                    treatment,
                    new ValidationContext(treatment),
                    validationResults,
                    validateAllProperties: true))
            {
                var errors = string.Join(" ", validationResults.Select(result => result.ErrorMessage));
                throw new ArgumentException(errors);
            }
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