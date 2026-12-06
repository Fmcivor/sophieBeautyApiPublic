using Moq;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.services;
using sophieBeautyApi.ServiceInterfaces;
using Microsoft.Extensions.Logging;
public class TreatmentServiceTests
{
    private const string ExistingTreatmentId = "507f1f77bcf86cd799439011";
    private const string OtherTreatmentId = "507f1f77bcf86cd799439012";

    private readonly Mock<ITreatmentRepository> _repoMock;
    private readonly Mock<ICategoryService> _categoryServiceMock;
    private readonly ILogger<treatmentService> _loggerMock;
    private readonly treatmentService _sut;

    public TreatmentServiceTests()
    {
        _repoMock = new Mock<ITreatmentRepository>();
        _categoryServiceMock = new Mock<ICategoryService>();
        _loggerMock = new Mock<ILogger<treatmentService>>().Object;
        _sut = new treatmentService(_repoMock.Object, _categoryServiceMock.Object, _loggerMock);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static treatment MakeTreatment(string id = ExistingTreatmentId) => new treatment
    {
        Id = id,
        name = "facial",
        price = 50,
        duration = 60,
        type = "test Category",
        description = "A relaxing facial treatment for all skin types available"
    };

    // ── getAll ────────────────────────────────────────────────────────────────
    [Fact]
    public async Task getAll_ReturnsTreatments()
    {
        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment> { MakeTreatment(), MakeTreatment("def456") });

        var result = await _sut.getAll();

        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task getAll_NoTreatments_ReturnsEmptyList()
    {
        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment>());

        var result = await _sut.getAll();

        Assert.Empty(result);
    }

    // ── create ────────────────────────────────────────────────────────────────
    [Fact]
    public async Task create_ReturnsTreatment()
    {
        var treatment = MakeTreatment();

        _repoMock.Setup(r => r.CreateAsync(treatment))
            .ReturnsAsync(treatment);

        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("test Category") });

        var result = await _sut.create(treatment);

        Assert.NotNull(result);
        Assert.Equal(treatment.name, result.name);
    }

    [Fact]
    public async Task create_CallsRepositoryOnce()
    {
        var treatment = MakeTreatment();
        _repoMock.Setup(r => r.CreateAsync(treatment))
            .ReturnsAsync(treatment);

        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("test Category") });

        await _sut.create(treatment);

        _repoMock.Verify(r => r.CreateAsync(treatment), Times.Once);
    }

    [Fact]
    public async Task create_InvalidCategory_ThrowsArgumentException()
    {
        var treatment = MakeTreatment();
        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("other Category") });

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.create(treatment));
    }

    [Fact]
    public async Task create_DuplicateTreatment_ThrowsArgumentException()
    {
        var treatment = MakeTreatment();
        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment> { MakeTreatment(OtherTreatmentId) });

        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("test Category") });

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.create(treatment));
    }

    // ── getById ───────────────────────────────────────────────────────────────
    [Fact]
    public async Task getById_ValidId_ReturnsTreatment()
    {
        _repoMock.Setup(r => r.GetByIdAsync("abc123"))
            .ReturnsAsync(MakeTreatment("abc123"));

        var result = await _sut.getById("abc123");

        Assert.NotNull(result);
        Assert.Equal("abc123", result!.Id);
    }

    [Fact]
    public async Task getById_InvalidId_ReturnsNull()
    {
        _repoMock.Setup(r => r.GetByIdAsync("notreal"))
            .ReturnsAsync((treatment?)null);

        var result = await _sut.getById("notreal");

        Assert.Null(result);
    }

    // ── update ────────────────────────────────────────────────────────────────
    [Fact]
    public async Task update_ValidTreatment_ReturnsTrue()
    {
        var treatment = MakeTreatment();

        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment> { treatment });
        _repoMock.Setup(r => r.UpdateAsync(treatment))
            .ReturnsAsync(true);
        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("test Category") });

        var result = await _sut.update(treatment);

        Assert.True(result);
    }

    [Fact]
    public async Task update_TreatmentNotFound_ReturnsFalse()
    {
        var treatment = MakeTreatment(OtherTreatmentId);
        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment>());
        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("test Category") });

        var result = await _sut.update(treatment);

        Assert.False(result);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<treatment>()), Times.Never);
    }


    [Fact]
    public async Task update_DuplicateName_ThrowsArgumentException()
    {
        var existingTreatment = MakeTreatment();
        var treatment = MakeTreatment(OtherTreatmentId);
        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment> { existingTreatment, treatment });
        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("test Category") });

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.update(treatment));
    }

    [Fact]
    public async Task update_ExistingNameIsNotDuplicate_UpdatesTreatment()
    {
        var treatment = MakeTreatment();
        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment> { MakeTreatment() });
        _repoMock.Setup(r => r.UpdateAsync(treatment))
            .ReturnsAsync(true);
        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("test Category") });

        var result = await _sut.update(treatment);

        Assert.True(result);
    }

    [Fact]
    public async Task create_InvalidPrice_ThrowsArgumentException()
    {
        var treatment = MakeTreatment();
        treatment.price = 501;

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.create(treatment));
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<treatment>()), Times.Never);
    }

    [Fact]
    public async Task update_ZeroDuration_ThrowsArgumentException()
    {
        var treatment = MakeTreatment();
        treatment.duration = 0;

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.update(treatment));
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<treatment>()), Times.Never);
    }

    [Fact]
    public async Task update_InvalidId_ThrowsArgumentException()
    {
        var treatment = MakeTreatment("not-an-object-id");

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.update(treatment));
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<treatment>()), Times.Never);
    }

    [Fact]
    public async Task update_InvalidCategory_ThrowsArgumentException()
    {
        var treatment = MakeTreatment();
        _repoMock.Setup(r => r.GetAllAsync())
            .ReturnsAsync(new List<treatment> { MakeTreatment() });
        _categoryServiceMock.Setup(c => c.getAll())
            .ReturnsAsync(new List<category> { new category("other Category") });

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.update(treatment));
    }

    // ── delete ────────────────────────────────────────────────────────────────
    [Fact]
    public async Task delete_ValidId_ReturnsTrue()
    {
        _repoMock.Setup(r => r.DeleteAsync("abc123"))
            .ReturnsAsync(true);

        var result = await _sut.delete("abc123");

        Assert.True(result);
    }

    [Fact]
    public async Task delete_InvalidId_ReturnsFalse()
    {
        _repoMock.Setup(r => r.DeleteAsync("notreal"))
            .ReturnsAsync(false);

        var result = await _sut.delete("notreal");

        Assert.False(result);
    }

    // ── getListByIds ──────────────────────────────────────────────────────────
    [Fact]
    public async Task getListByIds_ValidIds_ReturnsTreatments()
    {
        var ids = new List<string> { "abc123", "def456" };
        _repoMock.Setup(r => r.GetListByIdsAsync(ids))
            .ReturnsAsync(new List<treatment> { MakeTreatment("abc123"), MakeTreatment("def456") });

        var result = await _sut.getListByIds(ids);

        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task getListByIds_SomeInvalidIds_ReturnsOnlyMatched()
    {
        var ids = new List<string> { "abc123", "notreal" };
        _repoMock.Setup(r => r.GetListByIdsAsync(ids))
            .ReturnsAsync(new List<treatment> { MakeTreatment("abc123") });

        var result = await _sut.getListByIds(ids);

        Assert.Single(result);
    }

    [Fact]
    public async Task getListByIds_EmptyList_ReturnsEmpty()
    {
        _repoMock.Setup(r => r.GetListByIdsAsync(It.IsAny<List<string>>()))
            .ReturnsAsync(new List<treatment>());

        var result = await _sut.getListByIds(new List<string>());

        Assert.Empty(result);
    }
}